using System;
using System.Collections.Generic;
using System.Linq;
using GD.Core.Sim;
using GD.Data;
using GD.Features.Achievements.Sim;
using GD.Features.Books.Sim;
using GD.Features.Combat.Sim;
using GD.Features.Jump.Sim;
using GD.Features.Lairs.Sim;
using GD.Features.Missions.Sim;
using GD.Features.Skills.Sim;
using GD.Features.Sol.Sim;
using GD.Features.Trade.Sim;
using NUnit.Framework;

namespace GD.App.Sim.Tests
{
    /// <summary>The Auditor, the boss of the Tesk in Setik (docs/design/04-combat-death.md → Species bosses): he shoots from farther than any laser of yours and backs off slowly behind a plain shield, while his clerks fly round you. His strength: <see cref="AuditorFightTests"/>.</summary>
    public class AuditorTests
    {
        const long Now = 1_765_440_000;
        static readonly DataSet Data = AppSimTests.RepoData();
        static readonly LairPlan Plan = Data.Get(LairPlan.Topic()).Single(p => p.Id == "auditor");
        static readonly StarSystem Setik = StarSystem.Find(Data, "setik");
        static readonly LairKit Max = new LairKit { Ship = "max", Mark = 3, Inner = new[] { ("generator", 3), ("shield", 9) } };
        static readonly Vec2 Inward = (Setik.Middle - Plan.At) * (1f / (Setik.Middle - Plan.At).Length);
        Simulation sim;
        int player;

        void Game(float away) { sim = Max.Game(Data, 1, Plan.At + Inward * away, out player, "setik"); sim.Step(4); }

        static Lair Of(Simulation sim) => Enumerable.Range(1, sim.World.NextId - 1).Where(sim.World.Find<Lair>().Has).Select(e => sim.World.Find<Lair>().Get(e)).Single(l => l.Id == "auditor");
        Lair Nest => Of(sim);
        int[] Clerks => Nest.Drones.Where(d => d != 0 && sim.World.Alive(d)).ToArray();
        Vec2 Pos(int id) => sim.World.Bodies.Get(id).Pos;
        ref Fighter F(int id) => ref sim.World.Find<Fighter>().Get(id);
        static Foe Kind(string id) => Data.Get(Foe.Topic()).Single(f => f.Id == id);

        /// <summary>That long with the player's ship whole; <paramref name="hold"/>: held on that spot.</summary>
        void Seconds(float s, Vec2? hold = null, Action each = null)
        {
            for (var i = 0; i < s * Simulation.TickRate; i++)
            {
                if (hold is { } at) sim.World.Bodies.Get(player) = Body.At(at);
                F(player).Hp = F(player).HpMax;
                each?.Invoke();
                sim.Step();
            }
        }

        [Test]
        public void HisLairIsFarFromEverythingElseInSetik()
        {
            var radius = Chart.Radius(Data, Setik);
            var others = Travel.Gates(Data, "setik").Select(g => Setik.Middle + JumpFeature.Direction(g.Degrees) * (0.9f * radius)).Append(Setik.Start).Concat(Setik.Stations.Select(s => s.At)).Concat(Setik.Homes.Select(h => h.At))
                .Concat(Data.Get(BookRace.Topic()).Single(b => b.Id == "tesk").Places.Where(p => p.System == "setik").Select(p => p.At)).Append(Data.Get(MainMission.Topic()).Single(m => m.Id == "tesk-ledger").Goal.At);
            foreach (var at in others) Assert.That((at - Plan.At).Length, Is.GreaterThan(300f), $"{at}");
        }

