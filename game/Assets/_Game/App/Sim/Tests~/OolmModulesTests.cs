using System.Collections.Generic;
using System.Linq;
using GD.Core.Sim;
using GD.Data;
using GD.Features.Combat.Sim;
using GD.Features.Fit.Sim;
using GD.Features.Missions.Sim;
using GD.Features.Sol.Sim;
using GD.Features.Trade.Sim;
using NUnit.Framework;

namespace GD.App.Sim.Tests
{
    /// <summary>The Oolm modules on the real game: the Lightless Drive lets enemies see the ship only from near, the Budding Bot mends the hull even in a fight; both are sold at Bloom Station for Lode and Oolm Gel.</summary>
    public class OolmModulesTests
    {
        static readonly DataSet Data = AppSimTests.RepoData();
        static readonly Vec2 Empty = new Vec2(-125f, -150f);
        Simulation sim;
        int player;

        void Game(Vec2 at, string next, params Placed[] fitting)
        {
            var save = new SaveData { System = "lohun", X = at.X, Y = at.Y, Level = 40, Xp = 220000, Lode = 1000000, Flying = "mili" };
            save.Missions = new MissionsSave { Done = Data.Get(MainMission.Topic()).Select(m => m.Id).TakeWhile(id => id != next).ToList(), Track = MissionsFeature.Main };
            save.Lab.Done.Add("oolm"); save.Lab.Parts = 9;
            save.Ships.Add(new OwnedShip { Id = "mili", Paint = "steel", Hp = 300 });
            foreach (var p in fitting) save.Stock.Add(new Stocked(p.Module, p.Mark, 1));
            save.Setups.Add(new ShipSetup { Ship = "mili", Fitting = fitting.ToList() });
            sim = NewGame.Create(1, Data, out player, save, 0);
            sim.Step(5);
        }

        /// <summary>Whether an Oolm that stays that far away for longer than its alert turns on the ship.</summary>
        bool SeenFrom(float away)
        {
            var oolm = Enumerable.Range(1, sim.World.NextId - 1).Where(id => sim.World.Npcs.Has(id) && sim.World.Npcs.Get(id).FoeId == "oolm_scout").ToArray();
            for (var i = 0; i < Simulation.Ticks(CombatTuning.Of(Data).AlertSeconds + 1.5f); i++)
            {
                sim.World.Bodies.Get(player) = Body.At(Empty);
                for (var k = 0; k < oolm.Length; k++) sim.World.Bodies.Get(oolm[k]) = Body.At(k == 0 ? Empty + new Vec2(0f, away) : new Vec2(5000f + 200f * k, 5000f));
                sim.Step();
            }
            return sim.World.Find<Fighter>().Get(oolm[0]).Angry;
        }

        [TestCase(false, 20f, true)]
        [TestCase(true, 20f, false)]
        [TestCase(true, 10f, true)]
        public void WithTheLightlessDriveAnEnemySeesTheShipFromHalfAsFar(bool fitted, float away, bool seen)
        {
            Game(Empty, "none", fitted ? new[] { new Placed("lightless", 3, 0) } : new Placed[0]);   // the dark leaves an Oolm 21 cells
            Assert.That(sim.World.Stats.Get(player).Dim, Is.EqualTo(fitted ? .5f : 0f).Within(1e-5f));
            Assert.That(SeenFrom(away), Is.EqualTo(seen));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void TheBuddingBotMendsTheHullInAFightAndNobodyElseDoes(bool fitted)
        {
            Game(Empty, "none", fitted ? new[] { new Placed("budding", 3, 0) } : new Placed[0]);
            ref var f = ref sim.World.Find<Fighter>().Get(player);
            f.Hp = f.HpMax / 2f;
            for (var i = 0; i < 10 * Simulation.TickRate; i++) { sim.World.Find<Fighter>().Get(player).Quiet = 0; sim.Step(); }   // hit in every tick
            f = ref sim.World.Find<Fighter>().Get(player);
            Assert.That(f.Hp / f.HpMax, Is.EqualTo(fitted ? .5f + 10f * CombatTuning.Of(Data).HullRepair * .18f : .5f).Within(.002f));
        }

        [Test]
        public void AShipShotToNothingIsNotMendedBackToLife()
        {
            Game(Empty, "none", new Placed("budding", 4, 0));
            sim.World.Find<Fighter>().Get(player).Hp = 0f;
            sim.Step();
            Assert.That(sim.World.Find<Fighter>().Get(player).Hp, Is.Not.InRange(1e-6f, 1f), "lost, or whole in the free ship");
        }

        [Test]
        public void TheyAreAZAndAnLOfFourCells()
        {
            var rules = new FitRules(Data);
            var mili = rules.Ship("mili").Shape;   // 3 x 3 cells
            int[] Covered(string module) => Enumerable.Range(0, 9).Where(c => rules.At(mili, new List<Placed> { new Placed(module, 1, 0) }, c) == 0).ToArray();
            Assert.That(Covered("lightless"), Is.EqualTo(new[] { 0, 1, 4, 5 }));
            Assert.That(Covered("budding"), Is.EqualTo(new[] { 0, 3, 6, 7 }));
        }

        [TestCase("lights-off", false)]
        [TestCase("none", true)]
        public void BloomStationSellsThemForGelTheDriveOnlyAfterLightsOff(string next, bool known)
        {
            Game(StarSystem.Find(Data, "lohun").Stations[0].At, next);
            string Buy(string module) { sim.Send(new Command(TradeFeature.BuyOf(module, 3), player)); sim.Step(2); return sim.World.Find<Purse>().Get(player).Message; }
            Assert.That(Buy("budding"), Is.EqualTo("Missing 30 Oolm Gel."));
            sim.World.Find<Salvage>().Get(player).Items.Add("gel", 60);
            Assert.That(Buy("budding"), Is.Null);
            Assert.That(Buy("lightless"), Is.EqualTo(known ? null : ModuleCosts.BuyTerms.NoTech + "."));
            Assert.That((Locker.Of(sim.World, player).Items.Count("budding", 3), Locker.Of(sim.World, player).Items.Count("lightless", 3)), Is.EqualTo((1, known ? 1 : 0)));
        }
    }
}
