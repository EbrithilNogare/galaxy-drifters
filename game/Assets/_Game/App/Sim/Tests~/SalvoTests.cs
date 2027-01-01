using System.Linq;
using GD.Core.Sim;
using GD.Data;
using GD.Features.Combat.Sim;
using NUnit.Framework;
using CombatApi = GD.Features.Combat.Sim.Combat;

namespace GD.App.Sim.Tests
{
    /// <summary>The counted shots of the Tesk (data/foes.json "salvo", 04-combat-death.md → The Count): who stands is hit by all three circles, who flies straight on by the two laid ahead, who turns at each by none, in every ship.</summary>
    public class SalvoTests
    {
        enum Pilot { Stands, FliesOn, Turns }

        static readonly DataSet Data = AppSimTests.RepoData();

        /// <summary>That many cycles of one enemy on a ship in the hands of that pilot: what it lost (healed after every tick), and the circles laid and hit.</summary>
        static (float lost, int laid, int hit) Fight(string ship, string foe, int seed, Pilot pilot, int cycles = 4)
        {
            var sim = LanceTests.Game(ship, foe, seed, out var player, out var enemy);
            var fighters = sim.World.Find<Fighter>();
            var every = Data.Get(Foe.Topic()).Single(x => x.Id == foe).Salvo.Every;
            float lost = 0f; int laid = 0, hit = 0, react = -1;
            var side = 1f;
            for (var i = 0; i < every * cycles * Simulation.TickRate; i++)
            {
                var me = sim.World.Bodies.Get(player);
                if (pilot == Pilot.FliesOn) sim.Send(new Command(Commands.MoveTo, player, me.Pos + new Vec2(40f, 0f)));
                if (react >= 0 && react-- == 0)
                {
                    var v = me.Vel; var l = v.Length;
                    sim.Send(new Command(Commands.MoveTo, player, me.Pos + (l > 1f ? new Vec2(-v.Y, v.X) * (side / l) : new Vec2(0f, side)) * 30f));
                }
                sim.World.Bodies.Get(enemy).Pos = me.Pos + new Vec2(0f, 22f);   // it keeps up, whatever the ship does
                sim.Send(new Command(CombatApi.Heal, player));
                sim.Step();
                lost += fighters.Get(player).HpMax + fighters.Get(player).ShieldMax - fighters.Get(player).Hp - fighters.Get(player).Shield;
                foreach (var e in sim.Events.Items)
                {
                    if (e.Entity != enemy) continue;
                    if (e.Type == CombatApi.SalvoMarks) { laid++; if (pilot == Pilot.Turns) react = Simulation.Ticks(LanceTests.Reaction); }
                    if (e.Type == CombatApi.SalvoBursts && e.Other == player) hit++;
                }
            }
            return (lost, laid, hit);
        }

        [Test]
        public void StandingIsWorstFlyingStraightIsBadAndTurningIsBest([Values("tesk_scout", "tesk_warship")] string foe, [Values("nano", "micro", "mili", "mids", "midt", "bigs", "bigt", "max", "maxs", "maxf", "maxt")] string ship)
        {
            var stands = Fight(ship, foe, 1, Pilot.Stands); var on = Fight(ship, foe, 1, Pilot.FliesOn); var turns = Fight(ship, foe, 1, Pilot.Turns);
            TestContext.Out.WriteLine($"SALVO {foe} {ship}: stands {stands}, flies on {on}, turns {turns}");
            Assert.That((stands.laid, stands.hit), Is.EqualTo((12, 12)));
            Assert.That(on.hit, Is.InRange(4, 9), "the circles ahead catch who never turns");
            Assert.That(turns.hit, Is.LessThanOrEqualTo(1), "a turn at each circle, a person's reaction late");
            Assert.That(turns.lost, Is.LessThan(stands.lost));
            if (ship == "max") Assert.That(turns.lost, Is.LessThan(0.6f * stands.lost), "in a ship big enough that no circle is held back by its most");
        }

        /// <summary>Two clouds of an Oolm on a ship at rest: the share of their time it was in them.</summary>
        static float InCloud(string ship, string foe, bool leaves, out int clouds)
        {
            var sim = LanceTests.Game(ship, foe, 1, out var player, out var enemy);
            var fighters = sim.World.Find<Fighter>();
            var f = Data.Get(Foe.Topic()).Single(x => x.Id == foe);
            clouds = 0; var react = -1; var ticks = 0;
            for (var i = 0; i < 2 * f.Salvo.Every * Simulation.TickRate; i++)
            {
                var me = sim.World.Bodies.Get(player).Pos;
                if (react >= 0 && react-- == 0) sim.Send(new Command(Commands.MoveTo, player, me + new Vec2(40f, 0f)));
                sim.World.Bodies.Get(enemy).Pos = me + new Vec2(0f, 22f);
                sim.Send(new Command(CombatApi.Heal, player));
                sim.Step();
                foreach (var e in sim.Events.Items) if (e.Entity == enemy && e.Type == CombatApi.SalvoMarks) { clouds++; if (leaves) react = Simulation.Ticks(LanceTests.Reaction); }
                if (f.Salvo.Cloud(fighters.Get(enemy).SalvoTick) >= 0f && (sim.World.Bodies.Get(player).Pos - fighters.Get(enemy).Circle(0)).Length <= f.Salvo.Near) ticks++;
            }
            return ticks / (f.Salvo.Stay * Simulation.TickRate * clouds);
        }

