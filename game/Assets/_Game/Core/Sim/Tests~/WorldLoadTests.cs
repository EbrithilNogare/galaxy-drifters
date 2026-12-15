using System;
using System.Collections.Generic;
using GD.Data;
using NUnit.Framework;

namespace GD.Core.Sim.Tests
{
    /// <summary>The Debug menu's load test: its numbers (data/loadtest.json) and the search that finds how much load the game carries.</summary>
    public class WorldLoadTests
    {
        static LoadTuning Tuning(string json = "[{\"id\":\"default\",\"intervalSeconds\":3,\"warmupSeconds\":1.5,\"targetFps\":60,\"tolerance\":0.95,\"maxFactor\":128,\"startStep\":2,\"minStep\":1.15}]") =>
            LoadTuning.Of(DataSet.Load(new Dictionary<string, string> { ["loadtest"] = json }, new Topic[] { LoadTuning.Topic() }));

        /// <summary>Runs the search against a game whose frame rate is <paramref name="fpsAt"/> of the factor; returns the judgements made.</summary>
        static (LoadSearch search, int judged) Run(Func<float, float> fpsAt, LoadTuning t = null)
        {
            var s = new LoadSearch(t ?? Tuning());
            var n = 0;
            while (!s.Settled && n < 100) { s.Judge(fpsAt(s.Factor)); n++; }
            return (s, n);
        }

        [Test]
        public void TheDataIsTheTestsNumbers()
        {
            var t = Tuning();
            Assert.That((t.IntervalSeconds, t.TargetFps, t.Tolerance, t.MaxFactor), Is.EqualTo((3f, 60f, 0.95f, 128f)));
            Assert.Throws<DataException>(() => Tuning("[{\"id\":\"default\",\"intervalSeconds\":3,\"warmupSeconds\":1.5,\"targetFps\":60,\"tolerance\":0.95,\"maxFactor\":128,\"startStep\":2,\"minStep\":2}]"), "the end step must be under the start step");
        }

        [Test]
        public void ItDoublesWhileTheFrameRateHoldsThenNarrowsAndSettlesJustUnderTheLimit()
        {
            // a game that runs 60 fps at x10 and slower beyond: fps = 600 / factor
            var (s, judged) = Run(f => 600f / f);
            Assert.That(s.Settled);
            Assert.That(s.Factor, Is.InRange(8.5f, 10.52f), "the largest factor that held the target within the tolerance (57 fps), not above it");
            Assert.That(600f / s.Factor, Is.GreaterThanOrEqualTo(57f));
            Assert.That(judged, Is.LessThan(16));
        }

        [Test]
        public void ItStartsWithDoublingAndTheStepNarrowsEveryTimeTheDirectionTurns()
        {
            var s = new LoadSearch(Tuning());
            Assert.That(s.Judge(200), Is.EqualTo(2f)); Assert.That(s.Judge(200), Is.EqualTo(4f)); Assert.That(s.Judge(200), Is.EqualTo(8f));
            Assert.That(s.Judge(30), Is.EqualTo(8f / MathF.Sqrt(2f)).Within(1e-4f), "too slow: it halves with the narrower step");
            Assert.That(s.Step, Is.EqualTo(MathF.Sqrt(2f)).Within(1e-5f));
            Assert.That(s.Best, Is.EqualTo(4f), "x4 was the last factor that held (x8 did not)");
        }

        [Test]
        public void ADisplayCappedGameThatReadsJustUnderTheTargetStillHoldsIt()
        {
            var s = new LoadSearch(Tuning());
            Assert.That(s.Holds(59.4f), Is.True, "a 60 Hz screen measures a little under 60");
            Assert.That(s.Holds(57.0f), Is.True, "60 x 0.95");
            Assert.That(s.Holds(56.9f), Is.False);
            Assert.That(s.Judge(59.4f), Is.EqualTo(2f), "so it goes up, not down");
            var (capped, _) = Run(f => 59.6f);
            Assert.That(capped.Factor, Is.EqualTo(128f), "a game that always shows the display rate holds everything");
        }

        [Test]
        public void ItStopsAtTheMaximumWhenTheGameHoldsEverything()
        {
            var (s, _) = Run(f => 144f);
            Assert.That(s.Factor, Is.EqualTo(128f));
            Assert.That(s.Settled);
        }

        [Test]
        public void ItSettlesAtTheNormalWorldWhenEvenThatIsTooSlow()
        {
            var (s, _) = Run(f => 20f);
            Assert.That(s.Factor, Is.EqualTo(1f));
            Assert.That(s.Settled);
        }

        [Test]
        public void ASettledSearchStaysWhereItIs()
        {
            var (s, _) = Run(f => 600f / f);
            var at = s.Factor;
            Assert.That(s.Judge(1f), Is.EqualTo(at));
            Assert.That(s.Judge(1000f), Is.EqualTo(at));
        }

        [Test]
        public void TheCommandNeverAsksForLessThanTheNormalWorld()
        {
            Assert.That(WorldLoad.Factor(new Command(WorldLoad.Name, 1, new Vec2(0.2f, 0))), Is.EqualTo(1f));
            Assert.That(WorldLoad.Factor(new Command(WorldLoad.Name, 1, new Vec2(16, 0))), Is.EqualTo(16f));
        }
    }
}
