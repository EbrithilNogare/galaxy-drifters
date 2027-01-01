using System;
using System.Collections.Generic;
using System.Linq;
using GD.Core.Sim;
using GD.Data;
using GD.Features.Combat.Sim;
using NUnit.Framework;
using CombatApi = GD.Features.Combat.Sim.Combat;

namespace GD.App.Sim.Tests
{
    /// <summary>The Tesk surveyor (docs/design/04-combat-death.md → The surveyor): its mines step along a grid towards the ship; they are gone with it, so it is the one to shoot first.</summary>
    public class SurveyorTests
    {
        static readonly DataSet Data = AppSimTests.RepoData();
        static MineGrid Grid => Data.Get(Foe.Topic()).Single(f => f.Id == "tesk_worker").Mines;

        /// <summary>A Max of hour 121 and the Tesk that hunt it, the surveyor the last of them.</summary>
        static Simulation Pack(out int player, out List<int> pack, params string[] others)
        {
            var kit = HuntPilot.Everyday(HuntPilot.Path.Single(p => p.System == "tessar").Kit);
            var sim = kit.Game(Data, 1, new Vec2(300f, 330f), out player, "tessar");
            sim.Step(3);
            pack = new List<int>();
            foreach (var foe in others.Append("tesk_worker"))
            {
                var f = Data.Get(Foe.Topic()).Single(x => x.Id == foe);
                var id = sim.World.Create();
                sim.World.Bodies.Set(id, Body.At(sim.World.Bodies.Get(player).Pos + new Vec2(22f + pack.Count * 3f, pack.Count * 7f - 8f)));
                sim.World.Npcs.Set(id, new Npc { Class = f.ClassId, Foe = foe });
                pack.Add(id);
            }
            sim.Step(2);
            sim.Send(new Command(CombatApi.Fire, pack[0]));
            var fighters = sim.World.Find<Fighter>();
            for (int i = 0; i < 60 && !fighters.Get(pack[0]).Angry; i++) sim.Step();
            sim.Send(new Command(CombatApi.Fire, pack[0]));   // stops: one hit wakes them all
            sim.Step();
            return sim;
        }

        static Mine[] Lying(Simulation sim, int surveyor) => sim.World.Find<Fighter>().Get(surveyor).Mines.Where(m => m.Fuse != Mine.None).ToArray();

        [Test]
        public void ItsMinesStepAlongOneGridOnOneBeatTowardsTheShipAndNeverMoreThanItsCount()
        {
            var sim = Pack(out var player, out var pack);
            bool OnGrid(Vec2 p) => Math.Abs(p.X / Grid.Apart - Math.Round(p.X / Grid.Apart)) + Math.Abs(p.Y / Grid.Apart - Math.Round(p.Y / Grid.Apart)) < 1e-3;
            int laid = 0, steps = 0;
            for (int i = 0; i < 20 * Simulation.TickRate; i++)
            {
                sim.Send(new Command(CombatApi.Heal, player));
                var before = Lying(sim, pack[0]);
                sim.Step();
                var me = sim.World.Bodies.Get(player).Pos;
                foreach (var e in sim.Events.Items)
                    if (e.Type == CombatApi.MineLaid) { laid++; Assert.That((e.Point - me).Length, Is.InRange(Grid.From - 2f * Grid.Apart, Grid.From + 2f * Grid.Apart), "far enough to be seen"); }
                var now = Lying(sim, pack[0]);
                Assert.That(now.Length, Is.LessThanOrEqualTo(Grid.Count));
                Assert.That(now.All(m => OnGrid(m.At)), "on the grid");
                Assert.That(now.Select(m => m.At).Distinct().Count(), Is.EqualTo(now.Length), "one on a field");
                var moved = now.Where(m => before.All(b => (b.At - m.At).Length > .1f) && (m.Before - m.At).Length > .1f).ToArray();
                foreach (var m in moved) { steps++; Assert.That((m.At - me).Length, Is.LessThan((m.Before - me).Length)); Assert.That((m.At - m.Before).Length, Is.LessThan(Grid.Apart * 1.5f), "one field"); }
            }
            Assert.That(laid, Is.GreaterThan(5));
            Assert.That(steps, Is.GreaterThan(5));
        }

        [Test]
        public void AShipThatStaysIsHitAndOneThatFliesOnIsNot()
        {
            foreach (var flies in new[] { true, false })
            {
                var sim = Pack(out var player, out var pack);
                var hits = 0;
                for (int i = 0; i < 20 * Simulation.TickRate; i++)
                {
                    sim.Send(new Command(CombatApi.Heal, player));
                    if (flies && i % 5 == 0) sim.Send(new Command(Commands.MoveTo, player, sim.World.Bodies.Get(pack[0]).Pos + new Vec2(MathF.Cos(i / 60f), MathF.Sin(i / 60f)) * 26f));   // round the surveyor
                    sim.Step();
                    foreach (var e in sim.Events.Items) if (e.Type == CombatApi.MineBursts && e.Other == player) hits++;
                }
                TestContext.Out.WriteLine($"SURVEYOR alone for 20 s: {(flies ? "flies on" : "stays")}: {hits} hits");
                if (flies) Assert.That(hits, Is.LessThanOrEqualTo(2)); else Assert.That(hits, Is.GreaterThanOrEqualTo(4));
            }
        }

