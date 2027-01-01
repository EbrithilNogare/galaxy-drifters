using System;
using System.Collections.Generic;
using System.Linq;
using GD.Core.Sim;
using GD.Data;
using GD.Features.Combat.Sim;
using GD.Features.Lairs.Sim;
using GD.Features.Levels.Sim;
using GD.Features.Sol.Sim;
using NUnit.Framework;
using CombatApi = GD.Features.Combat.Sim.Combat;

namespace GD.App.Sim.Tests
{
    /// <summary>The lairs of the Fence in the whole game (docs/design/03-universe-zones.md → Lairs): where they lie, who sees, hunts and gives up, the mines, the storm, the death and its pay.</summary>
    public class LairsTests
    {
        static readonly DataSet Data = AppSimTests.RepoData();
        static readonly LairPlan Oru = Plan("oru"), Quiet = Plan("quiet");

        static LairPlan Plan(string id) => Data.Get(LairPlan.Topic()).Single(l => l.Id == id);
        static LairKit Mids => LairPilot.Path.Last(p => p.Kit.Ship == "mids").Kit;
        static ref Lair Of(Simulation sim, LairPlan plan) => ref sim.World.Find<Lair>().Get(Enumerable.Range(1, sim.World.NextId - 1).First(id => sim.World.Find<Lair>().Has(id) && sim.World.Find<Lair>().Get(id).Id == plan.Id));
        static ref Fighter F(Simulation sim, int id) => ref sim.World.Find<Fighter>().Get(id);
        static void Put(Simulation sim, int ship, Vec2 at) => sim.World.Bodies.Get(ship) = Body.At(at);
        static Vec2 Pos(Simulation sim, int id) => sim.World.Bodies.Get(id).Pos;
        static IEnumerable<int> Npcs(Simulation sim) => Enumerable.Range(1, sim.World.NextId - 1).Where(sim.World.Npcs.Has);

        [Test]
        public void TheLairsLieClearOfEverythingElseInTheFenceAndTheirFoesAreInTheData()
        {
            var foes = Data.Get(Foe.Topic()).ToDictionary(f => f.Id);
            var combat = CombatTuning.Of(Data);
            float sight = Ships.Cells(combat.SensorRange), forgets = Ships.Cells(combat.EnemyForgets);
            foreach (var l in Data.Get(LairPlan.Topic()))
            {
                var s = StarSystem.Find(Data, l.System);
                Assert.That(s, Is.Not.Null, l.Id);
                foreach (var m in new[] { l.Boss, l.Escort, l.Drones?.Ship }.Where(m => m != null))
                    Assert.That(foes[m.Foe].ClassId, Is.EqualTo(m.Class), $"{l.Id}: {m.Foe}");
                Assert.That(foes[l.Boss.Foe].Boss, Is.EqualTo(l.Poster == null), "a lair's boss pays as a boss, a named bounty is none");
                var ring = 0.8f * Chart.Radius(Data, s);
                Assert.That((l.At - s.Middle).Length + l.Reach + sight, Is.LessThan(ring), $"{l.Id}: inside the jump ring");
                void Clear(string what, Vec2 at, float radius) => Assert.That((l.At - at).Length - radius - l.Reach, Is.GreaterThan(sight), $"{l.Id} and {what}");
                Clear("the start", s.Start, 100f);
                Clear("the star", s.Middle, 70f);
                foreach (var t in s.Stations) Clear(t.Name, t.At, t.Cells);
                foreach (var m in s.Landmarks) Clear(m.Id, m.At, m.Cells);
                foreach (var h in s.Homes) Clear(h.Id, h.At, h.Radius);
                foreach (var o in Data.Get(LairPlan.Topic()).Where(o => o != l && o.System == l.System))
                    Assert.That((o.At - l.At).Length - o.Reach - l.Reach, Is.GreaterThan(2f * forgets), "a chase from one never reaches the other");
            }
        }

