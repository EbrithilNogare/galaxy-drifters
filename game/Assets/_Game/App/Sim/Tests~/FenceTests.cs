using System;
using System.Collections.Generic;
using System.Linq;
using GD.Core.Sim;
using GD.Data;
using GD.Features.Jump.Sim;
using GD.Features.Mining.Sim;
using GD.Features.Sol.Sim;
using GD.Features.Trade.Sim;
using NUnit.Framework;

namespace GD.App.Sim.Tests
{
    /// <summary>The Fence (data/systems.json, orefield.json, rocks.json, shops.json; task system-fence): the border system too perfect to be natural, built from data alone. Its planets stand on exact rings (equal steps of distance, circles, quarter turns
    /// apart, periods from the same star), its moons at exact distances; it holds Copper and Titanium, Stile Station, the pirate den of six Wakeful, and jump arcs to the Narrows and the Drain.</summary>
    public class FenceTests
    {
        const string Id = "fence";

        static DataSet Repo() => AppSimTests.RepoData();

        static Simulation Run(DataSet data, out int player, int ticks = 60)
        {
            var sim = NewGame.Create(1, data, out player, new SaveData { System = Id, X = 0, Y = 0 }, 0);
            sim.Step(ticks);
            return sim;
        }

        static List<int> Having<T>(Simulation sim, Store<T> store) where T : struct => Enumerable.Range(1, sim.World.NextId - 1).Where(store.Has).ToList();

        [Test]
        public void TheFenceIsASunLikeStarWithFourPlanetsOnExactRingsAndABeltAndItsMoonsAreExactToo()
        {
            var data = Repo();
            Assert.That(DataSet.Check(AppSimTests.RepoFiles(), FeatureList.Topics()), Is.Empty);
            var s = StarSystem.Find(data, Id);
            Assert.That((s.Name, s.Zone, s.Stationless), Is.EqualTo(("The Fence", "frontier", false)));
            Assert.That(s.Backdrop.Single(b => b.Sun != null).Sun, Is.EqualTo("white-hot"), "a star like ours");
            var planets = s.Bodies.Where(b => b.Type != "belt").ToArray();
            Assert.That(planets.Select(b => b.Name), Is.EqualTo(new[] { "Picket", "Rail", "Stile", "Post" }));
            for (int i = 0; i < planets.Length; i++)
            {
                Assert.That(planets[i].Au, Is.EqualTo(0.15f * (i + 1)).Within(1e-5f), "equal steps outward");
                Assert.That(planets[i].E, Is.EqualTo(0f), "circles");
                Assert.That(planets[i].L0, Is.EqualTo(90f * i).Within(1e-4f), "a quarter turn apart");
                Assert.That(planets[i].Period, Is.EqualTo(365.25 * Math.Sqrt(Math.Pow(planets[i].Au, 3))).Within(0.01), "Kepler's third law for a star of one Sun");
            }
            Assert.That(s.Bodies.Single(b => b.Type == "belt").Au, Is.GreaterThan(planets.Last().Au), "the belt is outside the last ring");
            Assert.That(s.Stations.Select(t => (t.Name, t.Model, t.Body)), Is.EqualTo(new[] { ("Stile Station", "station_rings", "Stile") }));
            var moons = s.BackdropBodies.Where(b => b.Around == "Stile").OrderBy(b => b.Au).ToArray();
            Assert.That(moons.Select(m => m.Name), Is.EqualTo(new[] { "Nail", "Staple" }));
            Assert.That(moons[1].Au / moons[0].Au, Is.EqualTo(2f).Within(1e-4f), "exact distances");
            Assert.That(moons[1].Period / moons[0].Period, Is.EqualTo(Math.Pow(2, 1.5)).Within(0.01), "and Kepler's law again");
            Assert.That(s.CrossSeconds, Is.InRange(400f, 500f));
        }

        [Test]
        public void ItsOreIsCopperAndTitaniumItsShopSellsMarkOneAndTwoAndTheNarrowsHasAnArcToIt()
        {
            var data = Repo();
            var field = data.Get(OreField.Topic()).Single(o => o.System == Id);
            Assert.That(field.Ores, Is.EqualTo(new[] { "copper", "titanium" }));
            Assert.That(data.Get(RockSpot.Topic()).Where(r => r.System == Id).Select(r => r.Ore).Distinct().OrderBy(o => o), Is.EqualTo(new[] { "copper", "titanium" }));
            Assert.That(TradeFeature.ShopsAt(data, "Stile Station").Select(h => h.Mark), Is.EqualTo(new[] { 1, 2 }));
            Assert.That(Travel.Gates(data, "narrows").Select(g => g.Target), Is.EquivalentTo(new[] { "sol", Id }), "the Narrows now leads on to the Fence");
            Assert.That(Travel.Gates(data, Id).Select(g => g.Target), Is.EquivalentTo(new[] { "narrows", "drain" }), "and on to the Drain");
        }

        [Test]
        public void TheWakefulHaveADenOfSixAndTwoLoneRaidersAndNoLeaderYet()
        {
            var s = StarSystem.Find(Repo(), Id);
            Assert.That(s.Cast.Count(c => c.Kind == CastKind.Crew), Is.EqualTo(6), "the pirate den of the side mission");
            Assert.That(s.Cast.Where(c => c.Kind == CastKind.Crew).Select(c => c.HomeId).Distinct(), Is.EqualTo(new[] { "pirate-den" }));
            Assert.That(s.Encounters.Select(e => (e.FoeId, e.Count)), Is.EqualTo(new[] { ("mili", 2), ("kiter", 1) }));
            Assert.That(s.AllCast().Any(c => c.Class == "maxf" && c.Kind == CastKind.Crew), Is.False, "the leader and Oru wait for their lairs (card bosses-milky)");
        }

        [Test]
        public void AGameInTheFenceBuildsItsStationRocksAndCastAndTheWakefulStayCalmUntilShot()
        {
            var data = Repo();
            var system = StarSystem.Find(data, Id);
            var sim = Run(data, out var player, 80);
            Assert.That(SolFeature.Of(sim).Id, Is.EqualTo(Id));
            var place = sim.World.Find<Place>().Get(player);
            Assert.That((place.Middle, place.Zone, place.Hostile), Is.EqualTo((system.Middle, "frontier", false)));
            var stations = sim.World.Find<Station>();
            Assert.That(Having(sim, stations).Select(d => stations.Get(d).Name), Is.EqualTo(new[] { "Stile Station" }));
            var rocks = sim.World.Find<Rock>();
            Assert.That(Having(sim, rocks), Has.Count.EqualTo(60));
            var roster = sim.World.Find<Roster>();
            Assert.That(roster.Get(Having(sim, roster).Single()).Ship, Has.Length.EqualTo(system.Cast.Length + system.LoneCount));
            foreach (var p in Having(sim, sim.World.Find<Pilot>()).Where(sim.World.Bodies.Has))
                Assert.That((sim.World.Bodies.Get(p).Pos - system.Middle).Length, Is.LessThanOrEqualTo(place.Radius), "nobody is outside the circle");
        }
    }
}
