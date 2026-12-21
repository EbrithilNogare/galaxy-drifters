using GD.Features.CloudSave.Sim;
using NUnit.Framework;

namespace GD.Features.CloudSave.Tests
{
    /// <summary>The upload schedule and the back-off, with the numbers of data/cloud.json (10 s after a change, 300 s apart, 10 s timeout).</summary>
    public class UploadPlanTests
    {
        static readonly CloudTuning Tuning = new CloudTuning("https://x.example", 300, 10, 10);
        const long S = 1000;

        static bool Should(long now, long lastUpload = 0, bool changed = true, long lastChange = 0, bool inFlight = false, long blocked = 0, bool hidden = false) =>
            UploadPlan.ShouldUpload(now, lastUpload, changed, lastChange, inFlight, blocked, hidden, Tuning);

        [Test]
        public void TheDataFileHasTheDocumentedNumbers()
        {
            var t = CloudTuning.Of(GD.App.Sim.Tests.AppSimTests.RepoData());
            Assert.That((t.Url, t.UploadEverySeconds, t.AfterChangeSeconds, t.TimeoutSeconds), Is.EqualTo(("https://galaxy-drifters.d-3fa.workers.dev", 300, 10, 10)));
        }

        [Test]
        public void NothingNewMeansNoUpload() => Assert.That(Should(1000 * S, changed: false, hidden: true), Is.False);

        [Test]
        public void AfterAChangeItWaitsTenSeconds()
        {
            Assert.That(Should(1000 * S, lastChange: 995 * S), Is.False, "5 s after the change");
            Assert.That(Should(1000 * S, lastChange: 990 * S), Is.True, "10 s after the change");
        }

        [Test]
        public void UploadsAreAtLeastThreeHundredSecondsApart()
        {
            Assert.That(Should(1000 * S, lastUpload: 800 * S, lastChange: 900 * S), Is.False, "200 s after the last upload");
            Assert.That(Should(1100 * S, lastUpload: 800 * S, lastChange: 900 * S), Is.True, "300 s after it");
        }

        [Test]
        public void AHiddenPageUploadsAtOnceWhateverTheSpacing() => Assert.That(Should(1000 * S, lastUpload: 999 * S, lastChange: 1000 * S, hidden: true), Is.True);

        [Test]
        public void NeverWhileOneIsInFlight() => Assert.That(Should(5000 * S, inFlight: true, hidden: true), Is.False);

        [Test]
        public void ABackOffHoldsEvenAHiddenPage()
        {
            Assert.That(Should(1000 * S, blocked: 1060 * S, hidden: true), Is.False);
            Assert.That(Should(1000 * S, blocked: 1060 * S), Is.False);
            Assert.That(Should(1060 * S, blocked: 1060 * S, hidden: true), Is.True, "free again at the moment it ends");
        }

        [TestCase(200L, UploadResult.Stored)] [TestCase(201L, UploadResult.Stored)] [TestCase(429L, UploadResult.Slow)] [TestCase(503L, UploadResult.Full)] [TestCase(413L, UploadResult.TooBig)]
        [TestCase(0L, UploadResult.Unreachable)] [TestCase(-1L, UploadResult.Unreachable)] [TestCase(500L, UploadResult.Unreachable)] [TestCase(502L, UploadResult.Unreachable)]
        [TestCase(400L, UploadResult.Refused)] [TestCase(401L, UploadResult.Refused)] [TestCase(403L, UploadResult.Refused)] [TestCase(404L, UploadResult.Refused)]
        public void StatusToResult(long status, UploadResult expected) => Assert.That(UploadPlan.Classify(status), Is.EqualTo(expected));

        [Test]
        public void A429WaitsForRetryAfterAndTheOthersForTheNextRegularSlot()
        {
            Assert.That(UploadPlan.BlockedUntil(UploadResult.Slow, 1000 * S, 60, Tuning), Is.EqualTo(1060 * S));
            Assert.That(UploadPlan.BlockedUntil(UploadResult.Slow, 1000 * S, 99999, Tuning), Is.EqualTo(1000 * S + 3600 * S), "an hour at most");
            Assert.That(UploadPlan.BlockedUntil(UploadResult.Slow, 1000 * S, 0, Tuning), Is.EqualTo(1001 * S), "a second at least");
            foreach (var r in new[] { UploadResult.Full, UploadResult.Unreachable, UploadResult.Refused, UploadResult.TooBig })
                Assert.That(UploadPlan.BlockedUntil(r, 1000 * S, 5, Tuning), Is.EqualTo(1300 * S), r.ToString());
            Assert.That(UploadPlan.BlockedUntil(UploadResult.Stored, 1000 * S, 5, Tuning), Is.EqualTo(0));
        }

        [TestCase("60", 60)] [TestCase(" 5 ", 5)] [TestCase("0", 1)] [TestCase("86400", 3600)] [TestCase(null, 60)] [TestCase("", 60)] [TestCase("soon", 60)] [TestCase("-3", 60)] [TestCase("Wed, 21 Oct 2026 07:28:00 GMT", 60)]
        public void RetryAfterIsReadSafely(string header, int expected) => Assert.That(UploadPlan.ParseRetryAfter(header), Is.EqualTo(expected));

        [Test]
        public void TheWarningNamesTheStatusAndNothingElse()
        {
            Assert.That(UploadPlan.Warning(UploadResult.Slow, 429), Does.StartWith("cloud save refused: 429"));
            Assert.That(UploadPlan.Warning(UploadResult.Refused, 403), Is.EqualTo("cloud save refused: 403"));
            Assert.That(UploadPlan.Warning(UploadResult.Unreachable, 0), Is.EqualTo("cloud save failed: no answer"));
            Assert.That(UploadPlan.Warning(UploadResult.Full, 503), Does.StartWith("cloud save refused: 503"));
        }

        [Test]
        public void TheTuningRefusesWhatIsOutOfRange()
        {
            var files = GD.App.Sim.Tests.AppSimTests.RepoFiles();
            foreach (var bad in new[] { "\"url\": \"http://evil.example\"", "\"url\": \"https://x.example/\"", "\"url\": \"https://x.example/path\"", "\"uploadEverySeconds\": 5", "\"afterChangeSeconds\": -1", "\"timeoutSeconds\": 0", "\"timeoutSeconds\": 500" })
            {
                var key = bad.Substring(0, bad.IndexOf(':'));
                var text = System.Text.RegularExpressions.Regex.Replace(files["cloud"], key + @":\s*(""[^""]*""|-?\d+)", bad);
                files["cloud"] = text;
                Assert.That(GD.Data.DataSet.Check(files, GD.App.Sim.FeatureList.Topics()), Is.Not.Empty, bad);
                files = GD.App.Sim.Tests.AppSimTests.RepoFiles();
            }
            Assert.That(GD.Data.DataSet.Check(files, GD.App.Sim.FeatureList.Topics()), Is.Empty);
        }
    }
}
