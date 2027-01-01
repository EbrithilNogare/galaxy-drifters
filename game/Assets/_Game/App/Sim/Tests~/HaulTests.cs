using System;
using System.Collections.Generic;
using System.Linq;
using GD.Core.Sim;
using GD.Data;
using GD.Features.Fit.Sim;
using GD.Features.Garage.Sim;
using GD.Features.Missions.Sim;
using NUnit.Framework;

namespace GD.App.Sim.Tests
{
    /// <summary>The hold comes only from modules (the user, card #479), and the big Deliver jobs (data/contracts.json "hauls") are what a Transporter's grid is for: only its class holds one at the levels it is offered.</summary>
    public class HaulTests
    {
        static readonly DataSet Data = AppSimTests.RepoData();
        static readonly FitRules Rules = new FitRules(Data);
        static ContractTuning Tuning => ContractTuning.Of(Data);

        /// <summary>The whole grid of a class full of Cargo, the biggest marks a level allows first.</summary>
        static List<Placed> Full(ShipClass c, int level)
        {
            var stock = new ModuleStock();
            var fitting = new List<Placed>();
            foreach (var mark in Data.Get(Mark.Topic()).Where(m => m.Level <= level).OrderByDescending(m => m.Number))
            {
                stock.Add("cargo", mark.Number, 200);
                for (int cell = 0; cell < c.Shape.Inner; cell++)
                    foreach (var turned in new[] { false, true })
                    {
                        var next = new List<Placed>(fitting);
                        if (Rules.Put(c.Shape, stock, next, new Placed("cargo", mark.Number, cell, turned)) == null && next.Count > fitting.Count) fitting = next;   // one that pushes another out is no gain
                    }
            }
            return fitting;
        }

        static int Holds(ShipClass c, int level) => (int)Rules.Report(c.Id, Full(c, level)).Stats.Cargo;

        [Test]
        public void AShipWithoutACargoModuleHasNoHold()
        {
            foreach (var c in Data.Get(Ships.Topic())) Assert.That(Rules.Report(c.Id, new List<Placed>()).Stats.Cargo, Is.Zero, c.Id);
        }

        [Test]
        public void OnlyItsTransporterHoldsABigJobAtTheLevelsItIsOffered()
        {
            var ships = Data.Get(Ships.Topic());
            var skills = 1f + Data.Get(GD.Features.Skills.Sim.Skill.Topic()).Where(s => s.Stat == "cargo").Sum(s => s.Step) / 100f;   // every other pilot may have learned all of the tree
            Assert.That(Tuning.Deliver.Hauls, Is.Not.Empty);
            foreach (var haul in Tuning.Deliver.Hauls)
            {
                var own = ships.Single(s => s.Name == haul.Ship);
                var first = Math.Max(haul.Level, own.Level);
                Assert.That(Holds(own, first), Is.GreaterThanOrEqualTo(haul.N), $"a {own.Name} of level {first} holds {haul.N}, without a skill");
                var opens = ships.Select(s => s.Level).Concat(Data.Get(Mark.Topic()).Select(m => m.Level)).Append(haul.Level).Where(haul.At).Distinct();   // every level at which a ship or a mark opens while it is offered
                foreach (var level in opens)
                    foreach (var other in ships.Where(s => s != own && s.Level <= level))
                    {
                        Assert.That(Holds(other, level) * skills, Is.LessThan(haul.N), $"a {other.Name} of level {level} does not hold {haul.N}");
                        Assert.That(Loadout.Ceiling(Data, other, level), Is.LessThan(haul.N), $"and the Fit Check says so to a {other.Name} of level {level}");
                    }
            }
        }

        static Simulation Game(out int player, int level, string ship = "nano", List<Placed> fitting = null)
        {
            var save = new SaveData { System = "sol", Home = "sol", Flying = ship, Level = level, Xp = GD.Features.Levels.Sim.LevelTuning.Of(Data).PerLevel * level * (level - 1) / 2, Missions = new MissionsSave() };
            save.Missions.Done.Add("past-mars");   // the jump drive
            if (ship != "nano") save.Ships.Add(new OwnedShip { Id = ship, Hp = 1000 });
            foreach (var kind in (fitting ?? new List<Placed>()).GroupBy(p => (p.Module, p.Mark))) save.Stock.Add(new Stocked(kind.Key.Module, kind.Key.Mark, kind.Count()));
            if (fitting != null) save.Setups.Add(new ShipSetup { Ship = ship, Fitting = fitting });
            var sim = NewGame.Create(1, Data, out player, save, 0);
            sim.Step(3);
            for (int id = 1; id < sim.World.NextId; id++) if (sim.World.Docks.Has(id)) { sim.World.Bodies.Get(player) = Body.At(sim.World.Bodies.Get(id).Pos); break; }
            return sim;
        }