        [Test]
        public void SeeingOneOfOrusAlarmsAllOfThemAndNobodyElseAndTheyGiveUpAndGoHome()
        {
            var sim = Mids.Game(Data, 1, Oru.At + new Vec2(0f, 200f), out var player);
            sim.Step(60);
            var stranger = sim.World.Create();   // a Wakeful of nobody's lair, right beside them
            sim.World.Npcs.Set(stranger, new Npc { Class = "mili" });
            sim.World.Bodies.Set(stranger, Body.At(Oru.At + new Vec2(20f, 20f)));
            Assert.That(Of(sim, Oru).Alarmed, Is.False);
            var raider = Of(sim, Oru).Escort[0];
            Put(sim, player, Pos(sim, raider) + new Vec2(0f, 28f));
            sim.Step(20);
            Assert.That((F(sim, raider).Alert > 0, F(sim, raider).Angry), Is.EqualTo((true, false)), "it has seen the ship, in a neutral zone");
            var all = Of(sim, Oru).Escort.Append(Of(sim, Oru).Boss).ToArray();
            for (int i = 0; i < 90 && !all.Any(id => F(sim, id).Angry); i++) { Put(sim, player, Pos(sim, raider) + new Vec2(0f, 28f)); sim.Step(); }
            sim.Step(1);
            Assert.That(all.Select(id => (F(sim, id).Angry, sim.World.Npcs.Get(id).Follow)), Is.All.EqualTo((true, player)), "one hunts: all hunt");
            Assert.That(Of(sim, Oru).Alarmed, Is.True);
            foreach (var id in Npcs(sim).Except(all)) Assert.That(sim.World.Npcs.Get(id).Follow, Is.EqualTo(0), $"{sim.World.Npcs.Get(id).FoeId} {id} has nothing to do with it");

            var far = Oru.At + new Vec2(-60f, 330f);
            for (int i = 0; i < 12 * 30; i++) { Put(sim, player, far); sim.Step(); }
            Assert.That(all.Any(id => F(sim, id).Angry), Is.False, "they gave up");
            Assert.That(Of(sim, Oru).Alarmed, Is.False);
            sim.Step(60 * 30);
            foreach (var id in all) Assert.That((Pos(sim, id) - Oru.At).Length, Is.LessThan(Oru.Radius + 25f), "home again");
        }

        [Test]
        public void HittingARaiderAlarmsOruToo()
        {
            var sim = Mids.Game(Data, 1, Oru.At + new Vec2(0f, 200f), out var player);
            sim.Step(60);
            var raider = Of(sim, Oru).Escort[0];
            Put(sim, player, Pos(sim, raider) + new Vec2(0f, 20f));
            sim.Send(new Command(CombatApi.Fire, raider));
            sim.Step(4);
            Assert.That(F(sim, Of(sim, Oru).Boss).Angry, Is.True);
        }

        [Test]
        public void TheQuietOneDoesNothingUntilSheIsHitThenSendsDronesAndIsSilentAgainAtHome()
        {
            var sim = Mids.Game(Data, 1, Quiet.At + new Vec2(0f, 14f), out var player);   // so near at the load: she is there as she was
            sim.Step(4);
            var boss = Of(sim, Quiet).Boss;
            Put(sim, player, Quiet.At + new Vec2(0f, 14f));
            var points = F(sim, player).Hp + F(sim, player).Shield;
            for (int i = 0; i < 900; i++)
            {
                sim.Step();
                Assert.That((sim.World.Npcs.Get(boss).Silent, F(sim, boss).Alert, F(sim, boss).Angry, Of(sim, Quiet).DronesOut), Is.EqualTo((true, 0, false, 0)));
            }
            Assert.That(Pos(sim, boss), Is.EqualTo(Quiet.At), "she does not move");
            Assert.That(F(sim, player).Hp + F(sim, player).Shield, Is.EqualTo(points));

            sim.Send(new Command(CombatApi.Fire, boss));
            sim.Step(10);
            Assert.That((sim.World.Npcs.Get(boss).Silent, F(sim, boss).Angry), Is.EqualTo((false, true)));
            sim.Send(new Command(CombatApi.Fire, boss));   // stop: this is about the drones
            int most = 0;
            for (int i = 0; i < 30 * 30; i++)
            {
                if (i % 30 == 0) sim.Send(new Command(CombatApi.Heal, player));
                sim.Step();
                most = Math.Max(most, Of(sim, Quiet).DronesOut);
            }
            Assert.That((most, Of(sim, Quiet).Stock), Is.EqualTo((Quiet.Drones.Alive, Quiet.Drones.Stock - Quiet.Drones.Alive)), "up to the limit and no more");
            foreach (var d in Of(sim, Quiet).Drones) Assert.That(F(sim, d).Angry, Is.True);

            for (int i = 0; i < 60 * 30; i++) { Put(sim, player, new Vec2(0f, -300f)); sim.Step(); }
            Assert.That((sim.World.Npcs.Get(boss).Silent, Of(sim, Quiet).DronesOut, Of(sim, Quiet).Stock), Is.EqualTo((true, 0, Quiet.Drones.Stock)), "the drones are aboard, she is silent again");
        }

