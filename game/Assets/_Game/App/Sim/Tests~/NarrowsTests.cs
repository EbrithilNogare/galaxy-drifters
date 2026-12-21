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
    /// holds what the design decided (docs/decisions.md 2026-12-19: a red dwarf, two rocky planets and an ice giant with the Wheel station, Copper and Cobalt, an ice lane, Earth traffic, two pilots, three lone Wakeful raiders and the kiter in the den),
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
        public void TheNarrowsIsADarkRedStarWithTwoRockyPlanetsAnIceGiantAndItsWheelStation()
        {
            var data = Repo();
            Assert.That(DataSet.Check(AppSimTests.RepoFiles(), FeatureList.Topics()), Is.Empty);
            var s = StarSystem.Find(data, Id);
            Assert.That((s.Name, s.Star, s.Zone, s.Stationless), Is.EqualTo(("The Narrows", "red dwarf", "frontier", false)));
            Assert.That(s.Bodies.Select(b => (b.Type, b.Name)), Is.EqualTo(new[] { ("rocky", "Cinder"), ("rocky", "Hearth"), ("gas", "Rime"), ("belt", "The Fringe") }));
            Assert.That(s.Stations.Select(t => (t.Name, t.Model, t.Body)), Is.EqualTo(new[] { ("Rime Station", "station_wheel", "Rime") }));
            Assert.That(s.Backdrop.Single(b => b.Sun != null).Sun, Is.EqualTo("red-dwarf"));
            Assert.That(data.Get(SunLook.Topic()).Select(l => l.Id), Is.EqualTo(new[] { "white-hot", "red-dwarf", "orange-dwarf", "blue-giant" }));
            Assert.That(Chart.Radius(data, s), Is.LessThan(Chart.Radius(data, StarSystem.Find(data, "sol"))), "narrower than Sol");
            Assert.That(s.CrossSeconds, Is.InRange(400f, 500f), "loop times stay near Sol's");
            var cast = s.Cast;
            Assert.That(cast.Count(c => c.Kind == CastKind.Traffic), Is.EqualTo(6), "Earth traffic");
            Assert.That(cast.Where(c => c.Kind == CastKind.Pilot).Select(c => c.Class), Is.EqualTo(new[] { "micro", "mili" }), "two friendly pilots");
            Assert.That(cast.Where(c => c.Kind == CastKind.Crew).Select(c => (c.Class, c.FoeId)), Is.EqualTo(new[] { ("mili", "kiter") }), "the den holds a kiter, no Mining crew");
            Assert.That(s.Encounters.Select(e => (e.FoeId, e.Count)), Is.EqualTo(new[] { ("kiter", 2), ("bigs", 1) }), "two kiters and a hunter, alone");
            Assert.That(s.AllCast(), Has.Length.EqualTo(cast.Length + 3));
        }

        [Test]
        public void ItsOreIsCopperAndCobaltItsShopSellsMarkOneAndTwoLikeEarthsAndItsSunIsRed()
        {
            var data = Repo();
            var field = data.Get(OreField.Topic()).Single(o => o.System == Id);
            Assert.That(field.Ores, Is.EqualTo(new[] { "cobalt", "copper" }));
            Assert.That(data.Get(RockSpot.Topic()).Where(r => r.System == Id).Select(r => r.Ore).Distinct().OrderBy(o => o), Is.EqualTo(new[] { "cobalt", "copper" }));
            var here = TradeFeature.ShopsAt(data, "Rime Station");
            var earth = TradeFeature.ShopsAt(data, "Earth Station");
            Assert.That(here.Select(h => h.Mark), Is.EqualTo(new[] { 1, 2 }), "Mark 1 and 2, no Mark 3");
            Assert.That(here.Select(h => h.Modules), Is.EqualTo(earth.Take(2).Select(h => h.Modules)), "Earth's lists at those marks");
            var red = data.Get(SunLook.Topic()).Single(l => l.Id == "red-dwarf");
            var white = data.Get(SunLook.Topic()).Single(l => l.Id == "white-hot");
            Assert.That(red.Exposure, Is.LessThan(white.Exposure), "dimmer");
            Assert.That(red.Size, Is.EqualTo(1f).Within(1e-4f));
        }

        [Test]
        public void AGameInTheNarrowsBuildsItsStationRocksCastAndIceLaneAndNothingOfSol()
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
            Assert.That(ice.Lanes, Has.Count.EqualTo(1));
            var lane = ice.Lanes[0];
            var station = system.Stations[0];
            Assert.That(lane.Rocks, Has.Length.GreaterThan(100));
            foreach (var r in lane.Rocks)
            {
                Assert.That((r.At - place.Middle).Length, Is.LessThan(place.Radius - 50f), "inside the system, away from the rim");
                Assert.That((r.At - station.At).Length, Is.GreaterThan(station.Cells / 2f + 30f), "the station and its starter belt are clear of ice");
                Assert.That((r.At - system.Start).Length, Is.GreaterThan(120f), "the start is clear of ice");
            }
            foreach (var spot in data.Get(RockSpot.Topic()).Where(r => r.System == Id)) Assert.That(lane.DistanceTo(spot.At), Is.GreaterThan(lane.Width), "fixed ore rocks lie off the ice");

            var roster = sim.World.Find<Roster>();
            var rosterId = Having(sim, roster).Single();
            Assert.That(roster.Get(rosterId).Ship, Has.Length.EqualTo(system.Cast.Length + system.LoneCount));
            var pilots = sim.World.Find<Pilot>();
            foreach (var p in Having(sim, pilots).Where(sim.World.Bodies.Has))
                Assert.That((sim.World.Bodies.Get(p).Pos - system.Middle).Length, Is.LessThanOrEqualTo(place.Radius), "nobody is outside the circle");
        }

        [Test]
        public void TheLaneLiesBetweenTheJumpArrivalAndTheStationSoTheWayInCrossesIt()
        {
            var data = Repo();
            var system = StarSystem.Find(data, Id);
            var lane = TheLane(data);
            var back = Travel.Gates(data, Id).Single(g => g.Target == "sol");
            var arrival = system.Middle + JumpFeature.Direction(back.Degrees) * (0.9f * Chart.Radius(data, system));
            var station = system.Stations[0].At;
            Assert.That(lane.Touches(arrival), Is.False, "the jump does not land inside ice");
            var crossings = 0;
            for (int i = 0; i <= 2000; i++)
            {
                var p = arrival + (station - arrival) * (i / 2000f);
                if (lane.Touches(p)) crossings++;
            }
            Assert.That(crossings, Is.GreaterThan(10), "the straight way from the arrival to the station runs through ice");
        }

        static IceLane TheLane(DataSet data) => data.Get(IceLane.Topic()).Single(l => l.System == Id);

        [Test]
        public void CrossingTheLaneTakesLongerThanTheSameTripWithoutIce()
        {
            var withIce = TripTicks(Repo());
            var files = AppSimTests.RepoFiles();
            files["icefields"] = "[]";
            var without = TripTicks(DataSet.Load(files, FeatureList.Topics()));
            Assert.That(withIce, Is.GreaterThan(without + 60), "the lane costs the Nano more than two seconds");
            Assert.That(withIce, Is.LessThan(without + 30 * 40), "but it is a nuisance, not a wall");
        }

        /// <summary>Ticks a Nano needs to fly from west of the lane to east of it (nothing else is in the way).</summary>
        static int TripTicks(DataSet data)
        {
            var sim = NewGame.Create(1, data, out var player, new SaveData { System = Id, X = -330, Y = 0 }, 0);
            sim.Step(3);
            var shape = data.Get(Ships.Topic()).First(c => c.Id == "nano").Shape;   // a save with no setup flies with no engine: one standard engine in every engine slot
            Locker.Of(sim.World, player).Items.Add("thruster", 1, shape.Engines);
            for (var e = 0; e < shape.Engines; e++) sim.Send(new Command("fit.place:thruster:1", player, new Vec2(shape.Inner + e, 0)));
            sim.Step(2);
            var goal = new Vec2(-40f, 0f);
            sim.Send(new Command(Commands.MoveTo, player, goal));
            for (int i = 0; i < 30 * 120; i++)
            {
                sim.Step();
                if ((sim.World.Bodies.Get(player).Pos - goal).Length < 8f) return i;
            }
            return int.MaxValue;
        }

        [Test]
        public void SolIsBitForBitTheSameWithAndWithoutTheNarrowsInTheData()
        {
            var with = Run(Repo(), null, out _, 600);
            Assert.That(IceFieldFeature.Of(with).Lanes, Is.Empty, "Sol has no ice");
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
        public void EveryIceLaneNamesASystemTheDataLays()
        {
            var data = Repo();
            var systems = data.Get(StarSystem.Topic()).Select(s => s.Id).ToList();
            Assert.That(data.Get(IceLane.Topic()).Select(l => l.System), Is.SubsetOf(systems));
            Assert.That(data.Get(IceLane.Topic()).Select(l => l.Id), Is.Unique);
            Assert.That(data.Get(IceLane.Topic()).Select(l => l.System), Does.Not.Contain("sol"), "Sol has no ice");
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
