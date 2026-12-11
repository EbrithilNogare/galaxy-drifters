using System.Collections.Generic;
using GD.App.Sim;
using GD.App.Sim.Tests;
using GD.Core.Sim;
using GD.Features.Combat.Sim;
using NUnit.Framework;

namespace GD.Features.Combat.Tests
{
    /// <summary>Combat: the order of damage, the shield's pause, anger and forgetting, loss of the ship, wrecks. Pilots are entities 3 to 5 (Micro, Mili, Max Fighter).</summary>
    public class CombatTests
    {
        const int Micro = 3, Mili = 4;

        static Simulation Game(out int player)
        {
            var sim = NewGame.Create(1, AppSimTests.RepoData(), out player);
            sim.Step(2);   // Sol makes the pilots in tick 1, Combat arms them in tick 2
            return sim;
        }

        static void Put(Simulation sim, int id, Vec2 at) => sim.World.Bodies.Get(id) = Body.At(at);

        /// <summary>Steps with the pilot held at <paramref name="at"/> (it would wander off) and collects the event types.</summary>
        static List<string> Run(Simulation sim, int ticks, int hold = 0, Vec2 at = default)
        {
            var seen = new List<string>();
            for (int i = 0; i < ticks; i++)
            {
                if (hold != 0 && sim.World.Alive(hold)) Put(sim, hold, at);
                sim.Step();
                foreach (var e in sim.Events.Items) seen.Add(e.Type);
            }
            return seen;
        }

        static void Aim(Simulation sim, int target, bool fire = true)
        {
            sim.Send(new Command(Combat.Sim.Combat.Focus, target));
            if (fire) sim.Send(new Command(Combat.Sim.Combat.Fire, target));
        }

        [Test]
        public void ShieldTakesTheHitsFirstThenHpAndAnEmptiedShieldWaitsBeforeItRecharges()
        {
            var sim = Game(out var player);
            var micro = sim.World.Find<Fighter>();
            var at = new Vec2(10, 0);
            Put(sim, Micro, at);
            Aim(sim, Micro);
            Run(sim, 3, Micro, at);   // the first shot: 20 dps x 0.4 s
            Assert.That(micro.Get(Micro).Shield, Is.EqualTo(20f - 8f).Within(0.5f), "the shield takes it");
            Assert.That(micro.Get(Micro).Hp, Is.EqualTo(micro.Get(Micro).HpMax), "HP is untouched while the shield has points");
            Run(sim, 40, Micro, at);   // 1.3 s: the shield (20) is gone, the overflow of the third shot went to HP
            ref var m = ref micro.Get(Micro);
            Assert.That(m.Shield, Is.EqualTo(0f), "no recharge while the pause runs");
            Assert.That(m.Hp, Is.LessThan(m.HpMax));
            Aim(sim, Micro);   // fire again = stop
            Run(sim, 1);
            Assert.That(micro.Get(player).Firing, Is.False, "your guns are off");
            Run(sim, 4 * 30, Micro, at);
            Assert.That(micro.Get(Micro).Shield, Is.EqualTo(0f), "still paused 4 s after it hit zero");
            Run(sim, 2 * 30, Micro, at);
            Assert.That(micro.Get(Micro).Shield, Is.GreaterThan(0f), "recharging again after 5 s");
        }

        [Test]
        public void AHitPilotGetsAngryAndFollowsAloneAndForgetsWhenYouAreFarAway()
        {
            var sim = Game(out var player);
            var fighters = sim.World.Find<Fighter>();
            Put(sim, Micro, new Vec2(10, 0)); Put(sim, Mili, new Vec2(14, 0));
            Aim(sim, Micro);
            Run(sim, 20);
            Assert.That(fighters.Get(Micro).Angry, Is.True);
            Assert.That(sim.World.Npcs.Get(Micro).Follow, Is.EqualTo(player), "it follows the one it is angry at");
            Assert.That(fighters.Get(Mili).Angry, Is.False, "its neighbour stays calm");
            Assert.That(sim.World.Npcs.Get(Mili).Follow, Is.EqualTo(0));
            Put(sim, player, new Vec2(0, 3000 / Ships.PixelsPerCell + 50));   // beyond enemyForgets
            Run(sim, 2);
            Assert.That(fighters.Get(Micro).Angry, Is.False);
            Assert.That(sim.World.Npcs.Get(Micro).Follow, Is.EqualTo(0), "it lets go of you");
        }

