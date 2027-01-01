using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using GD.Core.Sim;
using GD.Data;
using GD.Features.IceField.Sim;
using GD.Features.Jump.Sim;
using GD.Features.Mining.Sim;
using GD.Features.Sol.Sim;
using GD.Features.Trade.Sim;
using NUnit.Framework;

namespace GD.App.Sim.Tests
{
    /// <summary>The Narrows (data/systems.json, icefields.json, orefield.json, rocks.json, shops.json, sun.json): the first system after Sol is data and one feature, the ice field. It loads and builds from the real data,
    /// holds what the design decided (docs/decisions.md 2026-12-19: a red dwarf, two rocky planets and an ice giant with the Sunflower station, Copper and Cobalt, an ice ring, Earth traffic, two pilots, three lone Wakeful raiders and the kiter in the den),
    /// is reached by a jump from Sol and back, and leaves Sol exactly as it was.</summary>
    public class NarrowsTests
    {
        const string Id = "narrows";

        static DataSet Repo() => AppSimTests.RepoData();

        static Simulation Run(DataSet data, SaveData save, out int player, int ticks = 60)
        {
            var sim = NewGame.Create(1, data, out player, save, 0);
            sim.Step(ticks);
            return sim;
        }

        static List<int> Having<T>(Simulation sim, Store<T> store) where T : struct => Enumerable.Range(1, sim.World.NextId - 1).Where(store.Has).ToList();

        [Test]
        public void TheNarrowsIsADarkRedStarWithTwoRockyPlanetsAnIceGiantAndItsSunflowerStation()
        {
            var data = Repo();
            Assert.That(DataSet.Check(AppSimTests.RepoFiles(), FeatureList.Topics()), Is.Empty);
            var s = StarSystem.Find(data, Id);
            Assert.That((s.Name, s.Star, s.Zone, s.Stationless), Is.EqualTo(("The Narrows", "red dwarf", "frontier", false)));
            Assert.That(s.Bodies.Select(b => (b.Type, b.Name)), Is.EqualTo(new[] { ("rocky", "Cinder"), ("rocky", "Hearth"), ("gas", "Rime"), ("belt", "The Fringe") }));
            Assert.That(s.Stations.Select(t => (t.Name, t.Model, t.Body)), Is.EqualTo(new[] { ("Rime Station", "station_sunflower", "Rime") }));
            Assert.That(s.Backdrop.Single(b => b.Sun != null).Sun, Is.EqualTo("red-dwarf"));
            Assert.That(data.Get(SunLook.Topic()).Select(l => l.Id), Is.EqualTo(new[] { "white-hot", "red-dwarf", "orange-dwarf", "blue-giant", "orange-giant", "twin-gold", "red-giant", "shedding", "silk-star", "ice-dwarf", "pale-yellow", "brown-dwarf", "brown-ember", "last-ember", "ringed-orange", "pulsar", "ringed-yellow" }));
            Assert.That(Chart.Radius(data, s), Is.LessThan(Chart.Radius(data, StarSystem.Find(data, "sol"))), "narrower than Sol");
            Assert.That(s.CrossSeconds, Is.InRange(400f, 500f), "loop times stay near Sol's");
            var cast = s.Cast;
            Assert.That(cast.Count(c => c.Kind == CastKind.Traffic), Is.EqualTo(6), "Earth traffic");
            Assert.That(cast.Where(c => c.Kind == CastKind.Pilot).Select(c => c.Class), Is.EqualTo(new[] { "micro", "mili" }), "two friendly pilots");
            Assert.That(cast.Where(c => c.Kind == CastKind.Crew && c.HomeId == "raider-den").Select(c => (c.Class, c.FoeId)), Is.EqualTo(new[] { ("mili", "kiter") }), "the den holds a kiter");
            Assert.That(cast.Where(c => c.Kind == CastKind.Crew).All(c => c.Class == "mili"), "no Mining crew");
            Assert.That(s.Encounters.Select(e => (e.FoeId, e.Count)), Is.EqualTo(new[] { ("kiter", 2), ("bigs", 1) }), "two kiters and a hunter, alone");
            Assert.That(s.AllCast(), Has.Length.EqualTo(cast.Length + 3));
        }

