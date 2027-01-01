using GD.App.Sim;
using GD.App.Sim.Tests;
using GD.Data;
using GD.Features.Sol.Sim;
using NUnit.Framework;

namespace GD.Features.Sol.Tests
{
    /// <summary>How the traffic docks, comes in and leaves, and how a follower backs off, are data (data/pilotflight.json, task data-audit), with the numbers the code had.</summary>
    public class SolTrafficDataTests
    {
        [Test]
        public void TheTrafficsOwnNumbersAreInTheData()
        {
            PilotTuning t = null;
            foreach (var e in AppSimTests.RepoData().Get(PilotTuning.Topic())) if (e.Id == PilotTuning.Default) t = e;
            Assert.That(t, Is.Not.Null);
            Assert.That((t.DockShare, t.OnTheWay, t.ComeInFrom, t.ComeInSpan), Is.EqualTo((0.12f, 0.5f, 0.15f, 0.75f)));
            Assert.That((t.LeaveReach, t.TripLegs, t.BackOff), Is.EqualTo((4f, 4f, 0.25f)));
        }

        /// <summary>Each number alone is in its range; together they would let a ship come in past the end of its way.</summary>
        [Test]
        public void ComingInMayNotReachPastTheWholeWay()
        {
            var files = AppSimTests.RepoFiles();
            var text = files["pilotflight"];
            Assert.That(text, Does.Contain("\"comeInSpan\": 0.75"));
            files["pilotflight"] = text.Replace("\"comeInSpan\": 0.75", "\"comeInSpan\": 0.9");
            Assert.That(() => DataSet.Load(files, FeatureList.Topics()), Throws.TypeOf<DataException>().With.Message.Contains("comeInSpan"));
        }
    }
}