        [TestCase(9)]
        [TestCase(10, 20000)]
        [TestCase(13, 20000)]
        [TestCase(14, 45000)]
        [TestCase(24, 45000)]
        [TestCase(25)]
        [TestCase(40, 95000)]
        [TestCase(41, 95000)]
        [TestCase(42, 105000, 140000)]
        public void EachBigJobIsOfferedOnceATableAtItsLevels(int level, params int[] sizes)
        {
            var sim = Game(out var player, level);
            Assert.That(Rank.LevelOf(sim.World, player), Is.EqualTo(level));
            var offers = sim.World.Find<Orders>().Get(player).Offers;
            var big = offers.Where(j => j.Delivers && Tuning.Deliver.IsHaul(j.N)).ToArray();
            Assert.That(big.Select(j => j.N).OrderBy(n => n), Is.EqualTo(sizes));
            Assert.That(offers.Count, Is.EqualTo(6 + sizes.Length), "four collect, two deliver, then the big ones");
            foreach (var j in big)
            {
                Assert.That(j.Pay, Is.EqualTo(MissionsFeature.HaulPay(Tuning.Deliver, Tuning.Deliver.Hauls.Single(h => h.N == j.N), Tuning.Deliver.Route(j.To).Jumps)), "paid by its own rate, else like every delivery");
                Assert.That(MissionsFeature.Line(Data, Tuning, j), Does.Not.Contain("{"));
                Assert.That(Readiness.Chip(Readiness.Rows(Data, Readiness.Of(Tuning, j), Loadout.Read(Data, sim.World, player), 0, null), out _), Is.EqualTo(Readiness.CannotChip), "never with a Nano");
            }
        }

        [Test]
        public void ABigJobAboardKeepsTheShipAndItsHoldUntilItIsHandedOver()
        {
            var maxt = Ships.Find(Data, "maxt");
            var sim = Game(out var player, 42, "maxt", Full(maxt, 42));
            sim.World.Find<Orders>().Get(player).Active.Add(new Job { Resource = "iron", N = 140000, Pay = 1, To = "narrows" });
            void Do(string type, float cell = 0f) { sim.Send(new Command(type, player, new Vec2(cell, 0))); sim.Step(2); }
            Do(MissionsFeature.GiveOf("c0"));
            Assert.That(sim.World.Find<Orders>().Get(player).Active[0].Aboard, Is.True, "it fits a whole grid of Cargo");
            Assert.That(sim.World.Find<Hold>().Get(player).Goods, Is.EqualTo(140000));

            var room = sim.World.Find<Hold>().Get(player).Capacity;
            Do(FitFeature.Take);
            Assert.That((sim.World.Find<Hold>().Get(player).Capacity, sim.World.Find<Fitted>().Get(player).Message), Is.EqualTo((room, "The cargo of a contract would not fit any more.")), "not refitted for speed on the way");
            Do(GarageFeature.BoardOf("nano"));
            Assert.That(sim.World.Ships.Get(player).Class, Is.EqualTo("maxt"), "nor carried on by a small ship");

            Do(MissionsFeature.DropOf(0));
            Assert.That(sim.World.Find<Hold>().Get(player).Goods, Is.Zero);
            Do(GarageFeature.BoardOf("nano"));
            Assert.That(sim.World.Ships.Get(player).Class, Is.EqualTo("nano"));
        }

        /// <summary>A save from the time when a Nano held 200 pieces by itself: nothing is lost, and nothing more goes in until some is sold.</summary>
        [Test]
        public void AnOldSaveWithMoreThanFitsKeepsAllOfIt()
        {
            var save = AppSimTests.WithCargo(new SaveData { Cargo = new List<int> { 650 } });
            var sim = NewGame.Create(1, Data, out var player, save, 0);
            sim.Step(30);
            var hold = sim.World.Find<Hold>().Get(player);
            Assert.That((hold.Items.Total, hold.Capacity), Is.EqualTo((650, 500)));
            Assert.That(Hold.Put(sim.World, player, "iron", 10), Is.Zero);
            Assert.That(GameSave.Capture(sim, player, save, 0).Cargo.Sum(), Is.EqualTo(650));
        }
    }
}
