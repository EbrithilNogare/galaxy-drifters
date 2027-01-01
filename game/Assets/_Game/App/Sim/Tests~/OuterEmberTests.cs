using System.Linq;
using GD.Core.Sim;
using GD.Data;
using GD.Features.Mining.Sim;
using GD.Features.Sol.Sim;
using GD.Features.Webs.Sim;
using NUnit.Framework;

namespace GD.App.Sim.Tests
{
    /// <summary>The four outer systems of the Ember Reach (docs/design/03-universe-zones.md → Kett, Skarr, Ulwen, Senn): each without a station, each with what is only there.</summary>
    public class OuterEmberTests
    {
        static readonly DataSet Data = AppSimTests.RepoData();
        static StarSystem Of(string id) => StarSystem.Find(Data, id);

        [TestCase("kett", "badlands", "krett")]
        [TestCase("skarr", "badlands", "krett")]
        [TestCase("ulwen", "frontier", "wenna")]
        [TestCase("senn", "frontier", "wenna")]
        public void TheySitInTheirRacesHandsAndLetYouArriveInPeace(string id, string zone, string race)
        {
            var s = Of(id);
            Assert.That((s.Zone, s.Stations.Count()), Is.EqualTo((zone, 0)));
            Assert.That(s.Cast.Select(c => c.Foe), Is.All.StartsWith(race));
            foreach (var h in s.Homes) Assert.That((h.At - s.Start).Length - h.Radius, Is.GreaterThan(60f), h.Id + " is out of sight of the arrival");
            Assert.That(Travel.Gates(Data, id), Is.Not.Empty);
            var sim = NewGame.Create(1, Data, out var player, new SaveData { System = id, X = s.Start.X, Y = s.Start.Y, Level = 25, Xp = 90000 }, 0);
            sim.Step(20 * Simulation.TickRate);
            Assert.That(Enumerable.Range(1, sim.World.NextId - 1).Any(n => sim.World.Npcs.Has(n) && sim.World.Npcs.Get(n).Follow == player), Is.False, "nobody hunts a ship that only arrived");
        }

        [Test]
        public void TheWayRunsOutAtSkarrAndSenn()
        {
            Assert.That(Travel.Gates(Data, "skarr").Select(g => g.Target), Is.EqualTo(new[] { "kett" }));
            Assert.That(Travel.Gates(Data, "senn").Select(g => g.Target), Is.EqualTo(new[] { "ulwen" }));
        }

        [Test]
        public void KettHasTheMostPacksAndUlwenAWebRoundEveryNest()
        {
            Assert.That(Of("kett").Cast.GroupBy(c => c.HomeId).Count(), Is.EqualTo(10));
            var webs = Data.Get(Web.Topic()).Where(w => w.System == "ulwen").ToList();
            var nests = Data.Get(RockSpot.Topic()).Where(r => r.System == "ulwen").ToList();
            Assert.That((webs.Count, nests.Count), Is.EqualTo((7, 21)));
            foreach (var r in nests) Assert.That((r.Ore, webs.Count(w => w.Holds(r.At))), Is.EqualTo(("cryonite", 1)), r.Id);
        }
    }
}
