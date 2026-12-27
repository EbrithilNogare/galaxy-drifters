using System;
using System.Collections.Generic;
using System.Linq;
using GD.Core.Sim;
using GD.Features.Achievements.Sim;
using GD.Features.Combat.Sim;
using GD.Features.Hush.Sim;
using GD.Features.Levels.Sim;
using GD.Features.Mining.Sim;
using NUnit.Framework;

namespace GD.App.Sim.Tests
{
    public partial class HollowTests
    {
        int Gems => sim.World.Find<Antimatter>() is { } store && store.Has(player) ? store.Get(player).Amount : 0;

        /// <summary>A Max beside the star, one of the swarm held <paramref name="away"/> cells from it, the others far off.</summary>
        int One(string foe, float away = 14f)
        {
            Game(Beside());
            Until(HushPhase.Out, 200f, () => Stay(Beside()));
            sim.Step(10 * Simulation.TickRate);
            var one = Out.First(id => N(id).FoeId == foe);
            Keep(one, away, 2);
            return one;
        }

        void Keep(int one, float away, int ticks, Action each = null)
        {
            for (int i = 0; i < ticks; i++)
            {
                Stay(Beside()); F(player).Hp = F(player).HpMax;
                foreach (var id in Out) sim.World.Bodies.Get(id) = Body.At(id == one ? Beside() + new Vec2(away, 0f) : Beside() + new Vec2(-500f, 20f * id));
                sim.Step();
                each?.Invoke();
            }
        }

        [TestCase("hush_scout")]
        [TestCase("hush_worker")]
        public void ABeatenOneFallsApartLosesItsLootOnceKnitsItselfTogetherAndIsNoKill(string foe)
        {
            var one = One(foe);
            var said = new List<string>();
            int apart = 0, knit = 0, shed = 0;
            void Note() { foreach (var e in sim.Events.Items) { said.Add(e.Type); if (e.Entity == one && e.Type == ShipEvents.FellApart) { apart = sim.Tick; shed = e.Other; } if (e.Entity == one && e.Type == ShipEvents.Knitted) knit = sim.Tick; } }
            var xp = sim.World.Find<Experience>().Get(player).Xp;
            var gems = Gems;
            var counts = sim.World.Find<Achieved>().Get(player).Counts.ToArray();
            for (var times = 1; times <= 2; times++)
            {
                apart = knit = 0;
                sim.Send(new Command(Combat.Fire, one));
                Keep(one, 14f, 60 * Simulation.TickRate, Note);
                Assert.That(apart, Is.GreaterThan(0), "it fell apart");
                Assert.That(Seconds(knit - apart), Is.EqualTo(Kind(foe).Mends).Within(.1f), "and was whole again after the time in the data");
                Assert.That(said.Count(t => t == ShipEvents.FellApart), Is.EqualTo(times), "once each time");
                Assert.That((F(one).Hp, N(one).Apart), Is.EqualTo((F(one).HpMax, 0)));
                var loot = sim.World.Find<Wreck>().Get(shed);
                Assert.That((loot.Shed, loot.Loot), Is.EqualTo((true, new[] { "voidglass", "scrap" })));
                Assert.That(loot.Pieces[0], Is.InRange(1, 4));
                Assert.That(Enumerable.Range(1, sim.World.NextId - 1).Count(id => sim.World.Find<Wreck>().Has(id)), Is.EqualTo(times), "its loot, once each time, and no wreck of a ship");
            }
            Assert.That(said, Has.None.EqualTo(Combat.Destroyed).And.None.EqualTo(Combat.EnemyKilled).And.None.EqualTo(Combat.BossKilled));
            Assert.That((sim.World.Find<Experience>().Get(player).Xp, Gems), Is.EqualTo((xp, gems)));
            var kills = sim.World.Find<Achieved>().Get(player).Ids.ToList();
            foreach (var id in new[] { "kills", "bosses" }) Assert.That(sim.World.Find<Achieved>().Get(player).Counts[kills.IndexOf(id)], Is.EqualTo(counts[kills.IndexOf(id)]), id);
        }

        [Test]
        public void InPiecesItDoesNothingAndCannotBeHit()
        {
            var one = One("hush_scout");
            F(one).Hp = 1f;
            sim.Send(new Command(Combat.Fire, one));
            Keep(one, 14f, 60);
            Assert.That(N(one).Apart, Is.GreaterThan(0));
            Assert.That(F(player).Target, Is.Zero, "the guns let go of it");
            sim.Send(new Command(Combat.Fire, one));
            var beams = 0;
            Keep(one, 14f, 10 * Simulation.TickRate, () => { if (F(one).Beaming || F(player).Beaming) beams++; });
            Assert.That((F(player).Target, beams, F(one).Angry, F(one).Hp, Cloaked.Is(sim.World, one)), Is.EqualTo((0, 0, false, 0f, true)), "no target, no shot, no map");
        }

