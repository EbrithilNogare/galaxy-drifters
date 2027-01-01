using System.Linq;
using GD.Core.Sim;
using GD.Data;
using GD.Features.Combat.Sim;
using GD.Features.Hush.Sim;
using GD.Features.Lairs.Sim;
using GD.Features.Skills.Sim;
using NUnit.Framework;

namespace GD.App.Sim.Tests
{
    /// <summary>The Hive, the boss of the Hush in the Hollow (docs/design/04-combat-death.md → Species bosses): shut, nothing hurts it; open, it can be hurt, draws every ship near it in and bites who is too close. Its small ones cannot be killed, it can.
    /// And its strength against the ships of its hour (h240, level 3 modules), flown by <see cref="LairPilot"/>: the table is in the test output (HIV lines).</summary>
    public class HiveTests
    {
        const int Seeds = 5;
        static readonly DataSet Data = AppSimTests.RepoData();
        static readonly LairPlan Plan = Data.Get(LairPlan.Topic()).Single(p => p.Id == "hive");
        static LairKit Kit(string ship, int generators, int shields) => new LairKit { Ship = ship, Mark = 3, Inner = new[] { ("generator", generators), ("shield", shields) } };
        static readonly LairKit Fighter3 = Kit("maxf", 3, 6);
        Simulation sim;
        int player;

        void Game(float away = 24f, LairKit kit = null)
        {
            sim = (kit ?? Fighter3).Game(Data, 1, Plan.At + new Vec2(-away, 0f), out player, "hollow");
            sim.Step(5);
        }

        ref Lair Nest()
        {
            var lairs = sim.World.Find<Lair>();
            for (int id = 1; id < sim.World.NextId; id++) if (lairs.Has(id) && lairs.Get(id).Id == "hive") return ref lairs.Get(id);
            throw new System.Exception("no lair");
        }

        ref Fighter Of(int id) => ref sim.World.Find<Fighter>().Get(id);
        Vec2 At(int id) => sim.World.Bodies.Get(id).Pos;
        float Points() => Of(player).Hp + Of(player).Shield;
        void Whole() { ref var f = ref Of(player); f.Hp = f.HpMax; f.Shield = f.ShieldMax; }

        /// <summary>Holds the ship that far from the Hive, whole, until its mouth does that.</summary>
        void Until(MawPhase phase, float away)
        {
            for (int i = 0; i < 60 * Simulation.TickRate; i++)
            {
                if (Nest().Mouth == phase) return;
                sim.World.Bodies.Get(player) = Body.At(At(Nest().Boss) + new Vec2(-away, 0f));
                Whole();
                sim.Step();
            }
            throw new AssertionException($"its mouth never came to {phase}");
        }

        void Shoot(int target, float seconds)
        {
            for (int i = 0; i < seconds * Simulation.TickRate; i++) { ref var f = ref Of(player); f.Target = target; f.Firing = true; sim.Step(); }
        }

        [Test]
        public void ItLiesFarFromEveryStarAndFromTheArrival()
        {
            var hush = HushFeature.Of(Data, "hollow");
            Assert.That(hush.Stars.Min(s => (s.At - Plan.At).Length), Is.GreaterThan(hush.Reach + Plan.Maw.Reach + 60f), "no swarm meets this fight by the way");
            Assert.That(Plan.At.Length, Is.GreaterThan(250f));
        }

        [Test]
        public void ShutNothingHurtsItAndOpenEverythingDoes()
        {
            Game();
            var boss = Nest().Boss;
            Until(MawPhase.Shut, 24f);
            Shoot(boss, 3f);
            Assert.That((Of(boss).Hp, Of(boss).Hits > 0, Nest().Mouth), Is.EqualTo((Of(boss).HpMax, true, MawPhase.Shut)));
            Until(MawPhase.Opens, 24f);
            Shoot(boss, 2f);
            Assert.That(Of(boss).Hp, Is.LessThan(Of(boss).HpMax - 500f));
        }

        [Test]
        public void OpenItHoldsItsFireAndStaysWhereItIs()
        {
            Game();
            Until(MawPhase.Opens, 24f);
            sim.Step(Simulation.TickRate);
            var at = At(Nest().Boss);
            while (Nest().Mouth != MawPhase.Shut) { Assert.That(Of(Nest().Boss).Beaming, Is.False); sim.Step(); }
            Assert.That((At(Nest().Boss) - at).Length, Is.LessThan(1.5f), "and nothing throws it aside when it shuts");
            Assert.That((At(player) - At(Nest().Boss)).Length, Is.GreaterThan(Plan.Maw.Lips - 1f), "the ship hangs before the mouth, not in it");
        }

