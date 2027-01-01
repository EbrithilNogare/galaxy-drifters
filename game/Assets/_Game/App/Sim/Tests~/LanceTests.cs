using System;
using System.Linq;
using GD.Core.Sim;
using GD.Data;
using GD.Features.Combat.Sim;
using NUnit.Framework;
using CombatApi = GD.Features.Combat.Sim.Combat;

namespace GD.App.Sim.Tests
{
    /// <summary>The heavy shot one sees coming (data/foes.json "lance", 04-combat-death.md → The Lance): who steps aside when the line stands still is not hit, in every ship, and that is worth much more than standing.</summary>
    public class LanceTests
    {
        /// <summary>Seconds a person needs to see that the line stands still and to press.</summary>
        internal const float Reaction = 0.35f;
        static readonly DataSet Data = AppSimTests.RepoData();

        /// <summary>A game without anybody, the player in that class with a level 1 engine in every slot and nothing else, and one enemy that already hunts it.</summary>
        internal static Simulation Game(string ship, string foe, int seed, out int player, out int enemy, string gun = null)
        {
            var sim = NewGame.Bare((ulong)seed, Data, out player);
            sim.World.Ships.Get(player).Class = ship;
            sim.Step(2);
            var shape = Ships.Find(Data, ship).Shape;
            Locker.Of(sim.World, player).Items.Add("thruster", 1, shape.Engines);
            for (var e = 0; e < shape.Engines; e++) sim.Send(new Command("fit.place:thruster:1", player, new Vec2(shape.Inner + e, 0)));
            if (gun != null) { Locker.Of(sim.World, player).Items.Add(gun, 1, 1); sim.Send(new Command($"fit.place:{gun}:1", player, new Vec2(shape.Inner + shape.Engines, 0))); }
            sim.Step(3);
            Assert.That(sim.World.Stats.Get(player).Speed, Is.GreaterThan(0f), ship + " has its engines");
            var at = new Vec2(300, 300);
            var angle = seed * 1.3f;
            enemy = sim.World.Create();
            sim.World.Bodies.Set(enemy, Body.At(at));
            var f = Data.Get(Foe.Topic()).Single(x => x.Id == foe);
            sim.World.Npcs.Set(enemy, new Npc { Class = f.ClassId, Foe = foe == f.ClassId ? null : foe });
            sim.World.Bodies.Get(player) = Body.At(at + new Vec2(MathF.Cos(angle), MathF.Sin(angle)) * (16 + seed % 6 * 2));
            sim.Step(2);
            sim.Send(new Command(CombatApi.Fire, enemy));   // one hit turns it on you
            var fighters = sim.World.Find<Fighter>();
            for (var i = 0; i < 40 && !fighters.Get(enemy).Angry; i++) sim.Step();   // no longer: its first heavy shot comes soon
            sim.Send(new Command(CombatApi.Fire, enemy));
            sim.Step();
            if (!fighters.Get(enemy).Angry) { ref var e2 = ref fighters.Get(enemy); e2.Angry = e2.Firing = true; e2.Target = player; ref var n = ref sim.World.Npcs.Get(enemy); n.Follow = player; n.Keep = e2.Keep; }   // no laser is fitted: it is told
            return sim;
        }

        /// <summary>Runs on, whole again after every tick; returns what the enemy did to the ship and counts its burns.</summary>
        static float Lose(Simulation sim, int player, int enemy, float seconds, bool steps, out int burns, out int hits)
        {
            var fighters = sim.World.Find<Fighter>();
            float lost = 0f; burns = hits = 0;
            var side = 1f;
            int react = -1; var way = Vec2.Zero;
            for (var i = 0; i < seconds * Simulation.TickRate; i++)
            {
                sim.Send(new Command(CombatApi.Heal, player));
                sim.Step();
                if (react >= 0 && react-- == 0)
                {
                    sim.Send(new Command(Commands.MoveTo, player, sim.World.Bodies.Get(player).Pos + new Vec2(-way.Y, way.X) * (15f * side)));
                    side = -side;
                }
                lost += fighters.Get(player).HpMax - fighters.Get(player).Hp;
                foreach (var e in sim.Events.Items)
                {
                    if (e.Entity != enemy) continue;
                    if (e.Type == CombatApi.LanceBurns) { burns++; if (e.Other == player) hits++; }
                    if (e.Type == CombatApi.LanceLocks && steps) { react = Simulation.Ticks(Reaction); way = e.Point; }
                }
            }
            return lost;
        }

        [TestCase("bigs")] [TestCase("maxf")] [TestCase("oru")] [TestCase("wenna_scout")] [TestCase("wenna_warship")]
        public void WhoStepsAsideLosesAtLeastFortyPercentLessThanWhoStands(string foe)
        {
            float stood = 0f, stepped = 0f;
            for (var seed = 1; seed <= 20; seed++)
            {
                var a = Game("max", foe, seed, out var p, out var e);
                stood += Lose(a, p, e, 33f, false, out var burns, out var hits);
                Assert.That((burns, hits), Is.EqualTo((4, 4)), "who stands is hit every time");
                var b = Game("max", foe, seed, out p, out e);
                stepped += Lose(b, p, e, 33f, true, out _, out hits);
                Assert.That(hits, Is.Zero, "who steps aside never is");
            }
            TestContext.Out.WriteLine($"LANCE {foe}: stood {stood / 20:0}, stepped aside {stepped / 20:0}, {1 - stepped / stood:P0} less");
            Assert.That(stepped, Is.LessThan(0.6f * stood));
        }

