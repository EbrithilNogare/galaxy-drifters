using System;
using System.Collections.Generic;
using GD.Core.Sim;
using GD.Data;
using NUnit.Framework;

namespace GD.App.Sim.Tests
{
    /// <summary>The Wakeful as fights (decisions 2026-12-19: the Wakeful become a people with a raider, a hunter and a leader): who beats whom with the kits a player can really have by then. Both sides stand where they are and fire (nothing
    /// is healed), over <see cref="Seeds"/> starting distances; the tables are in the test output. The tutorial raider "mili" is FirstFightTests' business and stays as it was.</summary>
    public class WakefulFightTests
    {
        const int Seeds = 12;

        /// <summary>A ship and what is fitted in it: lasers outside (module id, level, how many), a thruster in every engine slot, the inner modules in order (module id, level, how many).</summary>
        sealed class Kit
        {
            public string Ship, Laser = "laser";
            public int LaserMark = 1, Lasers;
            public (string Module, int Mark, int Count)[] Inner = Array.Empty<(string, int, int)>();
            public override string ToString() => $"{Ship} {Lasers}x{Laser}{LaserMark} + " + string.Join(" ", Array.ConvertAll(Inner, i => $"{i.Count}x{i.Module}{i.Mark}"));
        }

        static readonly Kit Micro = new Kit { Ship = "micro", Lasers = 1, Inner = new[] { ("shield", 1, 2), ("generator", 1, 1) } };
        static readonly Kit Mili = new Kit { Ship = "mili", Lasers = 2, Inner = new[] { ("shield", 1, 3), ("generator", 1, 1) } };
        static readonly Kit MidSpeed = new Kit { Ship = "mids", Lasers = 4, LaserMark = 2, Inner = new[] { ("shield", 2, 2), ("generator", 2, 1) } };
        static readonly Kit BigSpeed = new Kit { Ship = "bigs", Lasers = 6, LaserMark = 2, Inner = new[] { ("shield", 2, 8), ("generator", 2, 2) } };

        static DataSet Repo() => AppSimTests.RepoData();

        /// <summary>The module's cells: a module that grows takes its level's size (data/marks.json), the others one cell.</summary>
        static (int w, int h) Size(DataSet data, string module, int mark) => Mark.Find(data, mark).SizeFor(ModuleKind.Find(data, module));

        /// <summary>Fits the ship flown with the kit (the modules are given first, then placed as a player would: first free cell).</summary>
        static void Fit(Simulation sim, DataSet data, int player, Kit kit)
        {
            sim.World.Ships.Get(player).Class = kit.Ship;
            sim.Step(2);
            ShipShape? found = null;
            foreach (var c in data.Get(Ships.Topic())) if (c.Id == kit.Ship) found = c.Shape;
            var shape = found.Value;
            var stock = Locker.Of(sim.World, player).Items;
            stock.Add("thruster", 1, shape.Engines);
            stock.Add(kit.Laser, kit.LaserMark, kit.Lasers);
            for (var e = 0; e < shape.Engines; e++) sim.Send(new Command("fit.place:thruster:1", player, new Vec2(shape.Inner + e, 0)));
            for (var l = 0; l < kit.Lasers; l++) sim.Send(new Command($"fit.place:{kit.Laser}:{kit.LaserMark}", player, new Vec2(shape.Inner + shape.Engines + l, 0)));
            var taken = new bool[shape.Floors, shape.W, shape.H];
            foreach (var (module, mark, count) in kit.Inner)
            {
                stock.Add(module, mark, count);
                var (w, h) = Size(data, module, mark);
                for (var n = 0; n < count; n++)
                {
                    var placed = false;
                    for (var f = 0; f < shape.Floors && !placed; f++)
                        for (var y = 0; y + h <= shape.H && !placed; y++)
                            for (var x = 0; x + w <= shape.W && !placed; x++)
                            {
                                var free = true;
                                for (var dy = 0; dy < h; dy++) for (var dx = 0; dx < w; dx++) free &= !taken[f, x + dx, y + dy];
                                if (!free) continue;
                                for (var dy = 0; dy < h; dy++) for (var dx = 0; dx < w; dx++) taken[f, x + dx, y + dy] = true;
                                sim.Send(new Command($"fit.place:{module}:{mark}", player, new Vec2(f * shape.W * shape.H + y * shape.W + x, 0)));
                                placed = true;
                            }
                    Assert.That(placed, $"{kit}: no room for {module} {mark}");
                }
            }
            sim.Step(3);
            var st = sim.World.Stats.Get(player);
            TestContext.Out.WriteLine($"FIGHT stats {kit}: dps {st.Dps} shield {st.Shield} regen {st.Regen} speed {st.Speed} reachLevel {st.GunLevel}");
        }

