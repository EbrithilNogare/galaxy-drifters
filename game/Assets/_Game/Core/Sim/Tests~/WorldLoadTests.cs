using System;
using System.Collections.Generic;
using GD.Data;
using NUnit.Framework;

namespace GD.Core.Sim.Tests
{
    /// <summary>The Debug menu's load test: its numbers (data/loadtest.json) and the search that finds how much load the game carries.</summary>
    public class WorldLoadTests
    {
        static LoadTuning Tuning(string json = "[{\"id\":\"default\",\"intervalSeconds\":5,\"warmupSeconds\":2,\"targetFps\":60,\"tolerance\":0.95,\"maxFactor\":128,\"startStep\":2,\"step\":1.1}]") =>
            LoadTuning.Of(DataSet.Load(new Dictionary<string, string> { ["loadtest"] = json }, new Topic[] { LoadTuning.Topic() }));

        /// <summary>A search judged <paramref name="times"/> times against a game whose frame rate is <paramref name="fpsAt"/> of the factor.</summary>
        static LoadSearch Run(Func<float, float> fpsAt, int times, LoadSearch s = null)
        {
            s ??= new LoadSearch(Tuning());
            for (var n = 0; n < times; n++) s.Judge(fpsAt(s.Factor));
            return s;
        }

        [Test]
        public void TheDataIsTheTestsNumbers()
        {
            var t = Tuning();
            Assert.That((t.IntervalSeconds, t.TargetFps, t.Tolerance, t.MaxFactor), Is.EqualTo((5f, 60f, 0.95f, 128f)));
            Assert.Throws<DataException>(() => Tuning("[{\"id\":\"default\",\"intervalSeconds\":5,\"warmupSeconds\":2,\"targetFps\":60,\"tolerance\":0.95,\"maxFactor\":128,\"startStep\":2,\"step\":2}]"), "the small step must be under the first one");
        }

        [Test]
        public void ItDoublesUntilTheFrameRateDropsThenSwingsRoundTheLimitInSmallSteps()
        {
            var s = new LoadSearch(Tuning());   // a game that runs 60 fps at x10 and slower beyond: the limit is x10.5 (57 fps)
            Assert.That(new[] { s.Judge(600f), s.Judge(300f), s.Judge(150f), s.Judge(75f) }, Is.EqualTo(new[] { 2f, 4f, 8f, 16f }));
            Assert.That((s.Fine, s.Fit), Is.EqualTo((false, 8f)));
            Assert.That(s.Judge(37.5f), Is.EqualTo(16f / 1.1f).Within(1e-3f), "too slow: from now on by a tenth");
            Assert.That(s.Fine);
            Run(f => 600f / f, 5, s);
            for (var n = 0; n < 50; n++)
            {
                s.Judge(600f / s.Factor);
                Assert.That(s.Factor, Is.InRange(10.52f / 1.11f, 10.52f * 1.11f), "it never stops and never leaves the limit by more than a step");
                Assert.That(s.Fit, Is.InRange(10.52f / 1.11f, 10.53f), "the best fit is the largest that holds");
            }
            Assert.That(s.FitFps, Is.GreaterThanOrEqualTo(57f));
        }

        [Test]
        public void AWrongAnswerFromAPeakCorrectsItself()
        {
            var s = Run(f => f >= 4f ? 20f : 200f, 3);   // the peak of making the ships: x4 looks too slow
            Assert.That(s.Fine);
            Run(f => 600f / f, 30, s);
            Assert.That(s.Fit, Is.InRange(9.4f, 10.53f), "it climbs back to what the game carries");
        }

        [Test]
        public void ADisplayCappedGameThatReadsJustUnderTheTargetStillHoldsIt()
        {
            var s = new LoadSearch(Tuning());
            Assert.That((s.Holds(59.4f), s.Holds(57.0f), s.Holds(56.9f)), Is.EqualTo((true, true, false)), "a 60 Hz screen measures a little under 60; 57 is 60 x 0.95");
            Assert.That(s.Judge(59.4f), Is.EqualTo(2f), "so it goes up, not down");
        }

        [Test]
        public void ItStaysBetweenTheNormalWorldAndTheMaximum()
        {
            var most = Run(f => 144f, 20);
            Assert.That((most.Factor, most.Fit), Is.EqualTo((128f, 128f)), "a game that holds everything");
            var least = Run(f => 20f, 20);
            Assert.That((least.Factor, least.Fit, least.FitFps), Is.EqualTo((1f, 1f, 0f)), "even the normal world is too slow: no fit");
        }

        [Test]
        public void TheCommandNeverAsksForLessThanTheNormalWorld()
        {
            Assert.That(WorldLoad.Factor(new Command(WorldLoad.Name, 1, new Vec2(0.2f, 0))), Is.EqualTo(1f));
            Assert.That(WorldLoad.Factor(new Command(WorldLoad.Name, 1, new Vec2(16, 0))), Is.EqualTo(16f));
        }
    }
}
