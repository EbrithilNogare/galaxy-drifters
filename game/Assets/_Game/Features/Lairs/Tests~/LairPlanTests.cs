using System;
using System.Collections.Generic;
using System.Linq;
using GD.App.Sim;
using GD.App.Sim.Tests;
using GD.Core.Sim;
using GD.Data;
using GD.Features.Lairs.Sim;
using NUnit.Framework;

namespace GD.Features.Lairs.Tests
{
    /// <summary>The lairs alone (no Combat: a boss dies when the test destroys it): where the mines lie, who comes and goes, and what the save holds.</summary>
    public class LairPlanTests
    {
        const long Now = 1_800_000_000;

        static readonly DataSet Data = AppSimTests.RepoData();

        static LairPlan Plan(string id) => Data.Get(LairPlan.Topic()).Single(l => l.Id == id);

        /// <summary>The player at the start of the Fence and nothing but the lairs.</summary>
        static Simulation Game(out int player, IReadOnlyList<LairDeath> saved = null, long now = Now, string system = "fence", ulong seed = 1)
        {
            var clock = new WallClock();
            var systems = new ISystem[] { clock }.Concat(LairsFeature.Hazards(Data, system)).Concat(LairsFeature.Systems(Data, system)).Append(new Motion()).ToArray();
            var sim = new Simulation(seed, systems);
            player = NewGame.Start(sim, Data, null, 0, false);
            clock.Load(sim, player, null, now);
            LairsFeature.Import(sim, player, saved);
            return sim;
        }

        static ref Lair Of(Simulation sim, string id)
        {
            var lairs = sim.World.Find<Lair>();
            for (int i = 1; i < sim.World.NextId; i++) if (lairs.Has(i) && lairs.Get(i).Id == id) return ref lairs.Get(i);
            throw new InvalidOperationException("no lair " + id);
        }

        static void Kill(Simulation sim, string lair) { sim.World.Destroy(Of(sim, lair).Boss); sim.Step(); }

        [Test]
        public void TheMinesLieInTheFieldApartAndNeverInTheLaneOrUnderTheBoss()
        {
            var plan = Plan("oru");
            var f = plan.Mines;
            var lane = new Vec2(MathF.Cos(f.GapDegrees * MathF.PI / 180f), MathF.Sin(f.GapDegrees * MathF.PI / 180f));
            for (ulong seed = 1; seed <= 60; seed++)
            {
                var mines = LairShips.MinePlaces(plan, seed, 1);
                Assert.That(mines, Has.Length.EqualTo(f.Count), $"seed {seed}");
                for (int i = 0; i < mines.Length; i++)
                {
                    var off = mines[i] - plan.At;
                    Assert.That(off.Length, Is.InRange(f.From, f.To));
                    Assert.That(off.Length - f.Trigger, Is.GreaterThan(MineField.Clear), "the boss's start");
                    if (off.X * lane.X + off.Y * lane.Y > 0) Assert.That(Math.Abs(off.X * lane.Y - off.Y * lane.X), Is.GreaterThanOrEqualTo(f.GapWidth / 2f + f.Trigger), "the lane");
                    for (int j = 0; j < i; j++) Assert.That((mines[i] - mines[j]).Length, Is.GreaterThanOrEqualTo(f.Apart));
                }
            }
            Assert.That(LairShips.MinePlaces(plan, 7, 1), Is.EqualTo(LairShips.MinePlaces(plan, 7, 1)));
            Assert.That(LairShips.MinePlaces(plan, 7, 2), Is.Not.EqualTo(LairShips.MinePlaces(plan, 7, 1)), "another field when the boss is back");
            Assert.That(LairShips.MinePlaces(plan, 8, 1), Is.Not.EqualTo(LairShips.MinePlaces(plan, 7, 1)), "another game, another field");
        }

