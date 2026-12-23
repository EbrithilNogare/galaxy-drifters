using System.Linq;
using GD.App.Sim.Tests;
using GD.Features.Missions.Sim;
using NUnit.Framework;

namespace GD.Features.Missions.Tests
{
    /// <summary>The history time line (data/eras.json) has a place for every main mission's line.</summary>
    public class HistoryTests
    {
        [Test]
        public void EveryMainMissionIsInOneEra()
        {
            var data = AppSimTests.RepoData();
            var placed = data.Get(Era.Topic()).SelectMany(e => e.Missions).ToList();
            Assert.That(placed, Is.Unique);
            Assert.That(placed, Is.EquivalentTo(data.Get(MainMission.Topic()).Select(m => m.Id)));
        }
    }
}