        [Test]
        public void TheWholeFieldGoesDarkWhenTheSurveyorDiesOrCalms()
        {
            foreach (var dies in new[] { true, false })
            {
                var sim = Pack(out var player, out var pack, "tesk_warship");
                for (int i = 0; i < 8 * Simulation.TickRate; i++) { sim.Send(new Command(CombatApi.Heal, player)); sim.Step(); }
                Assert.That(Lying(sim, pack[1]).Length, Is.GreaterThan(0));
                if (dies) sim.World.Destroy(pack[1]); else sim.World.Bodies.Get(player) = Body.At(new Vec2(-500f, -400f));
                var bursts = 0;
                for (int i = 0; i < 30 * Simulation.TickRate; i++) { sim.Step(); if (i > 20 * Simulation.TickRate) bursts += sim.Events.Items.ToArray().Count(e => e.Type == CombatApi.MineBursts); }
                Assert.That(bursts, Is.Zero);
                if (!dies) Assert.That(Lying(sim, pack[1]), Is.Empty, "it calmed: the field is gone");
            }
        }

        /// <summary>What its mines did to a ship that shoots the group in that order, flies straight at its targets and steps out of the circles the others lay (but does not look where the mines are).</summary>
        static (float hurt, float seconds) Clear(params int[] order)
        {
            var sim = Pack(out var player, out var pack, "tesk_warship", "tesk_warship", "tesk_scout", "tesk_scout");
            var fighters = sim.World.Find<Fighter>();
            var hurt = 0f;
            var circles = new List<(Vec2 At, float Near, int Until, bool Seen)>();
            for (int tick = 0; tick < 300 * Simulation.TickRate; tick++)
            {
                var target = order.Select(i => pack[i]).FirstOrDefault(id => sim.World.Alive(id));
                if (target == 0) return (hurt, tick / (float)Simulation.TickRate);
                var me = sim.World.Bodies.Get(player).Pos;
                var to = sim.World.Bodies.Get(target).Pos - me;
                circles.RemoveAll(c => c.Until < sim.Tick);
                var aside = HuntPilot.Aside(sim.World, fighters, player, me, new Dictionary<int, bool>(), circles);
                if (tick % 5 == 0) sim.Send(new Command(Commands.MoveTo, player, aside is { } way ? me + way * 12f : sim.World.Bodies.Get(target).Pos - to * (20f / Math.Max(to.Length, 0.1f))));
                if (to.Length < 30f && !(fighters.Get(player).Target == target && fighters.Get(player).Firing)) sim.Send(new Command(CombatApi.Fire, target));
                sim.Send(new Command(CombatApi.Heal, player));
                sim.Step();
                foreach (var e in sim.Events.Items)
                {
                    if (e.Type == CombatApi.MineBursts && e.Other == player) hurt += e.Value;
                    if (e.Type == CombatApi.SalvoMarks) { var s = fighters.Get(e.Entity).Salvo; circles.Add((e.Point, s.Near, sim.Tick + (int)(s.Fuse * Simulation.TickRate), true)); }
                }
            }
            return (hurt, 300f);
        }

        [Test]
        public void WhoShootsTheSurveyorFirstIsHurtMuchLessByItsMines()
        {
            var first = Clear(4, 0, 1, 2, 3);
            var last = Clear(0, 1, 2, 3, 4);
            TestContext.Out.WriteLine($"SURVEYOR first {first.hurt:0} damage by mines in {first.seconds:0.0} s, last {last.hurt:0} in {last.seconds:0.0} s");
            Assert.That(last.hurt, Is.GreaterThan(0f));
            Assert.That(first.hurt, Is.LessThan(last.hurt * 0.5f));
        }

        [TestCase("\"apart\": 10", "\"apart\": 13", "apart")]
        [TestCase("\"every\": 2, \"count\": 6", "\"every\": 2, \"count\": 0", "count")]
        public void WrongNumbersAreRefused(string from, string to, string names)
        {
            var files = AppSimTests.RepoFiles();
            Assert.That(files["foes"], Does.Contain(from));
            files["foes"] = files["foes"].Replace(from, to);
            Assert.That(() => DataSet.Load(files, FeatureList.Topics()), Throws.Exception.Message.Contains(names));
        }
    }
}