        [Test]
        public void ABossIsThereWithItsEscortAndASystemWithoutALairHasNothing()
        {
            var sim = Game(out var player);
            sim.Step(3);
            Assert.That((Of(sim, "oru").Escorts, Of(sim, "oru").Lying, Of(sim, "oru").Lives), Is.EqualTo((4, Plan("oru").Mines.Count, 1)));
            Assert.That((Of(sim, "quiet").Escorts, Of(sim, "quiet").DronesOut, Of(sim, "quiet").Storm), Is.EqualTo((0, 0, Plan("quiet").Storm)));
            Assert.That(sim.World.Npcs.Get(Of(sim, "quiet").Boss).Silent, Is.True);
            Assert.That(sim.World.Npcs.Get(Of(sim, "oru").Boss).Guard, Is.True);

            var sol = Game(out _, null, Now, "sol");
            sol.Step(3);
            Assert.That((sol.World.NextId, sol.World.Find<Lair>().Count), Is.EqualTo((2, 0)));
        }

        [Test]
        public void ADeadBossIsBackAfterItsHourWholeAndNeverInSight()
        {
            var sim = Game(out var player);
            sim.Step(3);
            sim.World.Destroy(Of(sim, "oru").Escort[1]);
            Of(sim, "oru").Fuse[0] = Lair.Gone;
            var mines = Of(sim, "oru").Mines;
            Kill(sim, "oru");
            Assert.That((Of(sim, "oru").Boss, Of(sim, "oru").Lying, Of(sim, "oru").Back), Is.EqualTo((0, 0, 60 * 60 * 30)), "his field dies with him");
            sim.Step(60 * 60 * 30 - 10);
            Assert.That(Of(sim, "oru").Boss, Is.EqualTo(0), "not a moment before");
            sim.World.Bodies.Set(player, Body.At(Plan("oru").At + new Vec2(100f, 0f)));
            sim.Step(600);
            Assert.That(Of(sim, "oru").Boss, Is.EqualTo(0), "nobody appears where the player can see it");
            sim.World.Bodies.Set(player, Body.At(Vec2.Zero));
            sim.Step(1);
            Assert.That((Of(sim, "oru").Boss != 0, Of(sim, "oru").Lying, Of(sim, "oru").Escorts, Of(sim, "oru").Lives), Is.EqualTo((true, Plan("oru").Mines.Count, 4, 2)));
            Assert.That(Of(sim, "oru").Mines, Is.Not.EqualTo(mines));
        }

        [Test]
        public void ALostEscortIsBackAfterAWhileOfCalm()
        {
            var sim = Game(out _);
            sim.Step(3);
            sim.World.Destroy(Of(sim, "oru").Escort[1]);
            var ticks = (int)(LairTuning.Of(Data).EscortBackSeconds * 30f);
            sim.Step(ticks - 2);
            Assert.That(Of(sim, "oru").Escorts, Is.EqualTo(3));
            sim.Step(4);
            Assert.That(Of(sim, "oru").Escorts, Is.EqualTo(4));
        }

        static (string, long)[] Away(Simulation sim) => LairsFeature.Export(sim).Select(d => (d.Lair, d.At)).ToArray();

        [Test]
        public void TheSaveHoldsTheSecondOfTheDeathUnchangedAndTheHourPassesWhileTheGameIsClosed()
        {
            var sim = Game(out _);
            sim.Step(3);
            Assert.That(Away(sim), Is.Empty, "nobody is dead: nothing to save");
            Kill(sim, "quiet");
            var died = new[] { ("quiet", Now + 1) };
            Assert.That(Away(sim), Is.EqualTo(died));
            sim.Step(20 * 60 * 30);
            Assert.That(Away(sim), Is.EqualTo(died), "twenty minutes later: the same second");

            var saved = LairsFeature.Export(sim);
            var soon = Game(out _, saved, Now + 30 * 60);
            Assert.That(Away(soon), Is.EqualTo(died), "saved again before the first tick: the same");
            soon.Step(3);
            Assert.That(Of(soon, "quiet").Back, Is.EqualTo(30 * 60 * 30 + 30 - 3), "half an hour is left");
            Assert.That((Of(soon, "quiet").Boss, Of(soon, "quiet").Storm, Of(soon, "oru").Boss != 0), Is.EqualTo((0, 0f, true)), "no storm without her; the other boss is at home");
            Assert.That(Away(soon), Is.EqualTo(died));

            var late = Game(out _, saved, Now + 61 * 60);
            late.Step(3);
            Assert.That(Of(late, "quiet").Boss, Is.Not.EqualTo(0), "the hour is over");
            Assert.That(Away(late), Is.Empty);
        }