        [Test]
        public void ADroneBayIsNoEndlessSourceOfKills()
        {
            var sim = Mids.Game(Data, 1, Vec2.Zero, out var player);
            sim.Step(4);
            var boss = Of(sim, Quiet).Boss;
            Put(sim, player, Quiet.At + new Vec2(0f, 14f));
            sim.Send(new Command(CombatApi.Fire, boss));
            var killed = 0;
            for (int i = 0; i < 120 * 30; i++)
            {
                if (i % 30 == 0) sim.Send(new Command(CombatApi.Heal, player));
                if (i == 5) sim.Send(new Command(CombatApi.Fire, boss));
                sim.Step();
                foreach (var d in Of(sim, Quiet).Drones) if (d != 0 && sim.World.Alive(d) && sim.World.Find<Fighter>().Has(d)) { sim.World.Destroy(d); killed++; }
            }
            Assert.That(killed, Is.EqualTo(Quiet.Drones.Stock));
            Assert.That((Of(sim, Quiet).DronesOut, Of(sim, Quiet).Stock), Is.EqualTo((0, 0)));
        }

        /// <summary>A lair with nobody but its field: the ship flies at the mine nearest to the lane's far side from outside; returns the damage it took. <paramref name="turn"/>: it turns round when the mine blinks.</summary>
        static float FlyAtAMine(LairKit kit, bool turn, out bool blown)
        {
            var sim = kit.Game(Data, 1, Vec2.Zero, out var player);
            sim.Step(4);
            ref var l = ref Of(sim, Oru);
            var at = 0;
            for (int m = 1; m < l.Mines.Length; m++) if ((l.Mines[m] - Oru.At).Length > (l.Mines[at] - Oru.At).Length) at = m;
            for (int m = 0; m < l.Fuse.Length; m++) if (m != at) l.Fuse[m] = Lair.Gone;
            var mine = l.Mines[at];
            var outward = (mine - Oru.At) * (1f / (mine - Oru.At).Length);
            var from = mine + outward * 60f;
            Put(sim, player, from);
            sim.Send(new Command(Commands.MoveTo, player, mine - outward * 15f));
            var points = F(sim, player).Hp + F(sim, player).Shield;
            var turned = false;
            for (int i = 0; i < 20 * 30 && Of(sim, Oru).Blown == 0; i++)
            {
                sim.Step();
                if (turn && !turned && Of(sim, Oru).Fuse[at] > 0 && Of(sim, Oru).Fuse[at] <= Oru.Mines.ArmTicks - 9) { sim.Send(new Command(Commands.MoveTo, player, from)); turned = true; }   // 0.3 s to see it
            }
            blown = Of(sim, Oru).Blown == 1;
            sim.Step();
            return points - F(sim, player).Hp - F(sim, player).Shield;
        }

        [Test]
        public void AMineBlinksAndGoesOffAndAnAlertPilotTurnsAwayInTime()
        {
            foreach (var kit in new[] { LairPilot.Path[0].Kit, Mids })
            {
                var hit = FlyAtAMine(kit, false, out var blown);
                Assert.That((blown, hit), Is.EqualTo((true, Oru.Mines.Damage)).Within(3f), $"{kit}: straight at it (less a tick of recharge)");
                var dodged = FlyAtAMine(kit, true, out blown);
                Assert.That((blown, dodged), Is.EqualTo((true, 0f)), $"{kit}: turned away when it blinked");
            }
        }

        [Test]
        public void TheLaneIsSafeAndOnlyThePlayersShipSetsAMineOff()
        {
            var sim = Mids.Game(Data, 1, Vec2.Zero, out var player);
            sim.Step(4);
            foreach (var m in Of(sim, Oru).Mines)
            {
                var pilot = sim.World.Create();
                sim.World.Npcs.Set(pilot, new Npc { Class = "micro", Friendly = true });
                sim.World.Bodies.Set(pilot, Body.At(m));
            }
            sim.Step(120);
            Assert.That((Of(sim, Oru).Blown, Of(sim, Oru).Blinking), Is.EqualTo((0, 0)));
            var a = Oru.Mines.GapDegrees * MathF.PI / 180f;
            for (float d = 100f; d > 0f; d -= 0.5f)
                foreach (var side in new[] { -1f, 0f, 1f })
                {
                    var dir = new Vec2(MathF.Cos(a), MathF.Sin(a));
                    Put(sim, player, Oru.At + dir * d + new Vec2(-dir.Y, dir.X) * (side * (Oru.Mines.GapWidth / 2f - 0.1f)));
                    sim.Step();
                    Assert.That(Of(sim, Oru).Blinking, Is.EqualTo(0), $"{d} cells out");
                }
        }

