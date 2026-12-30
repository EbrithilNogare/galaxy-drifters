using System.Linq;
using GD.App.Sim;
using GD.App.Sim.Tests;
using GD.Core.Sim;
using GD.Data;
using GD.Features.Missions.Sim;
using NUnit.Framework;

namespace GD.Features.Missions.Tests
{
    /// <summary>The third main mission, "Copper from the Narrows" (data/missions.json): a collect mission whose resource is found in another system (its "place"), handed in at Earth Station like Night shift.</summary>
    public class CopperTests
    {
        static readonly DataSet Data = AppSimTests.RepoData();
        static readonly MainMission Mission = Data.Get(MainMission.Topic()).Single(m => m.Id == "copper");

        [Test]
        public void CopperIsTheThirdMissionACollectOfTwoHundredWithItsPlaceInTheNarrows()
        {
            Assert.That(Data.Get(MainMission.Topic()).Select(m => m.Id).Take(3), Is.EqualTo(new[] { "night-shift", "past-mars", "copper" }));
            Assert.That((Mission.Kind, Mission.Resource, Mission.N, Mission.Station), Is.EqualTo(("collect", "copper", 200, "Earth Station")));
            Assert.That((Mission.PlaceSystem, Mission.PlaceWhere), Is.EqualTo(("narrows", "The Narrows")));
            Assert.That(Mission.Lode, Is.GreaterThan(0));
            Assert.That(Data.Get(MainMission.Topic()).Where(m => m.Id != "copper" && m.Id != "to-keep-the-relay" && m.Id != "glass-hums" && !m.Counts).All(m => m.PlaceSystem == null), "no other mission but these and one that counts by itself names a place");
        }
    }
}
