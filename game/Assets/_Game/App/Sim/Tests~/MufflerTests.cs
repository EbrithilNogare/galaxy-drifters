using System.Collections.Generic;
using System.Linq;
using GD.Core.Sim;
using GD.Data;
using GD.Features.Combat.Sim;
using GD.Features.Fit.Sim;
using NUnit.Framework;

namespace GD.App.Sim.Tests
{
    /// <summary>The Umbra's Muffler, fitted on a Mili in Uloh: who hunts by the sound of the engines finds the ship later, whoever it is; the guns stay as loud as ever.</summary>
    public class MufflerTests
    {
        static readonly DataSet Data = AppSimTests.RepoData();
        static readonly Vec2 Empty = new Vec2(-125f, -150f);
        Simulation sim;
        int player;

        void Game(int mark)
        {
            var fitting = new List<Placed> { new Placed("thruster", 1, Ships.Find(Data, "mili").Shape.Inner) };
            if (mark > 0) fitting.Add(new Placed("muffler", mark, 0));
            var save = new SaveData { System = "uloh", X = Empty.X, Y = Empty.Y, Level = 40, Xp = 220000, Flying = "mili" };
            save.Ships.Add(new OwnedShip { Id = "mili", Paint = "steel", Hp = 300 });
            foreach (var p in fitting) save.Stock.Add(new Stocked(p.Module, p.Mark, 1));
            save.Setups.Add(new ShipSetup { Ship = "mili", Fitting = fitting });
            sim = NewGame.Create(1, Data, out player, save, 0);
            sim.Step(3);
        }

        /// <summary>One Umbra that far away for longer than its alert, both held where they are, the ship at full speed: does it attack? With <paramref name="wake"/> it hunts as the Hush do, from their 60 cells.</summary>
        bool Found(float away, bool wake = false)
        {
            var umbra = Enumerable.Range(1, sim.World.NextId - 1).Where(id => sim.World.Npcs.Has(id) && sim.World.Bodies.Has(id)).ToArray();
            var one = umbra.First(id => sim.World.Npcs.Get(id).FoeId == "umbra_scout");
            for (var i = 0; i < umbra.Length; i++) if (umbra[i] != one) sim.World.Bodies.Get(umbra[i]) = Body.At(new Vec2(5000f + 200f * i, 5000f));
            var top = Ships.Cells(sim.World.Stats.Get(player).Speed) * Conditions.SpeedOf(sim.World, player);
            Assert.That(top, Is.GreaterThan(1f), "the ship has an engine");
            for (var i = 0; i < Simulation.Ticks(CombatTuning.Of(Data).AlertSeconds + 1.5f); i++)
            {
                sim.World.Bodies.Get(player) = new Body { Pos = Empty, Vel = new Vec2(0f, top) };
                sim.World.Bodies.Get(one) = Body.At(Empty + new Vec2(away, 0f));
                ref var f = ref sim.World.Find<Fighter>().Get(one);
                if (wake) { f.Hears = false; f.Wake = true; f.Sensors = 60f; }
                sim.Step();
            }
            return sim.World.Find<Fighter>().Get(one).Angry;
        }

        [TestCase(0, 38f, true)]
        [TestCase(1, 31f, false)]
        [TestCase(1, 27f, true)]
        [TestCase(3, 27f, false)]
        [TestCase(3, 24f, true)]
        [TestCase(4, 24f, false)]
        public void TheUmbraHearItsEnginesFromNearer(int mark, float away, bool heard)
        {
            Game(mark);
            Assert.That(Found(away), Is.EqualTo(heard));
        }

        [TestCase(0, 28f, true)]
        [TestCase(3, 28f, false)]
        [TestCase(3, 17f, true)]
        public void WhoHuntsByTheEnginesLikeTheHushFindsItLater(int mark, float away, bool found)
        {
            Game(mark);
            Assert.That(Found(away, true), Is.EqualTo(found));
        }

        [Test]
        public void TheGunsStayAsLoudAsFullSpeed()
        {
            Game(4);
            Assert.That(Noise.Of(sim.World, player), Is.EqualTo(Noise.Idle).Within(.01f), "at rest");
            sim.World.Find<Gunfire>().Get(player).On = true;
            Assert.That(Noise.Of(sim.World, player), Is.EqualTo(1f));
        }

        [Test]
        public void ItIsAStairOfFiveCells()
        {
            var rules = new FitRules(Data);
            var mili = rules.Ship("mili").Shape;   // 3 x 3 cells
            Assert.That(Enumerable.Range(0, 9).Where(c => rules.At(mili, new List<Placed> { new Placed("muffler", 1, 0) }, c) == 0), Is.EqualTo(new[] { 0, 3, 4, 7, 8 }));
        }

        [Test]
        public void TwoDoNoMoreThanOne()
        {
            var rules = new FitRules(Data);
            var list = new List<Placed>();
            var stock = new ModuleStock();
            stock.Add("muffler", 3, 2);
            var max = rules.Ship("max").Shape;
            for (var cell = 0; cell < max.Inner && list.Count < 2; cell++) rules.Put(max, stock, list, new Placed("muffler", 3, cell));
            Assert.That(list.Count, Is.EqualTo(2));
            Assert.That(rules.Report("max", list).Stats.Muffle, Is.EqualTo(rules.Report("max", list.GetRange(0, 1)).Stats.Muffle).And.GreaterThan(0f));
        }
    }
}
