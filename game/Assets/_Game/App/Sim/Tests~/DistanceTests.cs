using System;
using System.Collections.Generic;
using System.Linq;
using GD.Core.Sim;
using GD.Data;
using GD.Features.Combat.Sim;
using GD.Features.Lairs.Sim;
using NUnit.Framework;
using CombatApi = GD.Features.Combat.Sim.Combat;

namespace GD.App.Sim.Tests
{
    /// <summary>A pilot that only ever shoots from just outside its enemy's reach and backs away when it comes (docs/design/04-combat-death.md → The charge): keeping distance is a skill and pays, but it does not win untouched.</summary>
    public class DistanceTests
    {
        static readonly DataSet Data = AppSimTests.RepoData();

        /// <summary>How a fight ended: won, in what time, and the least share of hull and shield that was left.</summary>
        internal static (bool won, float seconds, float low) Keep(LairKit kit, string system, Vec2 from, Func<Simulation, int> enemy, ulong seed, float most = 240f, Action<SaveData> also = null)
        {
            var sim = kit.Game(Data, seed, from, out var player, system, also);
            sim.Step(4);
            var world = sim.World;
            var fighters = world.Find<Fighter>();
            var foe = enemy(sim);
            var reach = CombatTuning.Of(Data).Reach(kit.Mark, 4) / Ships.PixelsPerCell;
            var low = 1f;
            for (int tick = 0; tick < most * Simulation.TickRate; tick++)
            {
                if (!world.Alive(foe)) return (true, tick / (float)Simulation.TickRate, low);
                if (world.Ships.Get(player).Class != kit.Ship) return (false, tick / (float)Simulation.TickRate, 0f);
                var f = fighters.Get(player);
                low = Math.Min(low, (f.Hp + f.Shield) / (f.HpMax + f.ShieldMax));
                var me = world.Bodies.Get(player).Pos;
                var it = world.Bodies.Get(foe);
                var to = it.Pos - me;
                var d = Math.Max(to.Length, 0.1f);
                if (tick % 3 == 0)   // always at the edge of its own guns, away from where the enemy is heading
                {
                    var wish = it.Pos + it.Vel * 0.6f - to * ((reach - 1f) / d);
                    sim.Send(new Command(Commands.MoveTo, player, d < reach - 3f ? me - to * (20f / d) : wish));
                }
                if (d < reach + 4f && !(f.Target == foe && f.Firing)) sim.Send(new Command(CombatApi.Fire, foe));
                sim.Step();
            }
            return (false, most, low);
        }

        static int BossOf(Simulation sim, string lair) { var lairs = sim.World.Find<Lair>(); return lairs.Get(Enumerable.Range(1, sim.World.NextId - 1).First(id => lairs.Has(id) && lairs.Get(id).Id == lair)).Boss; }

        [TestCase("oru", "fence"), TestCase("quiet", "fence"), TestCase("ullo", "lohun")]
        public void WhoOnlyShootsABossFromTooFarWinsButNotUntouched(string lair, string kitOf)
        {
            var plan = Data.Get(LairPlan.Topic()).Single(l => l.Id == lair);
            var r = Keep(HuntPilot.Path.Single(p => p.System == kitOf).Kit, plan.System, plan.At + new Vec2(0f, plan.Reach + 90f), sim => BossOf(sim, lair), 1);
            Assert.That(r.won, "distance is a skill");
            Assert.That(r.low, Is.InRange(.3f, .75f), lair);
        }

        /// <summary>A hunter shot from that far: the ticks at which it flared up, and its fastest flight after the first one.</summary>
        static (List<int> surges, float fastest) Shot(string foe, float from, float seconds)
        {
            var kit = new LairKit { Ship = "max", Laser = "laser", Mark = 3, Inner = new[] { ("generator", 5), ("shield", 5) } };
            var sim = kit.Game(Data, 1, new Vec2(250f, 250f), out var player, "breakers");
            sim.Step(4);
            var f = Data.Get(Foe.Topic()).Single(x => x.Id == foe);
            var id = sim.World.Create();
            sim.World.Bodies.Set(id, Body.At(new Vec2(250f + from, 250f)));
            sim.World.Npcs.Set(id, new Npc { Class = f.ClassId, Foe = foe == f.ClassId ? null : foe });
            sim.Step(2);
            var surges = new List<int>();
            var fastest = 0f;
            for (int i = 0; i < seconds * Simulation.TickRate; i++)
            {
                var fighters = sim.World.Find<Fighter>();
                fighters.Get(id).Hp = fighters.Get(id).HpMax;
                sim.World.Bodies.Get(id) = Body.At(new Vec2(250f + from, 250f));   // held there: only what it wants to do is measured
                sim.Send(new Command(CombatApi.Heal, player));
                if (!(fighters.Get(player).Target == id && fighters.Get(player).Firing)) sim.Send(new Command(CombatApi.Fire, id));
                sim.Step();
                foreach (var e in sim.Events.Items) if (e.Type == CombatApi.Surges) surges.Add(i);
                if (surges.Count > 0) fastest = Math.Max(fastest, sim.World.Npcs.Get(id).Course.Length);
            }
            return (surges, fastest);
        }