        [Test]
        public void HeShootsFromFartherThanAnyLaserAndKeepsTheLongestDistanceOfTheSpeciesBosses()
        {
            var t = CombatTuning.Of(Data);
            float Reach(Foe f) => f.Reach > 0 ? f.Reach : t.LaserRange;
            var he = Kind("auditor");
            Assert.That(he.Reach / t.Reach(4f, 4), Is.InRange(1.02f, 1.15f), "a little farther than a level 4 laser");
            foreach (var other in new[] { "akkra", "lissa", "ullo" }.Select(Kind))
            {
                Assert.That(Reach(he), Is.GreaterThan(Reach(other)), other.Id);
                Assert.That(Reach(he) * he.Keep, Is.GreaterThan(1.1f * Reach(other) * other.Keep), other.Id);
                Assert.That(he.Hull, Is.GreaterThan(other.Hull), other.Id);
            }
        }

        [Test]
        public void AShipOfHisHourCatchesHimAndHeNeverLeavesTheSystemNorStopsShootingAtTheRim()
        {
            Game(60f);
            var rim = Chart.Radius(Data, Setik);
            float caught = -1f, gone = 0f, farthest = 0f;
            var hits = 0;
            Seconds(240f, null, () =>
            {
                Vec2 me = Pos(player), him = Pos(Nest.Boss);
                var to = him - me;
                sim.Send(new Command(Commands.MoveTo, player, him - to * (29f / Math.Max(1f, to.Length))));
                if (caught < 0f && to.Length < 34f) caught = sim.Tick / (float)Simulation.TickRate;
                if (caught >= 0f) gone = Math.Max(gone, to.Length);
                farthest = Math.Max(farthest, (him - Setik.Middle).Length);
                if (sim.Tick == 200L * Simulation.TickRate) hits = F(player).Hits;
            });
            Assert.That(caught, Is.InRange(0f, 15f));
            Assert.That(gone, Is.LessThan(39f), "once caught he stays in reach of level 3 lasers");
            Assert.That(farthest, Is.InRange(rim - 5f, rim + .5f), "he backs off to the rim and no farther");
            Assert.That(F(player).Hits, Is.GreaterThan(hits + 500), "with his back to the rim he shoots as ever");
        }

        [Test]
        public void HisShieldIsAPlainOne()
        {
            Game(30f);
            Seconds(1f);
            var warship = Enumerable.Range(1, sim.World.NextId - 1).First(id => sim.World.Npcs.Has(id) && sim.World.Npcs.Get(id).FoeId == "tesk_warship");
            var boss = Nest.Boss;
            Assert.That((F(boss).ShieldMax, F(boss).Regen, F(boss).Silk, F(boss).Gel, sim.World.Npcs.Get(boss).Shell), Is.EqualTo((5000f, F(warship).Regen, false, false, false)));
            F(boss).Shield = 10f;
            sim.Send(new Command(Combat.Fire, boss));
            Seconds(2f);
            Assert.That((F(boss).Shield, F(boss).Hp < F(boss).HpMax), Is.EqualTo((0f, true)));
            sim.Send(new Command(Combat.Fire, boss));
            Seconds(2f);
            Assert.That(F(boss).Shield, Is.Zero, "it waits first");
            Seconds(4f);
            Assert.That(F(boss).Shield, Is.GreaterThan(0f));
        }