        [Test]
        public void WhatFellOffIsPickedUpAndOreWithoutRoomStaysThere()
        {
            var one = One("hush_worker");
            F(one).Hp = 1f;
            var shed = 0;
            sim.Send(new Command(Combat.Fire, one));
            Keep(one, 14f, 60, () => { foreach (var e in sim.Events.Items) if (e.Type == ShipEvents.FellApart) shed = e.Other; });
            sim.World.Find<Wreck>().Get(shed).Pieces = new[] { 3, 2 };
            ref var hold = ref sim.World.Find<Hold>().Get(player);
            hold.Items.Add("iron", hold.Capacity - hold.Items.Total - 1);   // room for one
            var rest = 0;
            void Note() { foreach (var e in sim.Events.Items) if (e.Type == Combat.NoRoom) rest = e.Other; }
            sim.Send(new Command(Pickups.Take, shed));
            Keep(one, 14f, 5, Note);
            var salvage = sim.World.Find<Salvage>().Get(player).Items;
            Assert.That((Hold.Count(sim.World, player, "voidglass"), salvage.Of("scrap")), Is.EqualTo((1, 2)));
            Assert.That(rest, Is.GreaterThan(shed));
            Assert.That(sim.World.Find<Wreck>().Get(rest).Pieces, Is.EqualTo(new[] { 2, 0 }));
            var before = rest; rest = 0;
            sim.Send(new Command(Pickups.Take, before));
            Keep(one, 14f, 5, Note);
            Assert.That((rest, sim.World.Pickups.Get(before).Taken, Hold.Count(sim.World, player, "voidglass")), Is.EqualTo((before, 0, 1)), "a full hold takes nothing");
            sim.World.Find<Hold>().Get(player).Items.Clear();
            sim.Send(new Command(Pickups.Take, before));
            Keep(one, 14f, 5);
            Assert.That(Hold.Count(sim.World, player, "voidglass"), Is.EqualTo(2));
        }

        [Test]
        public void OneInPiecesGoesHomeWithTheOthers()
        {
            Game(Beside());
            Until(HushPhase.Out, 200f, () => Stay(Beside()));
            while (Swarm.Left > 5 * Simulation.TickRate) { Stay(Beside()); F(player).Hp = F(player).HpMax; sim.Step(); }
            var one = Out[0];
            var nearest = Plan.Stars[0].At + new Vec2(45f, 0f);
            sim.World.Bodies.Get(one) = Body.At(nearest);
            F(one).Hp = 1f;
            sim.World.Npcs.Get(one).Apart = 39 * Simulation.TickRate; F(one).Hp = 0f;
            Assert.That(Until(HushPhase.Home, 20f, () => Stay(Beside())), Is.True);
            Assert.That(N(one).Apart, Is.GreaterThan(0));
            Assert.That(Until(HushPhase.Calm, 60f, () => Stay(Beside())), Is.True);
            Assert.That(sim.World.Alive(one), Is.False);
        }

        // ---- how strong a swarm is

        struct Fight { public int Swarms, Falls, Glass, Scrap; public float Left, Least; }

        /// <summary>A pilot who stands beside the star and shoots the nearest one he sees, never leaving, through that many swarms in a row: no calm and no warning between them (the clock of the star is turned on); what lies about is picked up at the end of each.</summary>
        Fight Stand(ulong seed, int most, bool smallFirst = false, LairKit kit = null)
        {
            Game(Beside(), seed, kit);
            var r = new Fight { Least = 1f };
            var drops = new List<int>();
            var full = F(player).HpMax + F(player).ShieldMax;
            var cls = sim.World.Ships.Get(player).Class;
            for (int i = 0; i < 1200 * Simulation.TickRate; i++)
            {
                if (Swarm.Phase == HushPhase.Calm) { if (Swarm.Swarms == most) break; Swarm.Left = Math.Min(Swarm.Left, 1); }
                if (Swarm.Phase == HushPhase.Waking && Swarm.Swarms > 0) Swarm.Left = Math.Min(Swarm.Left, 1);
                var here = Pos(player);
                if (i % 5 == 0 && !(F(player).Firing && F(player).Target != 0))
                {
                    var one = Out.Where(id => N(id).Apart == 0 && !Cloaked.Is(sim.World, id)).OrderBy(id => smallFirst ? F(id).HpMax : 0f).ThenBy(id => (Pos(id) - here).Length).FirstOrDefault();
                    if (one != 0) sim.Send(new Command(Combat.Fire, one));
                }
                if ((here - Beside()).Length > 1f && i % 15 == 0) sim.Send(new Command(Commands.MoveTo, player, Beside()));
                sim.Step();
                if (sim.World.Ships.Get(player).Class != cls) break;
                r.Swarms = Swarm.Phase == HushPhase.Calm ? Swarm.Swarms : Swarm.Swarms - 1;
                r.Left = (F(player).Hp + F(player).Shield) / full;
                r.Least = Math.Min(r.Least, F(player).Hp / F(player).HpMax);
                foreach (var e in sim.Events.Items) if (e.Type == ShipEvents.FellApart) { r.Falls++; if (e.Other != 0) drops.Add(e.Other); }
            }
            var wrecks = sim.World.Find<Wreck>();
            foreach (var d in drops) { r.Glass += wrecks.Get(d).Pieces[0]; r.Scrap += wrecks.Get(d).Pieces[1]; }
            TestContext.Out.WriteLine($"SWARM {kit ?? Max} seed {seed}: {r.Swarms}/{most} swarms, left {r.Left:0.00}, hull at its worst {r.Least:0.00}, fell apart {r.Falls}, voidglass {r.Glass}, scrap {r.Scrap}");
            return r;
        }

