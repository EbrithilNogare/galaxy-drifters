using System;
using System.Collections.Generic;
using System.Linq;
using GD.Core.Sim;
using GD.Data;
using GD.Features.Achievements.Sim;
using GD.Features.Combat.Sim;
using GD.Features.Hush.Sim;
using GD.Features.Jump.Sim;
using GD.Features.Mining.Sim;
using GD.Features.Missions.Sim;
using GD.Features.Sol.Sim;
using NUnit.Framework;

namespace GD.App.Sim.Tests
{
    /// <summary>The Hollow (docs/design/03-universe-zones.md → The Hollow) and the Hush (04-combat-death.md → The Hush): stars that wake after a warning, a swarm that finds who flies and passes who lies still, and ships that fall apart and knit themselves together, which is no kill.</summary>
    public partial class HollowTests
    {
        const string Id = "hollow";
        static readonly DataSet Data = AppSimTests.RepoData();
        static StarSystem Hollow => StarSystem.Find(Data, Id);
        static HushPlan Plan => HushFeature.Of(Data, Id);
        static Foe Kind(string id) => Data.Get(Foe.Topic()).Single(f => f.Id == id);
        static readonly LairKit Max = new LairKit { Ship = "max", Mark = 3, Inner = new[] { ("generator", 3), ("shield", 9), ("cargo", 1) } };
        Simulation sim;
        int player;

        void Game(Vec2 at, ulong seed = 1, LairKit kit = null)
        {
            sim = (kit ?? Max).Game(Data, seed, at, out player, Id);
            sim.Step(3);
        }

        ref HushSwarm Swarm { get { var all = sim.World.Find<HushSwarm>(); for (int id = 1; ; id++) if (all.Has(id)) return ref all.Get(id); } }
        int[] Out => Swarm.Members.Where(m => m != 0 && sim.World.Find<Fighter>().Has(m)).ToArray();   // one that came out in this very tick fights from the next
        ref Fighter F(int id) => ref sim.World.Find<Fighter>().Get(id);
        Vec2 Pos(int id) => sim.World.Bodies.Get(id).Pos;
        Npc N(int id) => sim.World.Npcs.Get(id);

        /// <summary>Steps until that phase begins, at most <paramref name="most"/> seconds; true when it did.</summary>
        bool Until(HushPhase phase, float most, Action each = null)
        {
            for (int i = 0; i < most * Simulation.TickRate && Swarm.Phase != phase; i++) { each?.Invoke(); sim.Step(); }
            return Swarm.Phase == phase;
        }

        void Stay(Vec2 at) => sim.World.Bodies.Get(player) = Body.At(at);

        /// <summary>A place beside the first star, where its good ore lies.</summary>
        static Vec2 Beside(int star = 0) => Plan.Stars[star].At + new Vec2(0f, -38f);

        static float Seconds(int ticks) => ticks / (float)Simulation.TickRate;

        // ---- the system

        [Test]
        public void ItIsADarkVoidWithoutASunOrAStationOneArcFromTheLeaving()
        {
            Assert.That(DataSet.Check(AppSimTests.RepoFiles(), FeatureList.Topics()), Is.Empty);
            Assert.That((Hollow.Name, Hollow.Zone, Hollow.Stationless, Travel.Rule(Data, Id), Hollow.Backdrop.Count(b => b.Sun != null)), Is.EqualTo(("The Hollow", "void", true, "dark", 0)));
            Assert.That(Travel.Gates(Data, Id).Select(g => g.Target), Does.Contain("leaving"));
            Assert.That(Travel.Gates(Data, "leaving").Select(g => g.Target), Does.Contain(Id));
            var ores = Data.Get(ContractTuning.Topic()).Single().Ores;
            Assert.That((ores.Single(o => o.System == Id).Relay, ores.Single(o => o.System == Id).Relay > ores.Single(o => o.System == "uloh").Relay, ores.Single(o => o.System == Id).Relay < ores.Single(o => o.System == "tessar").Relay), Is.EqualTo((72000f, true, true)));
        }