        [Test]
        public void HisClerksComeFromHimFlyRoundYouBothWaysAndAreTwelveInAll()
        {
            var here = Plan.At + Inward * 40f;
            Game(40f);
            var known = new HashSet<int>();
            var turned = new Dictionary<int, float>();
            var last = new Dictionary<int, float>();
            Seconds(45f, here, () =>
            {
                foreach (var c in Clerks)
                {
                    if (known.Add(c))
                    {
                        Assert.That((Pos(c) - Pos(Nest.Boss)).Length, Is.LessThan(9f), "out of him");
                        Assert.That((Pos(c) - here).Length, Is.GreaterThan(12f), "never beside you");
                    }
                    var off = Pos(c) - here;
                    if (off.Length > 16f) continue;
                    var a = MathF.Atan2(off.Y, off.X);
                    if (last.TryGetValue(c, out var was)) turned[c] = turned.GetValueOrDefault(c) + MathF.IEEERemainder(a - was, 2f * MathF.PI);
                    last[c] = a;
                }
            });
            Assert.That((known.Count, Clerks.Length, Nest.Stock), Is.EqualTo((5, 5, 7)), "five at once");
            foreach (var c in Clerks) Assert.That((Pos(c) - here).Length, Is.InRange(5f, 16f), "close, and in reach of their guns");
            Assert.That((turned.Values.Max(), turned.Values.Min()), Is.EqualTo((9f, -9f)).Using<(float, float)>((got, least) => got.Item1 > least.Item1 && got.Item2 < least.Item2), "more than once round, some each way");
            Seconds(60f, here, () => { foreach (var c in Clerks) { known.Add(c); if (sim.Tick % 20 == 0) sim.World.Destroy(c); } });
            Assert.That((known.Count, Clerks.Length, Nest.Stock), Is.EqualTo((12, 0, 0)), "and nobody farms them");
        }

        [Test]
        public void HisDeathPaysOnceCountsAsABossAndEndsTheClerksForAnHour()
        {
            Game(30f);
            sim.Send(new Command(WallClock.At(Now), player));
            Seconds(10f);
            Assert.That(Clerks, Is.Not.Empty);
            var bosses = Array.IndexOf(sim.World.Find<Achieved>().Get(player).Ids, "bosses");
            int Count() => (int)sim.World.Find<Achieved>().Get(player).Counts[bosses];
            var (lode, had, loot) = (sim.World.Find<Purse>().Get(player).Lode, Count(), new Dictionary<string, int>());
            int fell = 0, beaten = 0;
            sim.Send(new Command(Combat.Fire, Nest.Boss));
            Seconds(6f, null, () =>
            {
                if (Nest.Boss != 0) { F(Nest.Boss).Shield = 0f; F(Nest.Boss).Hp = Math.Min(F(Nest.Boss).Hp, 1f); }
                foreach (var e in sim.Events.Items)
                {
                    if (e.Type == LairsFeature.Fell) fell++;
                    if (e.Type == LairsFeature.BeatenOf("auditor")) beaten++;
                    if (e.Type == Combat.Destroyed && sim.World.Find<Wreck>().Has(e.Other) && sim.World.Find<Wreck>().Get(e.Other).Foe == "auditor") { var w = sim.World.Find<Wreck>().Get(e.Other); for (var i = 0; i < w.Loot.Length; i++) loot[w.Loot[i]] = w.Pieces[i]; }
                }
            });
            Assert.That((fell, beaten, Nest.Boss, Nest.DronesOut, Count() - had), Is.EqualTo((1, 1, 0, 0, 1)));
            Assert.That(sim.World.Find<Purse>().Get(player).Lode - lode, Is.EqualTo(20000));
            Assert.That(loot, Is.EquivalentTo(new Dictionary<string, int> { ["glyphs"] = 10, ["relic"] = 5 }));
            Assert.That(sim.World.Find<SkillTree>().Get(player).Givers, Is.EqualTo(new[] { "auditor" }), "a skill point");
            Seconds(30f);
            Assert.That((Clerks.Length, sim.World.Find<Purse>().Get(player).Lode - lode), Is.EqualTo((0, 20000)));

            var rules = GameSave.Rules(Data);
            var saved = Save.Read(Save.Write(GameSave.Capture(sim, player, new SaveData(), Now + 60), rules), rules);
            Assert.That(saved.Lairs.Select(l => l.Lair), Is.EqualTo(new[] { "auditor" }));
            foreach (var (later, there) in new[] { (1800, false), (3700, true) })
            {
                var again = NewGame.Create(1, Data, out _, saved, Now + later);
                again.Step(4);
                Assert.That((Of(again).Boss != 0, Of(again).Stock), Is.EqualTo((there, there ? 12 : 0)), $"{later} s later");
            }
        }
    }
}
