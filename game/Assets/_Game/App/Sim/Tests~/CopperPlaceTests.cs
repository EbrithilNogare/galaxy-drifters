using System.Linq;
using GD.Data;
using GD.Features.Map.Sim;
using GD.Features.Mining.Sim;
using GD.Features.Missions.Sim;
using NUnit.Framework;

namespace GD.App.Sim.Tests
{
    /// <summary>The place a collect mission names (data/missions.json "place") is a system of the star map and has the ore.</summary>
    public class CopperPlaceTests
    {
        [Test]
        public void EveryPlaceOfAMissionIsAStarOfTheMapAndItsOreFieldHasTheResource()
        {
            var data = AppSimTests.RepoData();
            var placed = data.Get(MainMission.Topic()).Where(m => m.PlaceSystem != null && m.Resource != null).ToList();
            Assert.That(placed, Is.Not.Empty);
            foreach (var m in placed)
            {
                Assert.That(data.Get(StarNode.Topic()).Any(n => n.Id == m.PlaceSystem), m.Id + ": the star map has " + m.PlaceSystem);
                Assert.That(data.Get(OreField.Topic()).Any(f => f.System == m.PlaceSystem && f.Ores.Contains(m.Resource)), m.Id + ": the ore field of " + m.PlaceSystem + " has " + m.Resource);
            }
        }

        [Test]
        public void ThePlaceOfAHuntIsAStarOfTheMap()
        {
            var data = AppSimTests.RepoData();
            var hunts = data.Get(MainMission.Topic()).Where(m => m.Hunts).ToList();
            Assert.That(hunts, Is.Not.Empty);
            foreach (var m in hunts) Assert.That(data.Get(StarNode.Topic()).Any(n => n.Id == m.PlaceSystem), m.Id + ": the star map has " + m.PlaceSystem);
        }

        [Test]
        public void TheImpossibleStarsPlaceHoldsTheStarOfTheFence()
        {
            var data = AppSimTests.RepoData();
            var m = data.Get(MainMission.Topic()).Single(x => x.Id == "impossible-star");
            var fence = GD.Features.Sol.Sim.StarSystem.Find(data, m.Goal.SystemId);
            Assert.That((m.Goal.At - fence.Middle).Length, Is.LessThan(m.Goal.Radius), "the place holds the star: fly there and look");
        }
    }
}