        [Test]
        public void ItsOreIsCopperAndCobaltAndItsSunIsRed()
        {
            var data = Repo();
            var field = data.Get(OreField.Topic()).Single(o => o.System == Id);
            Assert.That(field.Ores, Is.EqualTo(new[] { "cobalt", "copper" }));
            Assert.That(data.Get(RockSpot.Topic()).Where(r => r.System == Id).Select(r => r.Ore).Distinct().OrderBy(o => o), Is.EqualTo(new[] { "cobalt", "copper" }));
            var red = data.Get(SunLook.Topic()).Single(l => l.Id == "red-dwarf");
            var white = data.Get(SunLook.Topic()).Single(l => l.Id == "white-hot");
            Assert.That(red.Exposure, Is.LessThan(white.Exposure), "dimmer");
            Assert.That(red.Size, Is.EqualTo(1f).Within(1e-4f));
        }

        [Test]
        public void AGameInTheNarrowsBuildsItsStationRocksCastAndIceRingAndNothingOfSol()
        {
            var data = Repo();
            var system = StarSystem.Find(data, Id);
            var sim = Run(data, new SaveData { System = Id, X = 0, Y = 0 }, out var player, 80);
            Assert.That(SolFeature.Of(sim).Id, Is.EqualTo(Id));
            var place = sim.World.Find<Place>().Get(player);
            Assert.That((place.Middle, place.Zone), Is.EqualTo((system.Middle, "frontier")));

            var stations = sim.World.Find<Station>();
            Assert.That(Having(sim, stations).Select(d => stations.Get(d).Name), Is.EqualTo(new[] { "Rime Station" }));

            var rocks = sim.World.Find<Rock>();
            var ids = Having(sim, rocks);
            Assert.That(ids, Has.Count.EqualTo(80));
            Assert.That(ids.Select(r => rocks.Get(r).Ore).Distinct().OrderBy(o => o), Is.EqualTo(new[] { "cobalt", "copper" }));

            var ice = IceFieldFeature.Of(sim);
            Assert.That(ice.Rings, Has.Count.EqualTo(1));
            var ring = ice.Rings[0];
            Assert.That(ring.Middle, Is.EqualTo(system.Middle), "the ring lies round the star");
            var station = system.Stations[0];
            var belt = data.Get(OreField.Topic()).Single(o => o.System == Id).BeltRadius;
            foreach (var r in ring.Rocks)
            {
                Assert.That((r.At - place.Middle).Length, Is.LessThan(place.Radius * 0.8f - 10f), "inside the jump ring");
                Assert.That((r.At - station.At).Length, Is.GreaterThan(belt + 10f), "the station and its starter belt are clear of ice");
                Assert.That((r.At - system.Start).Length, Is.GreaterThan(120f), "the start is clear of ice");
            }
            foreach (var spot in data.Get(RockSpot.Topic()).Where(r => r.System == Id)) Assert.That(ring.DistanceTo(spot.At), Is.GreaterThan(100f), "fixed ore rocks lie off the ice");

            var roster = sim.World.Find<Roster>();
            var rosterId = Having(sim, roster).Single();
            Assert.That(roster.Get(rosterId).Ship, Has.Length.EqualTo(system.Cast.Length + system.LoneCount));
            var pilots = sim.World.Find<Pilot>();
            foreach (var p in Having(sim, pilots).Where(sim.World.Bodies.Has))
                Assert.That((sim.World.Bodies.Get(p).Pos - system.Middle).Length, Is.LessThanOrEqualTo(place.Radius), "nobody is outside the circle");
        }

        [Test]
        public void TheRingLiesBetweenEveryJumpArrivalAndTheStationSoEveryWayInCrossesItOnce()
        {
            var data = Repo();
            var system = StarSystem.Find(data, Id);
            var ring = TheRing(data);
            var station = system.Stations[0].At;
            foreach (var gate in Travel.Gates(data, Id))
            {
                var arrival = system.Middle + JumpFeature.Direction(gate.Degrees) * (0.9f * Chart.Radius(data, system));
                Assert.That(ring.Touches(arrival), Is.False, "the jump does not land inside ice");
                var way = station - arrival;
                var ice = Enumerable.Range(0, 20001).Select(i => arrival + way * (i / 20000f)).Where(ring.Touches).ToList();
                Assert.That(ice, Is.Not.Empty, $"the straight way from the arrival of {gate.Target} to the station runs through ice");
                Assert.That((ice[^1] - ice[0]).Length, Is.LessThan(40f), "one short stretch");
            }
        }

        static IceRing TheRing(DataSet data) => data.Get(IceRing.Topic()).Single(l => l.System == Id);