        [Test]
        public void ItsBreathDrawsAStillShipInAndTheBiteHurtsOnlyWhoIsNear()
        {
            Assert.That((Plan.Maw.PullAt(Plan.Maw.Reach), Plan.Maw.PullAt(0f)), Is.EqualTo((0f, Plan.Maw.Pull)));
            foreach (var (away, bitten) in new[] { (30f, true), (57f, false) })
            {
                Game();
                Until(MawPhase.Breathes, 24f);
                sim.World.Bodies.Get(player) = Body.At(At(Nest().Boss) + new Vec2(-away, 0f));
                var start = (At(player) - At(Nest().Boss)).Length;
                float near = start, before = 0f;
                Event bite = default;
                while (bite.Type == null)
                {
                    Whole(); before = Points();
                    near = (At(player) - At(Nest().Boss)).Length;
                    sim.Step();
                    foreach (var e in sim.Events.Items) if (e.Type == LairsFeature.Bit) bite = e;
                }
                sim.Step();
                Assert.That(near, Is.LessThan(start - 1f), "drawn in");
                Assert.That((bite.Value > 0f, bite.Other == player), Is.EqualTo((bitten, bitten)), $"from {away}: {near:0.0} cells at the bite");
                if (bitten) Assert.That(before - Points(), Is.GreaterThan(Plan.Maw.Damage * .9f));
                else Assert.That(before - Points(), Is.LessThan(300f));
            }
        }

        [Test]
        public void ItsSmallOnesKnitTogetherAgainAndDieOnlyWithIt()
        {
            Game();
            for (int i = 0; i < 20 * Simulation.TickRate && Nest().DronesOut < 3; i++) { sim.World.Bodies.Get(player) = Body.At(At(Nest().Boss) + new Vec2(-24f, 0f)); Whole(); sim.Step(); }
            Assert.That(Nest().DronesOut, Is.EqualTo(3));
            var one = Nest().Drones[0];
            sim.Step(2);
            Of(one).Hp = 1f;
            for (int i = 0; i < 20 * Simulation.TickRate && sim.World.Npcs.Get(one).Apart == 0; i++) { sim.World.Bodies.Get(player) = Body.At(At(one) + new Vec2(12f, 0f)); Whole(); Shoot(one, 1f / Simulation.TickRate); }
            Assert.That(sim.World.Npcs.Get(one).Apart, Is.GreaterThan(30 * Simulation.TickRate));
            for (int i = 0; i < 45 * Simulation.TickRate && sim.World.Npcs.Get(one).Apart > 0; i++) { sim.World.Bodies.Get(player) = Body.At(At(Nest().Boss) + new Vec2(-30f, 0f)); Whole(); sim.Step(); }
            Assert.That((sim.World.Alive(one), Nest().Drones[0], Nest().Stock), Is.EqualTo((true, one, 0)), "the same one, not a new one");
            for (int i = 0; i < 5 * Simulation.TickRate && sim.World.Npcs.Get(one).Follow == 0; i++) { Whole(); sim.Step(); }
            Assert.That(sim.World.Npcs.Get(one).Follow, Is.EqualTo(player), "whole again it hunts on");
        }

        [Test]
        public void ItsDeathPaysGivesAPointAndEndsItsSmallOnes()
        {
            Game();
            for (int i = 0; i < 20 * Simulation.TickRate && Nest().DronesOut < 3; i++) { sim.World.Bodies.Get(player) = Body.At(At(Nest().Boss) + new Vec2(-24f, 0f)); Whole(); sim.Step(); }
            var small = Nest().Drones.ToArray();
            var boss = Nest().Boss;
            var lode = sim.World.Find<Wallet>().Get(player).Lode;
            Until(MawPhase.Opens, 24f);
            Of(boss).Hp = 1f;
            Shoot(boss, 2f);
            Assert.That(sim.World.Alive(boss), Is.False);
            Assert.That(small.Any(sim.World.Alive), Is.False);
            Assert.That(sim.World.Find<Wallet>().Get(player).Lode - lode, Is.GreaterThanOrEqualTo(Plan.Lode));
            Assert.That(sim.World.Find<SkillTree>().Get(player).Givers, Does.Contain("hive"));
            Assert.That(Nest().Back, Is.GreaterThan(59 * 60 * Simulation.TickRate));
        }

