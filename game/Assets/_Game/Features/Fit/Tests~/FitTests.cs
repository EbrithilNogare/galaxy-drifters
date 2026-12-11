using System.Collections.Generic;
using GD.App.Sim;
using GD.App.Sim.Tests;
using GD.Core.Sim;
using GD.Features.Fit.Sim;
using NUnit.Framework;

namespace GD.Features.Fit.Tests
{
    /// <summary>Fitting: the rules ported from design/ship-rules.js and its test (what is legal, what the stats become), then the same through commands on the real game.
    /// The Nano's start fitting (data/start.json): Shield, Generator, Cargo in its three inner cells (0 to 2), a Thruster in engine slot 3, a Pulse laser in laser slot 4.</summary>
    public class FitTests
    {
        static Simulation Game(out int player)
        {
            var sim = NewGame.Create(1, AppSimTests.RepoData(), out player);
            sim.Step(2);
            return sim;
        }

        static string Refused(Simulation sim, int player)
        {
            ref var f = ref sim.World.Find<Fitted>().Get(player);
            return f.Message;
        }

        static void Do(Simulation sim, string type, int player, float x = 0, float y = 0)
        {
            sim.Send(new Command(type, player, new Vec2(x, y)));
            sim.Step(2);
        }

        static FitRules Rules() => new FitRules(AppSimTests.RepoData());

        [Test]
        public void TheNanoStartsWithItsFiveModulesAndRunsAtOneHundredSixtyNotOneHundred()
        {
            var sim = Game(out var player);
            var s = sim.World.Stats.Get(player);
            Assert.That(s.Speed, Is.EqualTo(160f).Within(1e-3), "100 + 240 thrust / 4 mass (docs/design/01-ship.md)");
            Assert.That((s.Cargo, s.Shield, s.Dps), Is.EqualTo((700f, 50f, 20f)), "200 + 500, 50, 20: the modules, not combat.json's start gear");
        }

        [Test]
        public void TakingAModuleOutChangesTheStatsAtOnceAndThePointsOfTheShipStay()
        {
            var sim = Game(out var player);
            Do(sim, FitFeature.Take, player, 3);   // the thruster
            Assert.That(sim.World.Stats.Get(player).Speed, Is.EqualTo(100f).Within(1e-3), "an empty ship still flies at its base speed");
            Do(sim, FitFeature.Take, player, 0);   // the shield
            Assert.That(sim.World.Stats.Get(player).Shield, Is.EqualTo(0f));
        }

        [Test]
        public void ModulesGoOnlyInTheirOwnSlotWithoutOverlapAndAnM3DoesNotFitTheOneWideNano()
        {
            var sim = Game(out var player);
            Locker.Of(sim.World, player).Items.Add("shield", 3, 1);
            Locker.Of(sim.World, player).Items.Add("laser", 1, 1);
            Do(sim, FitFeature.PlaceOf("laser", 1), player, 0);
            Assert.That(Refused(sim, player), Does.Contain("outside"), "a laser does not go in the grid");
            Do(sim, FitFeature.PlaceOf("shield", 3), player, 0);
            Assert.That(Refused(sim, player), Does.Contain("space"), "2 x 2 in a grid that is 1 cell wide");
            Do(sim, FitFeature.PlaceOf("shield", 1), player, 4);
            Assert.That(Refused(sim, player), Does.Contain("inside"), "a shield does not go in a laser slot");
        }

        [Test]
        public void ADroppedModuleSwapsWithTheOneUnderItAndABoughtOneNeedsACopy()
        {
            var sim = Game(out var player);
            Do(sim, FitFeature.PlaceOf("repair", 1), player, 1);
            Assert.That(Refused(sim, player), Does.Contain("do not own"));
            Locker.Of(sim.World, player).Items.Add("repair", 1, 1);
            Do(sim, FitFeature.PlaceOf("repair", 1), player, 1);   // on the generator
            Assert.That(Refused(sim, player), Is.Null);
            ref var f = ref sim.World.Find<Fitted>().Get(player);
            var fitting = FitFeature.Of(f, "nano");
            Assert.That(fitting.Exists(p => p.Module == "repair" && p.Cell == 1), Is.True);
            Assert.That(fitting.Exists(p => p.Module == "generator"), Is.False, "the generator went back to the stock, not into the void");
            Assert.That(Locker.Of(sim.World, player).Items.Count("generator", 1), Is.EqualTo(1));
            Do(sim, FitFeature.Move, player, 0, 2);   // shield and cargo swap places
            fitting = FitFeature.Of(sim.World.Find<Fitted>().Get(player), "nano");
            Assert.That(fitting.Find(p => p.Module == "shield").Cell, Is.EqualTo(2));
            Assert.That(fitting.Find(p => p.Module == "cargo").Cell, Is.EqualTo(0));
        }

        [Test]
        public void ChangesAreRefusedInCombatAndWhenTheCargoWouldNotFitAnyMore()
        {
            var sim = Game(out var player);
            sim.World.Ships.Get(player).CombatUntil = sim.Tick + 100;
            Do(sim, FitFeature.Take, player, 3);
            Assert.That(Refused(sim, player), Does.Contain("combat"));
            sim.World.Ships.Get(player).CombatUntil = 0;
            var holds = sim.World.Find<Hold>();
            if (holds == null) { Assert.Pass("no Mining: no hold"); return; }
            holds.Get(player).Items.Add("iron", 600);
            Do(sim, FitFeature.Take, player, 2);
            Assert.That(Refused(sim, player), Does.Contain("cargo"), "600 pieces do not fit the 200 of the bare hull");
        }

