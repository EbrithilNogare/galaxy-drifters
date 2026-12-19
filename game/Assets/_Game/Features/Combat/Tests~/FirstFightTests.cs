using System;
using GD.App.Sim;
using GD.App.Sim.Tests;
using GD.Core.Sim;
using GD.Features.Combat.Sim;
using NUnit.Framework;

namespace GD.Features.Combat.Tests
{
    /// <summary>The first fight (decisions 2026-12-19): the tutorial's Night shift sells ore and buys a Shield, then the Nano beats the lone Wakeful near Mars, only just; the Nano with the start kit alone loses to it on
    /// average. Both sides are played over <see cref="Seeds"/> games: nothing is healed, the player flies as it likes. The bought Shield goes over the Cargo module, the one cell a player can give up (the grid is full).</summary>
    public class FirstFightTests
    {
        const int Seeds = 12;   // the game is deterministic: what differs between them is where the fight starts (distance and side)
        const int CargoCell = 2;

        /// <summary>Plays one game's first fight; returns the share of HP and shield the Nano has left (0 when it is lost).</summary>
        static float Fight(int seed, bool withShield, out bool won)
        {
            var sim = NewGame.Create((ulong)seed, AppSimTests.RepoData(), out var player);
            sim.Step(2);   // Sol makes its whole cast in two ticks, Combat arms it
            var npcs = sim.World.Npcs;
            int raider = 0, raiders = 0;
            for (int id = 1; id < sim.World.NextId; id++)
                if (npcs.Has(id) && !npcs.Get(id).Friendly && npcs.Get(id).Class == "mili") { raider = id; raiders++; }
            Assert.That(raiders, Is.EqualTo(1), "it is alone");
            var fighters = sim.World.Find<Fighter>();
            if (withShield)   // bought at Earth Station after the first sale, put on the grid over the Cargo module
            {
                Locker.Of(sim.World, player).Items.Add("shield", 1, 1);
                sim.Send(new Command("fit.place:shield:1", player, new Vec2(CargoCell, 0)));
                for (int i = 0; i < 90 * Simulation.TickRate && (i < 2 || fighters.Get(player).Shield < fighters.Get(player).ShieldMax - 0.01f); i++) sim.Step();   // the new shield charges before the fight
            }
            sim.World.Bodies.Get(player) = Body.At(sim.World.Bodies.Get(raider).Pos + new Vec2((float)Math.Cos(seed * 1.3) * (8 + seed % 6 * 2), (float)Math.Sin(seed * 1.3) * (8 + seed % 6 * 2)));
            var full = fighters.Get(player).HpMax + fighters.Get(player).ShieldMax;
            Assert.That(fighters.Get(player).ShieldMax, withShield ? Is.EqualTo(100f) : Is.EqualTo(50f), "the start kit has one Shield, the fit two");
            Assert.That(fighters.Get(player).Shield, Is.EqualTo(fighters.Get(player).ShieldMax).Within(0.01f), "full shield before the fight");
            sim.Send(new Command(Combat.Sim.Combat.Focus, raider));
            sim.Send(new Command(Combat.Sim.Combat.Fire, raider));
            for (int i = 0; i < 90 * Simulation.TickRate && sim.World.Alive(raider) && sim.World.Alive(player); i++) sim.Step();
            won = !sim.World.Alive(raider) && sim.World.Alive(player);
            return won ? (fighters.Get(player).Hp + fighters.Get(player).Shield) / full : 0f;
        }

        static void Play(bool withShield, out float average, out int wins)
        {
            float sum = 0f; wins = 0;
            for (int seed = 1; seed <= Seeds; seed++)
            {
                var left = Fight(seed, withShield, out var won);
                sum += left; if (won) wins++;
                TestContext.Out.WriteLine($"shield {withShield} seed {seed}: won {won}, {left:P0} left");
            }
            average = sum / Seeds;
            TestContext.Out.WriteLine($"shield {withShield}: {wins}/{Seeds} won, {average:P1} left on average");
        }

        [Test]
        public void TheStartKitAloneLosesToTheLoneWakefulOnAverage()
        {
            Play(false, out var average, out var wins);
            Assert.That(wins, Is.LessThan(Seeds / 2), $"the raider wins most fights ({wins}/{Seeds} won by the Nano)");
            Assert.That(average, Is.LessThan(0.05f), $"on average the Nano is beaten ({average:P1} left)");
        }

        [Test]
        public void TheNanoWithOneBoughtShieldBeatsTheLoneWakefulNarrowly()
        {
            Play(true, out var average, out var wins);
            Assert.That(wins, Is.GreaterThan(Seeds / 2), $"the Nano wins most fights ({wins}/{Seeds})");
            Assert.That(average, Is.InRange(0.05f, 0.4f), $"a narrow win on average ({average:P1} left)");
        }
    }
}
