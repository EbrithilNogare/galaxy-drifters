using GD.App.Sim;
using GD.App.Sim.Tests;
using GD.Core.Sim;
using GD.Features.Combat.Sim;
using NUnit.Framework;

namespace GD.Features.Combat.Tests
{
    /// <summary>The first fight (decisions 2026-12-19): the lone Wakeful near Mars loses to the ship every game starts with, and only just. Nothing is healed or bought, and it flies as it likes.</summary>
    public class FirstFightTests
    {
        [Test]
        public void TheStarterNanoBeatsTheLoneWakefulNarrowly()
        {
            var sim = NewGame.Create(1, AppSimTests.RepoData(), out var player);
            sim.Step(2);   // Sol makes its whole cast in two ticks, Combat arms it
            var npcs = sim.World.Npcs;
            int raider = 0, raiders = 0;
            for (int id = 1; id < sim.World.NextId; id++)
                if (npcs.Has(id) && !npcs.Get(id).Friendly && npcs.Get(id).Class == "mili") { raider = id; raiders++; }
            Assert.That(raiders, Is.EqualTo(1), "it is alone");
            sim.World.Bodies.Get(player) = Body.At(sim.World.Bodies.Get(raider).Pos + new Vec2(12, 0));
            var fighters = sim.World.Find<Fighter>();
            var full = fighters.Get(player).HpMax + fighters.Get(player).ShieldMax;
            sim.Send(new Command(Combat.Sim.Combat.Focus, raider));
            sim.Send(new Command(Combat.Sim.Combat.Fire, raider));
            for (int i = 0; i < 60 * Simulation.TickRate && sim.World.Alive(raider); i++) sim.Step();
            Assert.That(sim.World.Alive(raider), Is.False, "the starter Pulse Laser kills it within a minute");
            Assert.That(sim.World.Alive(player), Is.True, "the Nano lives");
            var left = (fighters.Get(player).Hp + fighters.Get(player).Shield) / full;
            Assert.That(left, Is.InRange(0.1f, 0.45f), $"a narrow win: {left:P0} of HP and shield left");
        }
    }
}
