using GD.App.Sim;
using GD.App.Sim.Tests;
using GD.Core.Sim;
using GD.Data;
using GD.Features.Fit.Sim;
using NUnit.Framework;

namespace GD.Features.Fit.Tests
{
    /// <summary>Power (docs/design/01-ship.md → Power): modules draw power only in a fight; the battery makes up what the generators cannot and charges outside a fight; with it empty the modules run at power made ÷ needed
    /// (never under minPower), which slows the lasers' damage, the thrust and the shield's recharge and nothing else. The Nano's start fitting makes 8 power and needs 5, so most tests take its Generator out (4 made, 5 needed:
    /// 0.8) and shrink the built-in battery to 3 so it empties in 3 seconds of a fight.</summary>
    public class PowerTests
    {
        const int Generator = 1;

        static string Replaced(string text, string from, string to)
        {
            Assert.That(text, Does.Contain(from), "the data file no longer holds the text this test changes");
            return text.Replace(from, to);
        }

        /// <summary>The Nano without its Generator; <paramref name="energy"/> is the built-in battery, <paramref name="minPower"/> the floor.</summary>
        static Simulation Game(out int player, string energy = "3", string minPower = "0.25", bool generator = false)
        {
            var files = AppSimTests.RepoFiles();
            files["fit"] = Replaced(Replaced(files["fit"], "\"energy\": 60", "\"energy\": " + energy), "\"minPower\": 0.25", "\"minPower\": " + minPower);
            var sim = NewGame.Create(1, DataSet.Load(files, FeatureList.Topics()), out player);
            sim.Step(2);
            if (!generator)
            {
                sim.Send(new Command(FitFeature.Take, player, new Vec2(Generator, 0)));
                sim.Step(2);
            }
            return sim;
        }

        static void Fight(Simulation sim, int player, int ticks) => sim.World.Ships.Get(player).CombatUntil = sim.Tick + ticks;

        static Battery Power(Simulation sim, int player) => sim.World.Find<Battery>().Get(player);

        [Test]
        public void AFullBatteryRunsEverythingAtFullSpeedInAFightEvenWhenTheGeneratorsAreShort()
        {
            var sim = Game(out var player);
            Fight(sim, player, 1000);
            sim.Step(20);   // 4 made, 6 drawn: 2 a second out of 3
            var s = sim.World.Stats.Get(player);
            Assert.That(Power(sim, player).Charge, Is.InRange(1f, 2f), "the battery covers the missing power");
            Assert.That((Power(sim, player).Power, s.Dps, s.Speed, s.Regen), Is.EqualTo((1f, 20f, 200f, 2f)).Within(1e-3));
            var rich = Game(out var other, generator: true);
            Fight(rich, other, 1000);
            rich.Step(200);
            Assert.That(Power(rich, other).Charge, Is.EqualTo(Power(rich, other).Max), "with the Generator (8 made, 6 needed) the battery never goes down");
        }

        [Test]
        public void AnEmptyBatteryInAFightSlowsTheLaserTheWholeSpeedAndTheShieldRechargeByPowerMadeOverNeededAndNothingElse()
        {
            var sim = Game(out var player);
            Fight(sim, player, 1000);
            sim.Step(150);   // more than the 1.5 seconds it lasts
            Assert.That(Power(sim, player).Charge, Is.EqualTo(0f));
            var s = sim.World.Stats.Get(player);
            Assert.That(Power(sim, player).Power, Is.EqualTo(4f / 6f).Within(1e-4), "4 made, 6 needed");
            Assert.That(s.Dps, Is.EqualTo(20f * 4f / 6f).Within(1e-3), "laser damage x 2/3");
            Assert.That(s.Regen, Is.EqualTo(2f * .25f).Within(1e-3), "the shield recharges at a quarter, whatever the generators still make");
            Assert.That(s.Speed, Is.EqualTo(200f * 4f / 6f).Within(1e-3), "all of the speed is thrust: x 2/3");
            Assert.That((s.Shield, s.Cargo), Is.EqualTo((50f, 500f)), "shield points and cargo stay");
        }

        [Test]
        public void ModulesNeverRunSlowerThanMinPower()
        {
            var sim = Game(out var player, minPower: "0.9");
            Fight(sim, player, 1000);
            sim.Step(150);
            Assert.That(Power(sim, player).Power, Is.EqualTo(0.9f).Within(1e-4), "2/3 would be below the floor");
            Assert.That(sim.World.Stats.Get(player).Dps, Is.EqualTo(18f).Within(1e-3));
            Assert.That(sim.World.Stats.Get(player).Speed, Is.EqualTo(180f).Within(1e-3), "the floor holds the speed too: 0.9 x 200, never 0");
        }

        [Test]
        public void TheSlowestANanoCanDropToIsTheFloorOfTheDataAtItsWorstAndHigherWithItsRealModules()
        {
            var rules = new FitRules(AppSimTests.RepoData());
            var shape = rules.Ship("nano").Shape;
            var worst = new System.Collections.Generic.List<Placed> { new Placed("laser", 1, shape.Inner + shape.Engines), new Placed("thruster", 1, shape.Inner), new Placed("shield", 2, 0), new Placed("shield", 1, 2) };
            var report = rules.Report("nano", worst);
            Assert.That((report.Supply, report.Use), Is.EqualTo((4f, 8f)), "the heaviest fitting a Nano holds: a Laser, a Thruster, an M2 and an M1 Shield");
            Assert.That(report.Low, Is.EqualTo(4f / 8f).Within(1e-4), "power made over needed: above the 0.25 floor");
            Assert.That(report.Stats.Speed * report.Low, Is.EqualTo(200f * 4f / 8f).Within(1e-3), "100 px/s at M1: the slowest the rule can make a Nano, never 0; the floor 0.25 would be 50");
        }

        [Test]
        public void OutsideAFightNothingDrawsAndTheBatteryChargesBackToFullAtFullSpeed()
        {
            var sim = Game(out var player);
            Fight(sim, player, 150);
            sim.Step(160);   // empty at 1.5 s, the fight ends at tick +150: 10 ticks of the 4 a second the generators make
            Assert.That(Power(sim, player).Charge, Is.InRange(0.1f, 2.9f), "charging again");
            sim.Step(60);
            Assert.That(Power(sim, player).Charge, Is.EqualTo(3f), "full again, at 4 a second");
            Assert.That((Power(sim, player).Power, sim.World.Stats.Get(player).Dps), Is.EqualTo((1f, 20f)));
            Fight(sim, player, 1000);
            sim.Step(30);
            Assert.That(sim.World.Stats.Get(player).Dps, Is.EqualTo(20f), "a new fight starts with the full battery");
        }

        [Test]
        public void ThePowerNeededIsOnlyDrawnInAFight()
        {
            var sim = Game(out var player);
            sim.Step(150);   // no fight: nothing drains
            Assert.That(Power(sim, player).Charge, Is.EqualTo(3f));
            Assert.That(sim.World.Stats.Get(player).Dps, Is.EqualTo(20f));
        }
    }
}
