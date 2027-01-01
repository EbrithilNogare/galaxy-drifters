using System;
using System.Linq;
using GD.Core.Sim;
using GD.Data;
using GD.Features.Combat.Sim;
using GD.Features.Sol.Sim;
using NUnit.Framework;
using CombatApi = GD.Features.Combat.Sim.Combat;

namespace GD.App.Sim.Tests
{
    /// <summary>The ram of the Krett (data/foes.json "lance" with "ram", 04-combat-death.md → The ram) with a Krett that really flies: it brakes behind its lane, flies along it, hits who stayed in it, and ends up behind who stepped out.</summary>
    public class RamTests
    {
        static readonly DataSet Data = AppSimTests.RepoData();

        struct Seen { public float Lost, Slid, Flown; public int Rams, Hits; public bool Passed; }

        static Seen Fight(string ship, string foe, int seed, bool steps, int rams)
        {
            var sim = LanceTests.Game(ship, foe, seed, out var player, out var enemy);
            var cls = sim.World.Npcs.Get(enemy).Class;
            var at = sim.World.Bodies.Get(enemy).Pos;
            sim.World.Find<Pilot>().Set(enemy, new Pilot { Class = cls, Kind = CastKind.Crew, Member = -1, Heading = Heading.North, PrevHeading = Heading.North, Target = at, Wait = 100000 });
            var fighters = sim.World.Find<Fighter>();
            var seen = new Seen(); var react = -1; var way = Vec2.Zero; var from = Vec2.Zero; var side = 1f;
            for (var i = 0; i < 20 * rams * Simulation.TickRate && (seen.Rams < rams || fighters.Get(enemy).Ramming); i++)
            {
                if (react >= 0 && react-- == 0) { sim.Send(new Command(Commands.MoveTo, player, sim.World.Bodies.Get(player).Pos + new Vec2(-way.Y, way.X) * (15f * side))); side = -side; }
                sim.Send(new Command(CombatApi.Heal, player));
                sim.Step();
                var f = fighters.Get(player);
                seen.Lost += f.HpMax + f.ShieldMax - f.Hp - f.Shield;
                foreach (var e in sim.Events.Items)
                {
                    if (e.Entity != enemy) continue;
                    if (e.Type == CombatApi.LanceLocks) { way = e.Point; from = sim.World.Bodies.Get(enemy).Pos; if (steps) react = Simulation.Ticks(LanceTests.Reaction); }
                    if (e.Type == CombatApi.LanceRams) { seen.Rams++; seen.Slid = Math.Max(seen.Slid, (sim.World.Bodies.Get(enemy).Pos - from).Length); from = sim.World.Bodies.Get(enemy).Pos; }
                    if (e.Type != CombatApi.LanceBurns) continue;
                    if (e.Other == player) seen.Hits++;
                    else
                    {
                        seen.Flown = (sim.World.Bodies.Get(enemy).Pos - from).Length;
                        var on = sim.World.Bodies.Get(enemy).Pos - sim.World.Bodies.Get(player).Pos;
                        seen.Passed = on.X * way.X + on.Y * way.Y > 0f;
                    }
                }
            }
            return seen;
        }

        [Test]
        public void WhoStaysInTheLaneIsRammedAndWhoStepsOutNeverIs([Values("krett_scout", "krett_warship")] string foe, [Values("nano", "micro", "mili", "mids", "midt", "bigs", "bigt", "max", "maxs", "maxf", "maxt")] string ship)
        {
            var stands = Fight(ship, foe, 1, false, 3); var steps = Fight(ship, foe, 1, true, 3);
            TestContext.Out.WriteLine($"RAM {foe} {ship}: stands lost {stands.Lost:0} hit {stands.Hits}/{stands.Rams}, steps lost {steps.Lost:0} hit {steps.Hits}/{steps.Rams}, slid {steps.Slid:0.0}, flown {steps.Flown:0.0}, passed {steps.Passed}");
            Assert.That((stands.Rams, stands.Hits), Is.EqualTo((3, 3)));
            Assert.That((steps.Rams, steps.Hits), Is.EqualTo((3, 0)));
            Assert.That(steps.Passed, "it is past the ship, its back to the guns");
            Assert.That(steps.Slid, Is.LessThan(2.5f), "it stands behind its lane");
            Assert.That(steps.Flown, Is.EqualTo(Data.Get(Foe.Topic()).Single(x => x.Id == foe).Lance.Length).Within(2.5f));
            Assert.That(steps.Lost, Is.LessThan(stands.Lost));
            if (ship == "max") Assert.That(steps.Lost, Is.LessThan(0.6f * stands.Lost));
        }
    }
}