        [TestCase("leaving", Id)]
        [TestCase(Id, "leaving")]
        public void APilotWithACellJumpsThereAndBack(string from, string to)
        {
            var here = StarSystem.Find(Data, from);
            var at = here.Middle + JumpFeature.Direction(Travel.Gates(Data, from).Single(g => g.Target == to).Degrees) * (0.9f * Chart.Radius(Data, here));
            sim = NewGame.Create(1, Data, out player, new SaveData { System = from, Home = "narrows", X = at.X, Y = at.Y, Level = 40, Xp = 220000, JumpDrive = true }, 0);
            sim.World.Find<Cells>().Get(player).Count = 1;
            sim.Step(3);
            sim.Send(new Command(JumpFeature.Charge, player));
            SaveData there = null;
            for (var i = 0; i < 400 && there == null; i++)
            {
                sim.Step();
                foreach (var e in sim.Events.Items) if (e.Type == JumpFeature.Done) there = Travel.After(Data, sim, player, null, e, 0);
            }
            Assert.That((there?.System, sim.World.Find<Cells>().Get(player).Count), Is.EqualTo((to, 0)));
        }

        [Test]
        public void TheGoodOreLiesRoundTheStarsAndNoArrivalIsNearOne()
        {
            Game(Hollow.Start);
            var rocks = sim.World.Find<Rock>();
            var all = Enumerable.Range(1, sim.World.NextId - 1).Where(id => rocks.Has(id)).ToArray();
            foreach (var s in Plan.Stars)
            {
                var near = all.Where(id => (Pos(id) - s.At).Length <= Plan.Ore).ToArray();
                Assert.That(near.Length, Is.GreaterThanOrEqualTo(8), s.Name);
                Assert.That(near.Count(id => rocks.Get(id).Ore == "voidglass" && rocks.Get(id).Left == 30), Is.GreaterThanOrEqualTo(8), s.Name + ": the richest there is");
                Assert.That(near.Min(id => (Pos(id) - s.At).Length), Is.GreaterThan(s.Cells * .4f), "none in front of the star");
                foreach (var at in Travel.Gates(Data, Id).Select(g => Hollow.Middle + JumpFeature.Direction(g.Degrees) * (0.9f * Chart.Radius(Data, Hollow))).Append(Hollow.Start))
                    Assert.That((at - s.At).Length, Is.GreaterThan(2f * Plan.Reach), s.Name);
            }
            Assert.That(all.Where(id => Plan.Stars.All(s => (Pos(id) - s.At).Length > Plan.Ore)).All(id => rocks.Get(id).Left < 30), Is.True, "elsewhere it is poorer");
        }

        [Test]
        public void ItsShipsAreTheirFoes()
        {
            foreach (var m in Plan.Members)
            {
                var foe = Kind(m.Foe);
                Assert.That((foe.ClassId, foe.Hides, foe.Wake, foe.Boss, foe.Antimatter), Is.EqualTo((m.Class, true, true, false, 0)), m.Foe);
                Assert.That((foe.Mends, foe.Near), Is.EqualTo((40f, 520f)), m.Foe);
            }
        }

        // ---- the clock