        /// <summary>One fight: the player's ship (fitted with the kit) against one enemy of that foe id, standing 8 to 18 cells apart, until one is dead or two minutes have passed. Returns the share of HP and shield the ship has left (0: lost).</summary>
        static float Fight(Kit kit, string foe, string foeClass, int seed, out bool won, out float seconds)
        {
            var data = Repo();
            var sim = NewGame.Bare((ulong)seed, data, out var player);
            Fit(sim, data, player, kit);
            var fighters = sim.World.Find<GD.Features.Combat.Sim.Fighter>();
            for (var i = 0; i < 90 * Simulation.TickRate && fighters.Get(player).Shield < fighters.Get(player).ShieldMax - 0.01f; i++) sim.Step();
            var enemy = sim.World.Create();
            var at = new Vec2(300, 300);
            sim.World.Bodies.Set(enemy, Body.At(at));
            sim.World.Npcs.Set(enemy, new Npc { Class = foeClass, Foe = foe == foeClass ? null : foe });
            sim.World.Bodies.Get(player) = Body.At(at + new Vec2((float)Math.Cos(seed * 1.3) * (8 + seed % 6 * 2), (float)Math.Sin(seed * 1.3) * (8 + seed % 6 * 2)));
            sim.Step(2);
            var full = fighters.Get(player).HpMax + fighters.Get(player).ShieldMax;
            sim.Send(new Command(GD.Features.Combat.Sim.Combat.Focus, enemy));
            sim.Send(new Command(GD.Features.Combat.Sim.Combat.Fire, enemy));
            var tick = 0;
            for (; tick < 120 * Simulation.TickRate && sim.World.Alive(enemy) && sim.World.Ships.Get(player).Class == kit.Ship; tick++) sim.Step();   // a lost ship wakes as the free one
            seconds = tick / (float)Simulation.TickRate;
            won = !sim.World.Alive(enemy) && sim.World.Ships.Get(player).Class == kit.Ship;
            return won ? (fighters.Get(player).Hp + fighters.Get(player).Shield) / full : 0f;
        }

        static (int wins, float average) Play(Kit kit, string foe, string foeClass)
        {
            float sum = 0f; var wins = 0; float time = 0f;
            for (var seed = 1; seed <= Seeds; seed++)
            {
                var left = Fight(kit, foe, foeClass, seed, out var won, out var seconds);
                sum += left; time += seconds; if (won) wins++;
            }
            TestContext.Out.WriteLine($"FIGHT {kit.Ship} [{kit}] vs {foe}: {wins}/{Seeds} won, {sum / Seeds:P1} left on average, {time / Seeds:0.0} s");
            return (wins, sum / Seeds);
        }

        [Test]
        public void AMicroWithAKitOfTwoShieldsAndAGeneratorBeatsTheKiterAsItBeatsTheRaider()
        {
            var (wins, average) = Play(Micro, "kiter", "mili");
            Assert.That(wins, Is.GreaterThanOrEqualTo(Seeds - 1), "the Micro wins");
            Assert.That(average, Is.InRange(0.15f, 0.7f), $"not for free ({average:P1} left)");
            Play(Micro, "mili", "mili");
        }

        [Test]
        public void AMicroWithTheFirstLaserAndTwoShieldsBeatsAMiningCrew()
        {
            var (wins, average) = Play(Micro, "midt", "midt");
            Assert.That(wins, Is.EqualTo(Seeds));
            Assert.That(average, Is.InRange(0.1f, 0.5f), $"shields, not a better gun, win it ({average:P1} left)");
        }

        [Test]
        public void TheHunterIsBeatenNarrowlyByAMidSpeedWithLevelTwoLasersAndShieldsAndBeatsAMiliWithLevelOne()
        {
            var (wins, average) = Play(MidSpeed, "bigs", "bigs");
            Assert.That(wins, Is.GreaterThanOrEqualTo(Seeds - 1), "the Mid Speed wins");
            Assert.That(average, Is.InRange(0.10f, 0.45f), $"narrowly ({average:P1} left on average)");
            var (miliWins, _) = Play(Mili, "bigs", "bigs");
            Assert.That(miliWins, Is.EqualTo(0), "a Mili with a level 1 kit loses to it");
        }

        [Test]
        public void TheLeaderBeatsThatMidSpeedClearlyAndABigSpeedWithAStrongKitBeatsTheLeader()
        {
            var (wins, _) = Play(MidSpeed, "maxf", "maxf");
            Assert.That(wins, Is.EqualTo(0), "the Mid Speed that beat the hunter loses to the leader");
            var (bigWins, average) = Play(BigSpeed, "maxf", "maxf");
            Assert.That(bigWins, Is.GreaterThan(Seeds / 2), "a Big Speed with six level 2 lasers and eight level 2 shields wins");
            Assert.That(average, Is.InRange(0.05f, 0.5f), $"hard ({average:P1} left)");
            Play(BigSpeed, "bigs", "bigs");
        }
    }
}
