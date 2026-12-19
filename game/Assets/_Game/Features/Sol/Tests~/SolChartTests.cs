using System;
using System.Linq;
using GD.App.Sim;
using GD.App.Sim.Tests;
using GD.Core.Sim;
using GD.Data;
using GD.Features.Sol.Sim;
using NUnit.Framework;

namespace GD.Features.Sol.Tests
{
    /// <summary>The system as one circle (decisions 2026-12-15): its size from the slowest ship, everything of Sol inside it, and the chart of its planets the Map draws.</summary>
    public class SolChartTests
    {
        static DataSet Repo() => AppSimTests.RepoData();

        [Test]
        public void TheSlowestShipCrossesTheSystemInAboutEightMinutes()
        {
            var data = Repo();
            var sol = SolFeature.Home(data);
            var radius = Chart.Radius(data, sol);
            var maxt = Ships.Find(data, "maxt");
            var speeds = new ShipSpeeds(data);
            Assert.That(data.Get(Ships.Topic()).Min(s => speeds.Pixels(s.Id)), Is.EqualTo(speeds.Pixels(maxt.Id)), "the Max Transporter is the slowest class");
            Assert.That(speeds.Pixels(maxt.Id), Is.EqualTo(80f), "6 engines of 640 thrust ÷ a mass of 48 = 80 Full HD pixels a second");
            Assert.That(radius, Is.EqualTo(975f), "4 cells a second × 487.5 s = 1950 cells across: the world kept its size when speed came only from engines (decisions 2026-12-19)");
            var fastest = data.Get(Ships.Topic()).Max(s => speeds.Cells(s.Id));
            Assert.That(2 * radius / fastest, Is.EqualTo(138.63f).Within(0.01f), "the Max Speed (about 14.1 cells a second) crosses it in about 139 s");
        }

        [Test]
        public void EverythingOfSolLiesInsideItsCircle()
        {
            var data = Repo();
            var sol = SolFeature.Home(data);
            var radius = Chart.Radius(data, sol);
            float From(Vec2 p) => (p - sol.Middle).Length;
            Assert.That(From(sol.Start), Is.LessThan(radius - 50f), "the start");
            Assert.That(From(sol.Stations[0].At) + sol.Stations[0].Cells / 2f, Is.LessThan(radius - 30f), "the whole station");
            foreach (var h in sol.Homes) Assert.That(From(h.At) + h.Radius, Is.LessThan(radius - 10f), $"the home {h.Id} of the cast");
            Assert.That(From(sol.Stations[0].At) + sol.TrafficFrom, Is.LessThanOrEqualTo(radius - 10f), "where the traffic comes in and leaves, round the station");
        }

        [Test]
        public void ANewGamePutsThePlayerInsideTheCircleAndTellsCore()
        {
            var sim = NewGame.Create(1, Repo(), out var player);
            var place = sim.World.Find<Place>().Get(player);
            Assert.That((place.Middle, place.Radius), Is.EqualTo((new Vec2(-221, 21), 975f)));
            Assert.That(place.Inside(new Vec2(2000, 21)), Is.EqualTo(new Vec2(754, 21)), "a point outside goes to the rim");
            Assert.That(place.Inside(new Vec2(0, 0)), Is.EqualTo(new Vec2(0, 0)));
        }

        [Test]
        public void AnOldSaveOutsideTheRimStartsOnTheRim()
        {
            var sim = NewGame.Create(1, Repo(), out var player, new SaveData { X = 1000, Y = 1000 }, 0);
            var at = sim.World.Bodies.Get(player).Pos;
            var place = sim.World.Find<Place>().Get(player);
            Assert.That((at - place.Middle).Length, Is.EqualTo(975f).Within(0.01f), "a save from before the rim (decisions 2026-12-15) is moved onto it");
            Assert.That(at.X, Is.GreaterThan(place.Middle.X)); Assert.That(at.Y, Is.GreaterThan(place.Middle.Y), "toward where it was");
            sim.Step(30);
            Assert.That((sim.World.Bodies.Get(player).Pos - place.Middle).Length, Is.LessThanOrEqualTo(975.01f));
            var inside = NewGame.Create(1, Repo(), out var p2, new SaveData { X = 40, Y = -20 }, 0);
            Assert.That(inside.World.Bodies.Get(p2).Pos, Is.EqualTo(new Vec2(40, -20)), "a save inside keeps its place");
        }

        [TestCase(0L)]
        [TestCase(1781000000L)]
        public void TheChartPutsEarthUnderItsStationAndTheOuterOrbitNearTheRim(long unix)
        {
            var data = Repo();
            var sol = SolFeature.Home(data);
            var radius = Chart.Radius(data, sol);
            var bodies = Chart.Bodies(sol, radius, Sky.Days(unix));
            Vec2 At(ChartBody b) => sol.Middle + new Vec2(MathF.Cos(b.Angle), MathF.Sin(b.Angle)) * b.Orbit;
            var earth = bodies.Single(b => b.Station);
            Assert.That(earth.Body.Name, Is.EqualTo("Earth"));
            Assert.That((At(earth) - sol.Stations[0].At).Length, Is.LessThan(0.01f), "Earth Station is above Earth");
            Assert.That(bodies.Max(b => b.Orbit), Is.EqualTo(0.9f * radius).Within(0.01f), "Saturn at orbitsTo of the radius");
            for (var i = 1; i < bodies.Length; i++) Assert.That(bodies[i].Orbit, Is.GreaterThan(bodies[i - 1].Orbit), "farther out, farther from the star");
            Assert.That(float.IsNaN(bodies.Single(b => b.Body.Type == "belt").Angle), "the belt is a ring");
        }

        [Test]
        public void TheChartKeepsTheRealAnglesBetweenThePlanets()
        {
            var data = Repo();
            var sol = SolFeature.Home(data);
            var days = Sky.Days(1781000000L);
            var bodies = Chart.Bodies(sol, Chart.Radius(data, sol), days);
            var earth = bodies.Single(b => b.Body.Name == "Earth"); var mars = bodies.Single(b => b.Body.Name == "Mars");
            var real = Sky.Longitude(mars.Body, days) - Sky.Longitude(earth.Body, days);
            Assert.That(Math.Cos(mars.Angle - earth.Angle), Is.EqualTo(Math.Cos(real)).Within(1e-4), "the chart only turns the sky, it keeps where each planet is");
        }

        [TestCase("\"crossSeconds\": 487.5", "\"crossSeconds\": 5", "crossSeconds")]
        [TestCase("\"orbitsTo\": 0.9", "\"orbitsTo\": 2", "orbitsTo")]
        public void TheCircleDataRefusesWhatIsOutOfRange(string from, string to, string saysSo)
        {
            var files = AppSimTests.RepoFiles();
            Assert.That(files["systems"], Does.Contain(from));
            files["systems"] = files["systems"].Replace(from, to);
            Assert.That(DataSet.Check(files, FeatureList.Topics()), Has.Some.Contains(saysSo));
        }
    }
}