        [Test]
        public void NothingWakesInTheFirstWhileThenTheNearestStarWarnsAndOnlyThatOne()
        {
            Game(Beside(1));
            var told = new List<(string, int)>();
            void Note() { foreach (var e in sim.Events.Items) if (e.Type.StartsWith("hush.", StringComparison.Ordinal)) told.Add((e.Type, e.Other)); Stay(Beside(1)); F(player).Hp = F(player).HpMax; }
            var from = sim.Tick;
            Assert.That(Until(HushPhase.Waking, 600f, Note), Is.True);
            Assert.That(Seconds(sim.Tick - from), Is.GreaterThanOrEqualTo(40f));
            Assert.That((Swarm.Star, Out.Length), Is.EqualTo((1, 0)), "the star he is at, and nobody is out yet");
            from = sim.Tick;
            Assert.That(Until(HushPhase.Out, 600f, Note), Is.True);
            Assert.That(Seconds(sim.Tick - from), Is.EqualTo(20f).Within(.1f), "the warning");
            for (int i = 0; i < 8 * Simulation.TickRate; i++) { Note(); sim.Step(); }
            Assert.That(Out.Length, Is.EqualTo(7));
            from = sim.Tick;
            Assert.That(Until(HushPhase.Home, 600f, Note), Is.True);
            Assert.That(Until(HushPhase.Calm, 90f, Note), Is.True);
            Assert.That((Out.Length, Enumerable.Range(1, sim.World.NextId - 1).Count(id => sim.World.Npcs.Has(id) && sim.World.Npcs.Get(id).FoeId != "hive")), Is.EqualTo((0, 0)), "all gone; only their boss lies in its lair");
            from = sim.Tick;
            Assert.That(Until(HushPhase.Waking, 600f, Note), Is.True);
            Assert.That(Seconds(sim.Tick - from), Is.EqualTo(150f).Within(.1f), "calm enough to mine");
            Assert.That(told.Select(e => e.Item1).Distinct(), Is.EqualTo(new[] { HushFeature.Waking, HushFeature.Out, HushFeature.Home, HushFeature.Gone }));
            Assert.That(told.All(e => e.Item2 == 2), Is.True);
        }

        [Test]
        public void ALostShipEndsTheSwarm()
        {
            Game(Beside());
            Until(HushPhase.Out, 200f, () => Stay(Beside()));
            sim.Step(5 * Simulation.TickRate);
            Assert.That(Out, Is.Not.Empty);
            sim.World.Bodies.Get(player) = Body.At(new Vec2(1100f, 0f));   // the rocks beyond the rim
            F(player).Hp = 1f; F(player).Shield = 0f;
            for (int i = 0; i < 300 && Swarm.Phase == HushPhase.Out; i++) { if (F(player).Shield > 0f) F(player).Shield = 0f; sim.Step(); }
            Assert.That(Swarm.Phase, Is.EqualTo(HushPhase.Home));
            Assert.That(Until(HushPhase.Calm, 60f), Is.True);
            Assert.That(Out, Is.Empty, "nobody stays behind");
        }


        [Test]
        public void AnotherSystemHasNoneOfIt()
        {
            sim = NewGame.Create(1, Data, out player, new SaveData { System = "leaving", X = 40, Y = 30, Level = 40, Xp = 220000 }, 0);
            sim.Step(3);
            Assert.That(sim.World.Find<HushSwarm>(), Is.Null);
        }

        // ---- the warning is early enough

        [TestCase(1ul)]
        [TestCase(2ul)]
        [TestCase(3ul)]
        public void AMaxThatLeavesAtTheWarningIsNeverFound(ulong seed)
        {
            var slow = new LairKit { Ship = "max", Mark = 1, Laser = "laser", Inner = new[] { ("generator", 3) } };   // the slowest Max there is
            Game(Beside(), seed, slow);
            Until(HushPhase.Waking, 200f, () => Stay(Beside()));
            sim.Step(3 * Simulation.TickRate);   // he needs a moment to see it
            var away = Plan.Stars[0].At + new Vec2(0f, -260f);
            var found = false;
            for (int i = 0; i < 140 * Simulation.TickRate && Swarm.Phase != HushPhase.Calm; i++)
            {
                if (i % 15 == 0 && (Pos(player) - away).Length > 5f) sim.Send(new Command(Commands.MoveTo, player, away));
                sim.Step();
                found |= Out.Any(id => F(id).Angry);
            }
            Assert.That((Swarm.Phase, found), Is.EqualTo((HushPhase.Calm, false)));
        }