        [Test]
        public void InTheStormTheShieldDoesNotRechargeOutsideItDoesAtOnceAndItEndsWithHer()
        {
            var sim = Mids.Game(Data, 1, Vec2.Zero, out var player);
            sim.Step(4);
            float Gain(Vec2 at) { Put(sim, player, at); F(sim, player).Shield = 100f; F(sim, player).ShieldDown = 0; sim.Step(1); return F(sim, player).Shield - 100f; }
            var regen = Gain(Vec2.Zero);
            Assert.That(regen, Is.GreaterThan(0f));
            Assert.That(Gain(Quiet.At + new Vec2(Quiet.Storm - 1f, 0f)), Is.EqualTo(0f));
            Assert.That(Gain(Quiet.At + new Vec2(Quiet.Storm + 1f, 0f)), Is.EqualTo(regen));
            Assert.That(Gain(Oru.At + new Vec2(0f, 150f)), Is.EqualTo(regen));
            Kill(sim, player, Quiet);
            sim.Step(1);
            Assert.That(Gain(Quiet.At + new Vec2(30f, 0f)), Is.EqualTo(regen), "it ended with her");
        }

        /// <summary>Destroys the boss with the player's guns.</summary>
        static int Kill(Simulation sim, int player, LairPlan plan)
        {
            var boss = Of(sim, plan).Boss;
            Put(sim, player, Pos(sim, boss) + new Vec2(0f, 14f));
            F(sim, boss).Shield = 0f; F(sim, boss).Hp = 1f;
            sim.Send(new Command(CombatApi.Fire, boss));
            for (int i = 0; i < 60 && sim.World.Alive(boss); i++) sim.Step();
            Assert.That(sim.World.Alive(boss), Is.False);
            return boss;
        }

        [TestCase("oru")]
        [TestCase("quiet")]
        public void TheKillPaysOnceAndTheWreckHoldsTheSameLootEveryTime(string id)
        {
            var plan = Plan(id);
            var table = Data.Get(LootTable.Topic()).Single(l => l.Id == plan.Boss.Foe);
            Assert.That(table.Drops.All(d => d.Min == d.Max), Is.True, "the same loot every time");
            Assert.That(table.Drops.Any(d => Data.Get(Resource.Topic()).Single(r => r.Id == d.Resource).Tier == 5), Is.True);
            var sim = Mids.Game(Data, 3, Vec2.Zero, out var player);
            sim.Step(4);
            int Lode() => sim.World.Find<Wallet>().Get(player).Lode;
            int Xp() => sim.World.Find<Experience>().Get(player).Xp;
            int Am() => sim.World.Find<Antimatter>() is { } a && a.Has(player) ? a.Get(player).Amount : 0;
            int lode = Lode(), xp = Xp(), am = Am();
            var boss = Kill(sim, player, plan);
            var fell = sim.Events.Items.ToArray().Single(e => e.Type == LairsFeature.Fell);
            Assert.That((fell.Entity, fell.Other, fell.Value), Is.EqualTo((player, boss, (float)plan.Lode)));
            Assert.That((Of(sim, plan).Boss, Of(sim, plan).Lying, Of(sim, plan).DronesOut, Of(sim, plan).Storm), Is.EqualTo((0, 0, 0, 0f)));
            var wrecks = sim.World.Find<Wreck>();
            var wreck = wrecks.Get(Enumerable.Range(1, sim.World.NextId - 1).Single(wrecks.Has));
            Assert.That(wreck.Loot.Zip(wreck.Pieces, (l, n) => (l, n)), Is.EqualTo(table.Drops.Select(d => (d.Resource, d.Min))));
            var killed = sim.Events.Items.ToArray().Single(e => e.Type == CombatApi.BossKilled);
            var pays = Data.Get(XpGain.Topic()).Single(g => g.Id == "boss").Of(killed);
            Assert.That(pays, Is.GreaterThanOrEqualTo(50 + (int)(0.04f * Data.Get(Foe.Topic()).Single(f => f.Id == plan.Boss.Foe).Hull)), "a boss pays by what it can take");
            sim.Step(120);
            Assert.That((Lode() - lode, Xp() - xp, Am() - am), Is.EqualTo((plan.Lode, pays, plan.Antimatter)), "paid once");
        }

        [NonParallelizable] [Test]
        public void ATickOfAFightAllocatesNothing()
        {
            var sim = Mids.Game(Data, 1, Vec2.Zero, out var player);
            sim.Step(4);
            var boss = Of(sim, Quiet).Boss;
            Put(sim, player, Quiet.At + new Vec2(0f, 14f));
            sim.Send(new Command(CombatApi.Fire, boss));
            sim.Step(40);
            F(sim, player).HpMax = F(sim, player).Hp = 1e9f;   // Hp stays (the class does not change)
            for (int i = 0; i < 30 * 20; i++) sim.Step();
            var before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 300; i++) sim.Step();
            Assert.That(GC.GetAllocatedBytesForCurrentThread() - before, Is.EqualTo(0));
        }
    }
}