        [Test]
        public void EveryShipGetsOutOfTheWayFromRest([Values("nano", "micro", "mili", "mids", "midt", "bigs", "bigt", "max", "maxs", "maxf", "maxt")] string ship)
        {
            var sim = Game(ship, "bigs", 3, out var player, out var enemy);
            Lose(sim, player, enemy, 8.5f, true, out var burns, out var hits);
            Assert.That((burns, hits), Is.EqualTo((1, 0)), "level 1 engines, standing still until the line does and a person's reaction later");
        }

        [Test]
        public void ItCarriesWhatItsBeamGaveUpSoWhoStandsLosesWhatTheDpsSays()
        {
            foreach (var f in Data.Get(Foe.Topic()).Where(x => x.Lance != null))
                Assert.That((f.Dps * f.Lance.Steady * (f.Lance.Cycle - f.Lance.Silent) + f.Lance.Damage(f.Dps)) / f.Lance.Cycle, Is.EqualTo(f.Dps).Within(0.01f), f.Id);
        }

        static int Said(Simulation sim, string type, int entity)
        {
            var n = 0;
            foreach (var e in sim.Events.Items) if (e.Type == type && e.Entity == entity) n++;
            return n;
        }

        [TestCase("wenna_scout")] [TestCase("wenna_warship")]
        public void AThreadSnapsWhenHerSilkIsTornAndThereIsNoOther(string foe)
        {
            var sim = Game("max", foe, 1, out var player, out var enemy);
            var fighters = sim.World.Find<Fighter>();
            while (!fighters.Get(enemy).LanceLocked) sim.Step();
            fighters.Get(enemy).Shield = 0f;
            sim.Step();
            Assert.That(Said(sim, CombatApi.LanceSnaps, enemy), Is.EqualTo(1));
            Assert.That(fighters.Get(enemy).LanceAiming, Is.False);
            fighters.Get(enemy).Quiet = 0;
            var lost = 0f; var burns = 0;
            for (var i = 0; i < 20 * Simulation.TickRate; i++)
            {
                fighters.Get(enemy).Quiet = 0;   // the fight goes on: no silk is spun
                sim.Send(new Command(CombatApi.Heal, player));
                sim.Step();
                lost += fighters.Get(player).HpMax - fighters.Get(player).Hp;
                burns += Said(sim, CombatApi.LanceBurns, enemy);
            }
            Assert.That(burns, Is.Zero);
            var f = Data.Get(Foe.Topic()).Single(x => x.Id == foe);
            Assert.That(lost, Is.InRange(0.3f * 20 * f.Dps, 0.65f * 20 * f.Dps), "only her steady beam is left");
        }

        [Test]
        public void NoShipIsLostToASingleShot()
        {
            var sim = Game("nano", "maxf", 2, out var player, out var enemy);
            var fighters = sim.World.Find<Fighter>();
            for (var i = 0; i < 9 * Simulation.TickRate; i++)
            {
                sim.Send(new Command(CombatApi.Heal, player));
                sim.Step();
                foreach (var e in sim.Events.Items)
                    if (e.Type == CombatApi.LanceBurns) { var p = fighters.Get(player); Assert.That(e.Other, Is.EqualTo(player)); Assert.That((p.Hp + p.Shield) / (p.HpMax + p.ShieldMax), Is.InRange(0.3f, 0.42f), "a leader's lance, worth six Nanos, leaves a whole one two fifths"); return; }
            }
            Assert.Fail("it never burned");
        }

        [Test]
        public void TheLineFollowsThenStandsStillAndAShipOutOfReachStartsItAgain()
        {
            var sim = Game("max", "bigs", 1, out var player, out var enemy);
            var fighters = sim.World.Find<Fighter>();
            while (!fighters.Get(enemy).LanceAiming) sim.Step();
            sim.World.Bodies.Get(player) = Body.At(sim.World.Bodies.Get(enemy).Pos + new Vec2(60f, 0f));
            sim.Step();
            Assert.That(fighters.Get(enemy).LanceAiming, Is.False, "gone: no line");
            sim.World.Bodies.Get(player) = Body.At(sim.World.Bodies.Get(enemy).Pos + new Vec2(0f, 20f));
            sim.Step();
            Assert.That(fighters.Get(enemy).LanceAiming, Is.True, "back: it aims from the beginning");
            while (!fighters.Get(enemy).LanceLocked) sim.Step();
            var way = fighters.Get(enemy).LanceWay;
            sim.World.Bodies.Get(player) = Body.At(sim.World.Bodies.Get(enemy).Pos + new Vec2(20f, 0f));
            sim.Step(5);
            Assert.That(fighters.Get(enemy).LanceWay, Is.EqualTo(way), "locked: it follows nobody");
        }
    }
}