        /// <summary>The nearest one of them came to the ship, and whether it was found, over a whole swarm; the ship lies beside its star and flies as <paramref name="each"/> says.</summary>
        (float nearest, bool found, int passes) Hide(ulong seed, Action<int> each)
        {
            Game(Beside(), seed);
            Until(HushPhase.Waking, 200f, () => Stay(Beside()));
            var nearest = float.MaxValue;
            var found = false;
            var close = new HashSet<int>();
            var passes = 0;
            for (int i = 0; Swarm.Phase == HushPhase.Waking || Swarm.Phase == HushPhase.Out; i++)
            {
                each(i);
                sim.Step();
                foreach (var id in Out)
                {
                    var d = (Pos(id) - Pos(player)).Length;
                    nearest = Math.Min(nearest, d);
                    found |= F(id).Angry;
                    if (d < 20f && close.Add(id)) passes++;
                    if (d > 26f) close.Remove(id);
                }
            }
            return (nearest, found, passes);
        }

        [Test]
        public void AShipThatStopsAtTheWarningIsPassedByInSight([Range(1ul, 12ul, 1ul)] ulong seed)
        {
            var (nearest, found, passes) = Hide(seed, i => { if (i == 3 * Simulation.TickRate) sim.Send(new Command(Commands.Stop, player)); });
            TestContext.Out.WriteLine($"HIDE seed {seed}: nearest {nearest:0.0}, passes {passes}");
            Assert.That(found, Is.False);
            Assert.That(nearest, Is.LessThan(20f), "they drift past where he sees them");
            Assert.That(passes, Is.GreaterThanOrEqualTo(4), "and go on searching");
        }

        [Test]
        public void AShipAtFullSpeedIsFound([Range(1ul, 12ul, 1ul)] ulong seed)
        {
            var star = Plan.Stars[0].At;
            var (_, found, _) = Hide(seed, i =>
            {
                if (i % 30 != 0) return;
                var a = i / 30f * .12f;   // round and round the star, where the ore is
                sim.Send(new Command(Commands.MoveTo, player, star + new Vec2(MathF.Cos(a), MathF.Sin(a)) * 60f));
            });
            Assert.That(found, Is.True);
        }

        [Test]
        public void WhoIsHuntedAndLiesStillIsLostAfterAWhileAndWhoShootsIsNot()
        {
            foreach (var shoots in new[] { false, true })
            {
                Game(Beside());
                Until(HushPhase.Out, 200f, () => Stay(Beside()));
                for (int i = 0; i < 20 * Simulation.TickRate && !Out.Any(id => F(id).Angry); i++) { sim.World.Bodies.Get(player).Vel = new Vec2(Ships.Cells(sim.World.Stats.Get(player).Speed), 0f); sim.World.Bodies.Get(player).Pos = Beside(); sim.Step(); }
                Assert.That(Out.Any(id => F(id).Angry), Is.True, "found at speed");
                var lost = -1;
                for (int i = 0; i < 30 * Simulation.TickRate; i++)
                {
                    Stay(Beside()); F(player).Hp = F(player).HpMax;
                    if (shoots) sim.World.Find<Gunfire>().Get(player).On = F(player).Firing = true;
                    sim.Step();
                    if (lost < 0 && !Out.Any(id => F(id).Angry)) lost = i;
                    if (!shoots && lost >= 0) break;
                }
                if (shoots) Assert.That(lost, Is.EqualTo(-1));
                else Assert.That(Seconds(lost), Is.InRange(9f, 25f));
            }
        }

        // ---- unseen until close

        [Test]
        public void NobodySeesOneUntilItIsCloseNorCanAimAtIt()
        {
            Game(Beside());
            Until(HushPhase.Out, 200f, () => Stay(Beside()));
            sim.Step(3);
            var one = Out[0];
            void Hold(float away, int ticks) { for (int i = 0; i < ticks; i++) { Stay(Beside()); sim.World.Bodies.Get(one) = Body.At(Beside() + new Vec2(away, 0f)); sim.Step(); } }
            Hold(40f, 5);
            Assert.That(Cloaked.Is(sim.World, one), Is.True);
            sim.Send(new Command(Combat.Fire, one));
            Hold(40f, 2);
            Assert.That(F(player).Target, Is.Zero);
            Hold(24f, 2);
            Assert.That(Cloaked.Is(sim.World, one), Is.False, "26 cells");
            sim.Send(new Command(Combat.Focus, one));
            Hold(24f, 2);
            Assert.That(F(player).Target, Is.EqualTo(one));
        }
    }
}