        [Test]
        public void AMaxThatFightsSurvivesOneSwarmAndNotThreeInARowStanding()
        {
            const int Seeds = 16;
            var once = Enumerable.Range(1, Seeds).Select(s => Stand((ulong)s, 1, true)).ToArray();
            var held = once.Count(r => r.Swarms == 1);
            var thrice = Enumerable.Range(1, Seeds).Select(s => Stand((ulong)s, 3)).ToArray();
            Assert.That(held, Is.EqualTo(Seeds));
            Assert.That(thrice.Count(r => r.Swarms == 3), Is.LessThanOrEqualTo(1), $"of {Seeds}");
        }

        [Test]
        public void FightingASwarmGivesFarLessVoidglassThanMiningBesideTheStarForAsLong()
        {
            var fought = Enumerable.Range(1, 5).Average(s => Stand((ulong)s, 1, true).Glass);
            var mined = Enumerable.Range(1, 5).Average(s =>
            {
                Game(Beside(), (ulong)s);   // the calm of the arrival is not over in this time: nobody disturbs him
                for (int i = 0; i < 45 * Simulation.TickRate; i++)
                {
                    if (i % 10 == 0 && !Busy())
                    {
                        var rocks = sim.World.Find<Rock>();
                        var here = Pos(player);
                        var next = Enumerable.Range(1, sim.World.NextId - 1).Where(id => rocks.Has(id) && rocks.Get(id).Ore == "voidglass" && sim.World.Pickups.Get(id).Taken == 0 && (Pos(id) - Plan.Stars[0].At).Length <= Plan.Ore).OrderBy(id => (Pos(id) - here).Length).FirstOrDefault();
                        if (next != 0) sim.Send(new Command(Pickups.Take, next));
                    }
                    sim.Step();
                }
                return Hold.Count(sim.World, player, "voidglass") * Plan.HuntSeconds / 45f;
            });
            TestContext.Out.WriteLine($"LOOT of a swarm {fought:0} voidglass, mined in the same {Plan.HuntSeconds:0} s {mined:0}");
            Assert.That(mined, Is.GreaterThan(4f * fought));
        }

        bool Busy() => sim.World.Find<Errand>().Get(player).Count > 0;

        [Test]
        public void AShipLostWhileOneLiesInPiecesEndsTheSwarmToo()
        {
            var one = One("hush_scout");
            sim.Send(new Command(Combat.Fire, one));
            Keep(one, 14f, 30 * Simulation.TickRate, () => { });
            for (int i = 0; i < 40 * Simulation.TickRate && N(one).Apart == 0; i++) Keep(one, 14f, 1);
            Assert.That(N(one).Apart, Is.GreaterThan(0), "it lies in pieces");
            sim.World.Bodies.Get(player) = Body.At(new Vec2(1100f, 0f));
            F(player).Hp = 1f; F(player).Shield = 0f;
            for (int i = 0; i < 300 && Swarm.Phase == HushPhase.Out; i++) { if (F(player).Shield > 0f) F(player).Shield = 0f; sim.Step(); }
            Assert.That(Swarm.Phase, Is.EqualTo(HushPhase.Home));
            Assert.That(Until(HushPhase.Calm, 90f), Is.True, "the pieces go home as well");
            Assert.That(Out, Is.Empty);
        }

        [Test]
        public void AGameSavedInTheMiddleOfASwarmLoadsToACalmStar()
        {
            Game(Beside());
            Until(HushPhase.Out, 200f, () => Stay(Beside()));
            var save = GameSave.Capture(sim, player, new SaveData { System = "hollow" }, 0);
            sim = NewGame.Create(1, Data, out player, save, 0);
            sim.Step(3);
            Assert.That((Swarm.Phase, Out.Length), Is.EqualTo((HushPhase.Calm, 0)));
        }
    }
}