        [Test]
        public void AnEnemyShotFromTooFarFlaresUpDashesAndThenRests()
        {
            var t = CombatTuning.Of(Data);
            var far = Shot("umbra_warship", 36f, 20f);
            Assert.That(far.surges, Is.Not.Empty);
            Assert.That(far.surges[0], Is.GreaterThanOrEqualTo(Simulation.Ticks(t.SurgeAfter)), "not at once");
            Assert.That(far.fastest, Is.EqualTo(t.SurgeSpeed).Within(.1f));
            if (far.surges.Count > 1) Assert.That(far.surges[1] - far.surges[0], Is.GreaterThan(Simulation.Ticks(t.SurgeFlare + t.SurgeDash + t.SurgeRest)), "it rests first");
            Assert.That(Shot("umbra_warship", 25f, 10f).surges, Is.Empty, "in its reach it has its guns");
            Assert.That(Shot("oolm_carrier", 36f, 10f).surges, Is.Empty, "one that stays behind the others stays there");
        }

        static IEnumerable<TestCaseData> Bosses() => Data.Get(LairPlan.Topic()).Select(l => new TestCaseData(l.Id));

        static readonly Dictionary<string, string> Hunts = new Dictionary<string, string> { ["fence"] = "fence", ["trikk"] = "burn", ["wehla"] = "wehla", ["burn"] = "burn", ["senn"] = "senn", ["lohun"] = "lohun", ["uloh"] = "uloh", ["setik"] = "setik", ["tessar"] = "tessar", ["hollow"] = "setik" };

        [TestCaseSource(nameof(Bosses)), Explicit("measures")]
        public void MeasureDistanceToABoss(string lair)
        {
            var plan = Data.Get(LairPlan.Topic()).Single(l => l.Id == lair);
            var kit = HuntPilot.Path.Single(p => p.System == Hunts[plan.System]).Kit;
            for (ulong seed = 1; seed <= 2; seed++)
            {
                var r = Keep(kit, plan.System, plan.At + new Vec2(0f, plan.Reach + 90f), sim => BossOf(sim, lair), seed,
                    also: plan.Poster == null ? null : (Action<SaveData>)(d => d.Bounties.Taken.Add(lair)));
                TestContext.Out.WriteLine($"FAR {lair,-12} {kit.Ship,-5} {(r.won ? "won " : "lost")} in {r.seconds,4:0} s, low {r.low * 100,4:0} %");
            }
        }

        [TestCase("bigs"), TestCase("krett_warship"), TestCase("krett_scout"), TestCase("wenna_warship"), TestCase("oolm_warship"), TestCase("umbra_warship"), TestCase("tesk_warship"), TestCase("tesk_scout"), Explicit("measures")]
        public void MeasureDistanceToAnEnemy(string foe)
        {
            var f = Data.Get(Foe.Topic()).Single(x => x.Id == foe);
            var where = f.Pack == "krett" ? "burn" : f.Pack == "wenna" ? "wehla" : f.Pack != null ? "tessar" : "breakers";
            var kit = HuntPilot.Path.Single(p => p.System == where).Kit;
            var r = Keep(kit, where, new Vec2(200f, 200f), sim => { var id = sim.World.Create(); sim.World.Bodies.Set(id, Body.At(new Vec2(200f, 160f))); sim.World.Npcs.Set(id, new Npc { Class = f.ClassId, Foe = foe }); sim.Step(2); return id; }, 1);
            TestContext.Out.WriteLine($"FAR {foe,-14} {kit.Ship,-5} {(r.won ? "won " : "lost")} in {r.seconds,4:0} s, low {r.low * 100,4:0} %");
        }
    }
}