        [Test]
        public void OneModuleCopyServesOnlyOneSlotOfAShip()
        {
            var rules = Rules();
            var mili = rules.Ship("mili").Shape;
            var stock = new ModuleStock();
            stock.Add("laser", 1, 1);
            var fitting = new List<Placed>();
            Assert.That(rules.Put(mili, stock, fitting, new Placed("laser", 1, 10)), Is.Null);
            Assert.That(rules.Put(mili, stock, fitting, new Placed("laser", 1, 11)), Does.Contain("already on this ship"));
        }

        [Test]
        public void ShieldGeneratorAndCargoGrowFromOneByOneToTwoByTwoAndTheRestStayOneByOne()
        {
            var rules = Rules();
            foreach (var id in new[] { "shield", "generator", "cargo" })
            {
                var sizes = new List<string>();
                for (int m = 1; m <= 4; m++) { var (w, h) = rules.Size(new Placed(id, m, 0)); sizes.Add(w + "x" + h); }
                Assert.That(sizes, Is.EqualTo(new[] { "1x1", "1x2", "2x2", "2x2" }), id);
            }
            foreach (var id in new[] { "laser", "heavy", "thruster", "repair" })
                for (int m = 1; m <= 4; m++) Assert.That(rules.Size(new Placed(id, m, 0)), Is.EqualTo((1, 1)), id);
        }

        [Test]
        public void AGeneratorAddsABatteryAndAnEmptyShipStillFlies()
        {
            var rules = Rules();
            var none = rules.Report("nano", new List<Placed>());
            var one = rules.Report("nano", new List<Placed> { new Placed("generator", 1, 0) });
            Assert.That(one.Energy, Is.GreaterThan(none.Energy));
            Assert.That(one.Supply, Is.GreaterThan(none.Supply));
            foreach (var s in AppSimTests.RepoData().Get(Ships.Topic())) Assert.That(rules.Report(s.Id, new List<Placed>()).Stats.Speed, Is.GreaterThan(0f), s.Id);
        }

        [Test]
        public void SpeedShipsAreTheFastestOfTheirSize()
        {
            var rules = Rules();
            float Top(string id)
            {
                var s = rules.Ship(id).Shape;
                var all = new List<Placed>();
                for (int e = 0; e < s.Engines; e++) all.Add(new Placed("thruster", 1, s.Inner + e));
                return rules.Report(id, all).Stats.Speed;
            }
            Assert.That(Top("mids"), Is.GreaterThan(Top("midt")));
            Assert.That(Top("bigs"), Is.GreaterThan(Top("bigt")));
            Assert.That(Top("maxs"), Is.GreaterThan(Top("maxf")));
            Assert.That(Top("maxf"), Is.GreaterThan(Top("max")));
            Assert.That(Top("max"), Is.GreaterThan(Top("maxt")));
            Assert.That(Top("maxs"), Is.GreaterThan(Top("bigs")));
        }

        [Test]
        public void ATappedCellTriesEveryWayAModuleCanCoverItAndTurnsItWhenOnlyTurnedFits()
        {
            var rules = Rules();
            var shape = rules.Ship("micro").Shape;   // 2 wide, 3 high
            var stock = new ModuleStock();
            stock.Add("cargo", 2, 1);   // M2: one wide, two high
            var fitting = new List<Placed>();
            Assert.That(rules.PutAround(shape, stock, fitting, new Placed("cargo", 2, 4)), Is.Null, "the cell in the bottom left: the module goes up from the row above");
            Assert.That((fitting[0].Cell, fitting[0].Turned), Is.EqualTo((2, false)));
            // fill every cell but the bottom row: only a turned module fits there
            var full = new List<Placed>();
            var m1 = new ModuleStock();
            m1.Add("cargo", 1, 4); m1.Add("cargo", 2, 1);
            for (var cell = 0; cell < 4; cell++) Assert.That(rules.Put(shape, m1, full, new Placed("cargo", 1, cell)), Is.Null);
            Assert.That(rules.PutAround(shape, m1, full, new Placed("cargo", 2, 5)), Is.Null);
            Assert.That((full[4].Cell, full[4].Turned), Is.EqualTo((4, true)), "turned, anchored at the left of the free row");
            Assert.That(rules.PutAround(shape, m1, new List<Placed>(full), new Placed("cargo", 2, 0)), Is.Not.Null, "no free place covers a taken cell, and no swap of two");
        }

        [Test]
        public void TheShopOnlyListsAModuleThatFitsAFreePlaceOrImprovesOnAFittedOne()
        {
            var sim = Game(out var player);
            var spare = sim.World.Spares.Get(player);
            Assert.That(spare.Useful.Count("repair", 1), Is.EqualTo(1), "a swap for the Generator: another kind of module");
            Assert.That(spare.Useful.Count("thruster", 1), Is.EqualTo(0), "the same module at the same mark is no use");
            Assert.That(spare.Useful.Count("thruster", 2), Is.EqualTo(1), "a better one is");
            Do(sim, FitFeature.Take, player, 3);
            Assert.That(sim.World.Spares.Get(player).Useful.Count("thruster", 1), Is.EqualTo(1), "a free engine slot takes it");
            Assert.That(sim.World.Spares.Get(player).Free.Count("thruster", 1), Is.EqualTo(1), "the one taken out is spare");
        }
    }
}