        [TestCase("nano", 1f, 4f)]
        [TestCase("maxt", 2f, 7f)]
        public void CrossingTheRingCostsAShortSlowdownFromEverySide(string ship, float least, float most)
        {
            var files = AppSimTests.RepoFiles();
            files["icefields"] = "[]";
            DataSet with = Repo(), without = DataSet.Load(files, FeatureList.Topics());
            var lost = Enumerable.Range(0, 8).Select(k => (TripTicks(with, ship, k * 45) - TripTicks(without, ship, k * 45)) * Simulation.Dt).ToArray();
            TestContext.Out.WriteLine($"{ship}: {string.Join(" ", lost.Select(s => s.ToString("0.0")))} s, {lost.Average():0.0} on average");
            Assert.That(lost, Is.All.InRange(least, most), "seconds a straight crossing takes longer than without ice");
        }

        /// <summary>Ticks a ship with one standard engine in every engine slot needs to fly straight in over the ring, from 60 cells outside to 60 inside, at that angle (nothing else is in the way).</summary>
        static int TripTicks(DataSet data, string ship, double degrees)
        {
            Vec2 middle = StarSystem.Find(data, Id).Middle, way = JumpFeature.Direction(degrees), from = middle + way * 680f, goal = middle + way * 400f;
            var shape = data.Get(Ships.Topic()).First(c => c.Id == ship).Shape;
            var setup = new ShipSetup { Ship = ship };
            for (var e = 0; e < shape.Engines; e++) setup.Fitting.Add(new Placed("thruster", 1, shape.Inner + e));
            var save = new SaveData { System = Id, X = from.X, Y = from.Y, Level = 40, Flying = ship, Setups = { setup }, Stock = { new Stocked("thruster", 1, shape.Engines) } };
            save.Ships.Clear();
            save.Ships.Add(new OwnedShip { Id = ship, Hp = 100 });
            var sim = NewGame.Create(1, data, out var player, save, 0);
            sim.Step(3);
            sim.Send(new Command(Commands.MoveTo, player, goal));
            for (int i = 0; i < 30 * 120; i++)
            {
                sim.Step();
                if ((sim.World.Bodies.Get(player).Pos - middle).Length < 560f) return i;
            }
            return int.MaxValue;
        }

        [Test]
        public void SolIsBitForBitTheSameWithAndWithoutTheNarrowsInTheData()
        {
            var with = Run(Repo(), null, out _, 600);
            Assert.That(IceFieldFeature.Of(with).Rings, Is.Empty, "Sol has no ice");
            var files = AppSimTests.RepoFiles();
            files["systems"] = Regex.Replace(files["systems"], @",\s*\{\s*""id"": ""narrows""[\s\S]*\]\s*$", "\n]\n");
            foreach (var topic in new[] { "orefield", "rocks", "shops", "sun" })
                files[topic] = Regex.Replace(string.Join("\n", files[topic].Split('\n').Where(l => !l.Contains("narrows") && !l.Contains("Rime") && !l.Contains("red-dwarf"))), @",\s*\]", "\n]");
            files["icefields"] = "[]";
            Assert.That(DataSet.Check(files, FeatureList.Topics()), Is.Empty, "the data without the Narrows is valid too");
            Assert.That(files["systems"], Does.Not.Contain("narrows"));
            var without = Run(DataSet.Load(files, FeatureList.Topics()), null, out _, 600);
            Assert.That(with.Hash(), Is.EqualTo(without.Hash()));
        }

        [Test]
        public void EveryIceRingNamesASystemTheDataLays()
        {
            var data = Repo();
            var systems = data.Get(StarSystem.Topic()).Select(s => s.Id).ToList();
            Assert.That(data.Get(IceRing.Topic()).Select(l => l.System), Is.SubsetOf(systems));
            Assert.That(data.Get(IceRing.Topic()).Select(l => l.Id), Is.Unique);
            Assert.That(data.Get(IceRing.Topic()).Select(l => l.System), Does.Not.Contain("sol"), "Sol has no ice");
        }

        [Test]
        public void SolAndTheNarrowsHaveAnArcToEachOtherThatFaceOppositeWays()
        {
            var data = Repo();
            var toNarrows = Travel.Gates(data, "sol").Single(g => g.Target == Id);
            var toSol = Travel.Gates(data, Id).Single(g => g.Target == "sol");
            Assert.That(JumpFeature.Between(toNarrows.Degrees, toSol.Degrees + 180.0), Is.EqualTo(0).Within(1e-3));
            Assert.That(Travel.Uncharted(data, Id), Is.Empty, "the Narrows' other neighbour, the Fence, is built too");
            var toFence = Travel.Gates(data, Id).Single(g => g.Target == "fence");
            var fromFence = Travel.Gates(data, "fence").Single(g => g.Target == Id);
            Assert.That(JumpFeature.Between(toFence.Degrees, fromFence.Degrees + 180.0), Is.EqualTo(0).Within(1e-3));
        }
    }
}