        /// <summary>Out of the breath the hunt can end in three ways; each leaves it shut and quiet, ready for the next ship.</summary>
        [TestCase("lost")]
        [TestCase("hidden")]
        [TestCase("dead")]
        public void AFightThatEndsInTheMiddleOfABreathLeavesNothingOpen(string how)
        {
            Game();
            Until(MawPhase.Breathes, 24f);
            var boss = Nest().Boss;
            if (how == "lost") { ref var f = ref Of(player); f.Shield = 0f; f.Hp = 0.01f; sim.Emit(new Event(ShipEvents.Struck, player, 0, new Vec2(0f, 1f), 1000f)); }
            else if (how == "hidden") { sim.World.Cloaks.Set(player, new Cloaked { Left = 100000 }); sim.World.Bodies.Get(player) = Body.At(Plan.At + new Vec2(-200f, 0f)); }
            else sim.World.Destroy(boss);
            var shut = 0;
            for (int i = 0; i < 40 * Simulation.TickRate && shut < 2 * Simulation.TickRate; i++)
            {
                if (how == "lost" && i < 3 && Of(player).Hp > 0f && (At(player) - Plan.At).Length < 100f) Of(player).Hp = 0.01f;
                sim.Step();
                var calm = Nest().Boss == 0 || sim.World.Npcs.Get(Nest().Boss).Follow == 0;
                shut = calm && Nest().Mouth == MawPhase.Shut ? shut + 1 : 0;
            }
            Assert.That(shut, Is.GreaterThan(Simulation.TickRate), "shut, and nobody is hunted");
            Assert.That(Nest().Boss == 0, Is.EqualTo(how == "dead"));
            if (Nest().Boss == 0) return;
            var n = sim.World.Npcs.Get(Nest().Boss);
            Assert.That((n.Shut, n.Holds), Is.EqualTo((true, false)));
        }

        [Test]
        public void WhoKeepsAwayWhileItIsShutDoesNotGiveItTimeToMend()
        {
            Game();
            var boss = Nest().Boss;
            Until(MawPhase.Opens, 24f);
            Shoot(boss, 2f);
            Of(player).Firing = false;
            Until(MawPhase.Breathes, 24f);
            Until(MawPhase.Shut, 30f);
            var hull = Of(boss).Hp;
            Until(MawPhase.Opens, 30f);
            Assert.That(Of(boss).Hp, Is.EqualTo(hull).Within(1f));
        }

        static LairPilot.Result[] Play(LairKit kit, bool backs, bool rest = true)
        {
            var all = Enumerable.Range(1, Seeds).AsParallel().AsOrdered().Select(s => new LairPilot { Rest = rest, BacksOff = backs, Clear = 64f, From = 225f }.Fight(Data, kit, "hive", (ulong)s, 900f)).ToArray();
            TestContext.Out.WriteLine($"HIV {kit} backs={backs} rest={rest}: {all.Count(a => a.Won)}/{Seeds}, " + string.Join(" | ", all.Select(a => $"{(a.Won ? "won" : "lost")} {a.Seconds:0}s shooting {a.Shooting:0} left {a.Left:0.00} passes {a.Passes}")));
            return all;
        }

        [Test]
        public void WhoBacksOffInTimeBeatsItAndWhoStaysDoesNot()
        {
            var good = Play(Fighter3, true);
            Assert.That((good.Count(r => r.Won), good.Average(r => r.Seconds)), Is.EqualTo((Seeds, 80f)).Using<(int, float)>((a, b) => a.Item1 == b.Item1 && System.Math.Abs(a.Item2 - b.Item2) < 20f));
            Assert.That(Play(Fighter3, false).Count(r => r.Won), Is.Zero, "who lets itself be drawn in");
            Assert.That(Play(Fighter3, true, rest: false).Count(r => r.Won), Is.Zero, "who escapes the bite but stays in its guns while it is shut");
        }

        [Test]
        public void TheOtherShipsOfItsHour()
        {
            Assert.That(Play(Kit("max", 3, 9), true).Count(r => r.Won), Is.EqualTo(Seeds), "slow, but it starts in time");
            Play(Kit("maxs", 2, 5), true);
            Assert.That(Play(Kit("bigs", 1, 3), true).Count(r => r.Won), Is.Zero);
        }
    }
}
