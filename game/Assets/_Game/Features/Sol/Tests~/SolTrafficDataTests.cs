using GD.App.Sim.Tests;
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
            Assert.That((t.LeaveReach, t.TripLegs, t.BackOff), Is.EqualTo((4f, 4f, 0.5f)));
        }
    }
}