        [Test]
        public void AnHourWithoutATickCountsOnceTheClockIsTold()
        {
            var sim = Game(out var player);
            sim.Step(3);
            Kill(sim, "oru");
            sim.Send(new Command(WallClock.At(Now + 3500), player));   // the tab was hidden: no tick ran
            sim.Step(1);
            Assert.That((Of(sim, "oru").Boss, Of(sim, "oru").Back), Is.EqualTo((0, 101 * 30)));
            sim.Send(new Command(WallClock.At(Now + 3601), player));
            sim.Step(1);
            Assert.That((Of(sim, "oru").Boss != 0, Of(sim, "oru").Lying), Is.EqualTo((true, Plan("oru").Mines.Count)));
        }

        [Test]
        public void AClockSetBackCostsOneFullWaitAtMost()
        {
            var sim = Game(out var player);
            sim.Step(3);
            Kill(sim, "oru");
            sim.Send(new Command(WallClock.At(Now - 1_000_000), player));
            sim.Step(1);
            Assert.That((Of(sim, "oru").Back, Away(sim).Single().Item2), Is.EqualTo((60 * 60 * 30, Now - 1_000_000)), "it died just now");
            sim.Step(60 * 60 * 30 + 1);
            Assert.That(Of(sim, "oru").Boss, Is.Not.EqualTo(0));

            var back = Game(out _, new[] { new LairDeath("oru", Now + 999999) });
            back.Step(3);
            Assert.That((Of(back, "oru").Back, Away(back).Single().Item2), Is.EqualTo((60 * 60 * 30 - 3, Now)), "and at a load");
        }

        [Test]
        public void TheSaveOfAnotherSystemKeepsTheDeathAndNonsenseIsDropped()
        {
            var saved = new[] { new LairDeath("oru", Now - 60), new LairDeath("nobody", Now - 60), new LairDeath("oru", Now - 5), new LairDeath("quiet", Now - 3600) };
            var sol = Game(out var player, saved, Now, "sol");
            sol.Step(3);
            Assert.That(Away(sol), Is.EqualTo(new[] { ("oru", Now - 60) }));
            sol.Send(new Command(WallClock.At(Now + 3600), player));
            sol.Step(1);
            Assert.That(Away(sol), Is.Empty, "over by now");
        }

        [NonParallelizable] [Test]
        public void ATickOfACalmLairAllocatesNothing()
        {
            var sim = Game(out _);
            sim.Step(200);
            var before = GC.GetAllocatedBytesForCurrentThread();
            sim.Step(3000);
            Assert.That(GC.GetAllocatedBytesForCurrentThread() - before, Is.EqualTo(0));
        }

        [TestCase("\"from\": 28", "\"from\": 12", "never lie under the boss's start")]
        [TestCase("\"blast\": 7", "\"blast\": 12", "never warned")]
        [TestCase("\"to\": 80", "\"to\": 20", "must be more than from")]
        public void ABadFieldIsRefused(string was, string now, string why)
        {
            var files = AppSimTests.RepoFiles();
            Assert.That(files["lairs"], Does.Contain(was));
            files["lairs"] = files["lairs"].Replace(was, now);
            Assert.That(string.Join("\n", DataSet.Check(files, FeatureList.Topics())), Does.Contain(why));
        }

        [Test]
        public void AFieldWithNoRoomForItsMinesIsRefused()
        {
            var files = AppSimTests.RepoFiles();
            files["lairs"] = files["lairs"].Replace("\"apart\": 15", "\"apart\": 40");
            var data = DataSet.Load(files, FeatureList.Topics());
            Assert.That(() => LairsFeature.Systems(data, "fence"), Throws.TypeOf<DataException>().With.Message.Contains("too many to lay"));
        }
    }
}