        [Test]
        public void AnAngryPilotHoversAtItsKeepingDistanceInsteadOfSittingOnTopOfYou()
        {
            var sim = Game(out var player);
            Put(sim, Micro, new Vec2(1, 1));   // right on top of the player when it gets hit
            Aim(sim, Micro);
            Run(sim, 1);
            sim.World.Find<Fighter>().Get(player).Firing = false;   // no more damage: only the chase is looked at
            Run(sim, 15 * 30);
            var far = (sim.World.Bodies.Get(Micro).Pos - sim.World.Bodies.Get(player).Pos).Length;
            Assert.That(far, Is.InRange(9f, 17f), "about 0.6 of the laser range (21.5 cells): it backed off and keeps its distance");
        }

        [Test]
        public void AnAngryPilotNeverOverlapsYouNotOnTheFirstTickNorWhenYouFlyIntoIt()
        {
            var sim = Game(out var player);
            Put(sim, Micro, new Vec2(1, 1));   // right on top of the player when it gets hit
            Aim(sim, Micro);
            float gap = 0, closest = float.MaxValue;
            int angryTicks = 0;
            for (int i = 0; i < 400; i++)
            {
                if (i == 1) sim.World.Find<Fighter>().Get(player).Firing = false;
                if (i > 60) sim.Send(new Command(Commands.MoveTo, player, sim.World.Bodies.Get(Micro).Pos));   // ram it
                sim.Step();
                if (sim.World.Npcs.Get(Micro).Follow == 0) continue;   // not angry yet: it is still on its rounds
                gap = 0.5f * sim.World.Npcs.Get(Micro).Keep;   // data/pilotflight.json "gap" x keep
                angryTicks++;
                closest = System.Math.Min(closest, (sim.World.Bodies.Get(Micro).Pos - sim.World.Bodies.Get(player).Pos).Length);
            }
            Assert.That(angryTicks, Is.GreaterThan(300));
            Assert.That(gap, Is.GreaterThan(5f));
            Assert.That(closest, Is.GreaterThan(gap * 0.97f), "never closer than the gap, whatever the player does");
        }

        [Test]
        public void ThePlayersDeathWakesTheNanoAtTheStationAndKeepsSalvage()
        {
            var sim = Game(out var player);
            var fighters = sim.World.Find<Fighter>();
            sim.World.Find<Salvage>().Get(player).Items.Add("scrap", 4);
            Put(sim, player, new Vec2(60, 40));
            Put(sim, Micro, new Vec2(70, 40));
            fighters.Get(player).Hp = 1; fighters.Get(player).Shield = 0; fighters.Get(player).ShieldDown = 1000;
            Aim(sim, Micro);   // you shoot it, it shoots back and you die
            var seen = Run(sim, 60);
            Assert.That(seen, Does.Contain(ShipEvents.Lost));
            var b = sim.World.Bodies.Get(player);
            Assert.That((b.Pos.X, b.Pos.Y), Is.EqualTo((0f, 0f)), "awake at the start beside Earth Station");
            Assert.That(fighters.Get(player).Hp, Is.EqualTo(fighters.Get(player).HpMax), "a fresh ship");
            Assert.That(sim.World.Find<Salvage>().Get(player).Items.Of("scrap"), Is.EqualTo(4), "salvage is never lost");
            Assert.That(sim.World.Ships.Get(player).Class, Is.EqualTo("nano"));
            Assert.That(fighters.Get(Micro).Angry, Is.False, "the killer forgets");
            Assert.That(fighters.Get(player).Target, Is.EqualTo(0));
        }

        [Test]
        public void ADestroyedPilotLeavesAWreckThatPaysSalvageNotCargo()
        {
            var sim = Game(out var player);
            sim.World.Find<Fighter>().Get(Micro).Hp = 5; sim.World.Find<Fighter>().Get(Micro).Shield = 0;
            Put(sim, Micro, new Vec2(10, 0));
            Aim(sim, Micro);
            var seen = Run(sim, 20);
            Assert.That(seen, Does.Contain(Combat.Sim.Combat.Destroyed));
            Assert.That(sim.World.Alive(Micro), Is.False);
            int wreck = 0;
            for (int id = 1; id < sim.World.NextId; id++) if (sim.World.Find<Wreck>().Has(id)) wreck = id;
            Assert.That(wreck, Is.Not.EqualTo(0));
            sim.Send(new Command(Pickups.Take, wreck));
            Run(sim, 20 * 30);
            var scrap = sim.World.Find<Salvage>().Get(player).Items.Of("scrap");
            Assert.That(scrap, Is.InRange(1, 3), "a small ship's table");
            Assert.That(sim.World.Alive(wreck), Is.False, "the wreck breaks up and is gone");
        }
    }
}