        [Test]
        public void WhoLeavesTheCloudIsHardlyEaten([Values("oolm_scout", "oolm_warship")] string foe, [Values("nano", "micro", "mili", "mids", "midt", "bigs", "bigt", "max", "maxs", "maxf", "maxt")] string ship)
        {
            var stays = InCloud(ship, foe, false, out var clouds); var leaves = InCloud(ship, foe, true, out _);
            TestContext.Out.WriteLine($"CLOUD {foe} {ship}: stays {stays:P0}, leaves {leaves:P0}");
            Assert.That(clouds, Is.EqualTo(2));
            Assert.That(stays, Is.GreaterThan(0.97f));
            Assert.That(leaves, Is.LessThan(0.4f), "from rest, a person's reaction late, level 1 engines");
        }

        [Test]
        public void StayingInTheCloudCostsWhatTheBeamGaveUp()
        {
            var sim = LanceTests.Game("max", "oolm_warship", 1, out var player, out var enemy);
            var fighters = sim.World.Find<Fighter>();
            var f = Data.Get(Foe.Topic()).Single(x => x.Id == "oolm_warship");
            var lost = 0f;
            for (var i = 0; i < 3 * f.Salvo.Every * Simulation.TickRate; i++)
            {
                sim.Send(new Command(CombatApi.Heal, player));
                sim.Step();
                lost += fighters.Get(player).HpMax + fighters.Get(player).ShieldMax - fighters.Get(player).Hp - fighters.Get(player).Shield;
            }
            Assert.That(lost, Is.EqualTo(f.Dps * 3 * f.Salvo.Every).Within(8).Percent);
        }

        /// <summary>Every kind of enemy with a heavy shot, hit by a real laser: how long after it turns on the ship the line or the circle is there.</summary>
        [Test]
        public void TheFirstHeavyShotShowsItselfRightAfterTheAttackBegins()
        {
            foreach (var foe in Data.Get(Foe.Topic()).Where(f => f.Lance != null || f.Salvo != null))
            {
                var sim = LanceTests.Game("max", foe.Id, 1, out var player, out var enemy, "laser");
                var fighters = sim.World.Find<Fighter>();
                Assert.That(fighters.Get(enemy).Angry, foe.Id + " was hit");
                var shown = -1;
                for (var i = 0; i < 8 * Simulation.TickRate && shown < 0; i++)
                {
                    sim.Send(new Command(CombatApi.Heal, player));
                    fighters.Get(enemy).Hp = fighters.Get(enemy).HpMax; fighters.Get(enemy).Shield = fighters.Get(enemy).ShieldMax;
                    sim.Step();
                    foreach (var e in sim.Events.Items) if (e.Entity == enemy && (e.Type == CombatApi.LanceAims || e.Type == CombatApi.SalvoMarks)) shown = i;
                }
                TestContext.Out.WriteLine($"FIRST {foe.Id}: {shown / (float)Simulation.TickRate:0.0} s");
                Assert.That(shown, Is.InRange(0, Simulation.Ticks(1.1f)), foe.Id);
            }
        }

        [Test]
        public void TheCirclesCarryWhatTheBeamGaveUp()
        {
            foreach (var f in Data.Get(Foe.Topic()).Where(x => x.Salvo != null))
                Assert.That(f.Dps * f.Salvo.Steady + f.Salvo.Damage(f.Dps) * f.Salvo.Count / f.Salvo.Every, Is.EqualTo(f.Dps).Within(0.01f), f.Id);
        }

        [Test]
        public void ItsDeathTakesItsCirclesAway()
        {
            var sim = LanceTests.Game("max", "tesk_scout", 1, out var player, out var enemy);
            var fighters = sim.World.Find<Fighter>();
            while (fighters.Get(enemy).SalvoTick < 1 || fighters.Get(enemy).Salvo.Left(0, fighters.Get(enemy).SalvoTick) < 0f) sim.Step();
            var n = 0;
            sim.World.Destroy(enemy);
            for (var i = 0; i < 4 * Simulation.TickRate; i++) { sim.Step(); foreach (var e in sim.Events.Items) if (e.Type == CombatApi.SalvoBursts) n++; }
            Assert.That(n, Is.Zero);
        }
    }
}
