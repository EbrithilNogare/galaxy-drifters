using System.Collections.Generic;
using System.Linq;
using GD.Core.Sim;
using GD.Data;
using GD.Features.Mining.Sim;
using GD.Features.Sol.Sim;
using NUnit.Framework;

namespace GD.App.Sim.Tests
{
    /// <summary>A second star system is data only (task system-recipe, docs/design/03-universe-zones.md → Hierarchy): a made-up system "testbed" (a smaller circle, one planet and its station, copper instead of iron, a cast of three)
    /// added to the game's data in memory, never to data/. A game started in it, by a save or by the start kit, builds that system and no other, and Sol's data and numbers stay as they were.</summary>
    public class SecondSystemTests
    {
        const string Id = "testbed";

        internal const string Entry = @"{
            ""id"": ""testbed"", ""name"": ""Testbed"", ""star"": ""red"", ""zone"": ""badlands"",
            ""bodies"": [ { ""name"": ""Vega b"", ""type"": ""rocky"", ""au"": 1.0, ""station"": ""disc"" } ],
            ""startX"": 0, ""startY"": 0, ""starX"": -100, ""starY"": 0, ""crossSeconds"": 400, ""orbitsTo"": 0.9,
            ""stations"": [ { ""name"": ""Vega Dock"", ""body"": ""Vega b"", ""model"": ""station_disc"", ""x"": 40, ""y"": 0, ""cells"": 30 } ],
            ""backdrop"": [ { ""id"": ""vega-b"", ""body"": ""Vega b"", ""model"": ""planet_rocky"", ""layer"": ""planets"", ""x"": 20, ""y"": 60, ""depth"": 150, ""size"": 8, ""tint"": ""#b0602c"", ""mute"": 0.3 } ],
            ""homes"": [ { ""id"": ""sector"", ""x"": 200, ""y"": 100, ""radius"": 80 }, { ""id"": ""pit"", ""x"": -150, ""y"": -200, ""radius"": 60 } ],
            ""cast"": [ { ""class"": ""micro"", ""kind"": ""traffic"", ""home"": ""Vega Dock"" }, { ""class"": ""mili"", ""kind"": ""pilot"", ""home"": ""sector"" }, { ""class"": ""midt"", ""kind"": ""crew"", ""home"": ""pit"" } ],
            ""trafficFrom"": 400
        }";

        internal const string Field = @"{ ""id"": ""testbed"", ""system"": ""testbed"", ""size"": 1, ""rimGap"": 30, ""count"": 20, ""beltRadius"": 150, ""beltShare"": 0.8, ""ores"": [""copper""], ""weights"": [1], ""richMin"": 1.0, ""richMax"": 1.5, ""respawnSeconds"": 20, ""clearStation"": 8, ""clearShip"": 14, ""rockGap"": 9 }";
        internal const string Rock1 = @"{ ""id"": ""testbed-1"", ""system"": ""testbed"", ""ore"": ""copper"", ""x"": 30, ""y"": 30, ""rich"": 1.0 }";

        static Dictionary<string, string> Files(bool startHere = false)
        {
            var files = AppSimTests.RepoFiles();
            files["systems"] = Append(files["systems"], Entry);
            files["orefield"] = Append(files["orefield"], Field);
            files["rocks"] = Append(files["rocks"], Rock1);
            if (startHere) files["start"] = files["start"].Replace("\"system\": \"sol\"", "\"system\": \"testbed\"");
            return files;
        }

        internal static string Append(string array, string entry)
        {
            var end = array.LastIndexOf(']');
            return array.Substring(0, end).TrimEnd() + ",\n" + entry + "\n]";
        }

        static DataSet Data(bool startHere = false) => DataSet.Load(Files(startHere), FeatureList.Topics());

        static Simulation Run(DataSet data, SaveData save, out int player, int ticks = 1000)
        {
            var sim = NewGame.Create(1, data, out player, save, 0);
            sim.Step(ticks);
            return sim;
        }

        [Test]
        public void ADataSetWithTheSecondSystemLoadsAndSolIsStillTheStart()
        {
            var data = Data();
            Assert.That(data.Get(StarSystem.Topic()).Select(s => s.Id), Is.EqualTo(new[] { "sol", "narrows", "sieve", "fence", "drain", "swallow", "kilns", "trikk", "burn", "wehla", "kett", "skarr", "ulwen", "senn", "leaving", "lohun", "uloh", "hollow", "tessar", "scar", "setik", "shallows", "greyfield", "breakers", "lastlight", Id }));
            Assert.That(SolFeature.Home(data).Id, Is.EqualTo("sol"));
            Assert.That(StarSystem.Find(data, Id).Stationless, Is.False);
        }

        [TestCase(false), TestCase(true)]
        public void AGameInTheSecondSystemBuildsThatSystemAndNoOther(bool byTheStartKit)
        {
            var data = Data(byTheStartKit);
            var system = StarSystem.Find(data, Id);
            var sol = StarSystem.Find(data, "sol");
            var sim = Run(data, byTheStartKit ? null : new SaveData { System = Id, X = 10, Y = 5 }, out var player);

            var place = sim.World.Find<Place>().Get(player);
            Assert.That((place.Middle, place.Zone), Is.EqualTo((system.Middle, "badlands")));
            Assert.That(place.Radius, Is.EqualTo(Chart.Radius(data, system)).And.LessThan(Chart.Radius(data, sol)), "its own circle, smaller than Sol's");
            Assert.That(SolFeature.Of(sim).Id, Is.EqualTo(Id));

            var stations = sim.World.Find<Station>();
            var docks = Enumerable.Range(1, sim.World.NextId - 1).Where(stations.Has).ToList();
            Assert.That(docks.Select(d => stations.Get(d).Name), Is.EqualTo(new[] { "Vega Dock" }), "its one station, not Earth Station");
            Assert.That(sim.World.Bodies.Get(docks[0]).Pos, Is.EqualTo(new Vec2(40f, 0f)));

            var rocks = sim.World.Find<Rock>();
            var ids = Enumerable.Range(1, sim.World.NextId - 1).Where(rocks.Has).ToList();
            Assert.That(ids, Has.Count.EqualTo(20), "the field's count, the fixed rock included");
            Assert.That(ids.Select(r => rocks.Get(r).Ore), Is.All.EqualTo("copper"), "its ore, never Sol's iron");
            Assert.That(ids.Select(r => (sim.World.Bodies.Get(r).Pos - system.Middle).Length), Is.All.LessThanOrEqualTo(place.Radius));
            Assert.That(ids.Any(r => sim.World.Bodies.Get(r).Pos == new Vec2(30f, 30f)), Is.True, "the fixed rock of rocks.json");

            var roster = sim.World.Find<Roster>();
            var rosterId = Enumerable.Range(1, sim.World.NextId - 1).Single(roster.Has);
            Assert.That(roster.Get(rosterId).Ship, Has.Length.EqualTo(3), "its cast of three, not Sol's 33");
            var pilots = sim.World.Find<Pilot>();
            var flying = Enumerable.Range(1, sim.World.NextId - 1).Where(pilots.Has).ToList();
            Assert.That(flying.Select(p => pilots.Get(p).Class).Distinct(), Is.All.AnyOf("micro", "mili", "midt"));
            foreach (var p in flying.Where(sim.World.Bodies.Has))
                Assert.That((sim.World.Bodies.Get(p).Pos - system.Middle).Length, Is.LessThanOrEqualTo(place.Radius), "nobody of the system is outside its circle");
        }

        [Test]
        public void ASaveInTheSecondSystemKeepsItsPositionAndSavesTheSystem()
        {
            var data = Data();
            var sim = Run(data, new SaveData { System = Id, X = 10, Y = 5 }, out var player, 1);
            Assert.That(sim.World.Bodies.Get(player).Pos.X, Is.EqualTo(10f).Within(1f));
            var saved = GameSave.Capture(sim, player, null, 0);
            Assert.That(saved.System, Is.EqualTo(Id));
            Assert.That(Save.Read(Save.Write(saved, GameSave.Rules(data)), GameSave.Rules(data)).System, Is.EqualTo(Id));
        }

        [Test]
        public void ASaveOfASystemTheDataLacksStartsInTheStartSystemAtItsStartPoint()
        {
            var data = Data();
            var sim = Run(data, new SaveData { System = "vega", X = 10, Y = 5 }, out var player, 1);
            Assert.That(SolFeature.Of(sim).Id, Is.EqualTo("sol"));
            Assert.That(sim.World.Bodies.Get(player).Pos, Is.EqualTo(SolFeature.Home(data).Start));
        }

        [Test]
        public void SolIsTheSameWithOrWithoutTheSecondSystemInTheData()
        {
            var plain = Run(AppSimTests.RepoData(), null, out _);
            var both = Run(Data(), null, out _);
            Assert.That(both.Hash(), Is.EqualTo(plain.Hash()), "Sol's world does not know the other system's entry");
            var other = Run(Data(), new SaveData { System = Id }, out _);
            Assert.That(other.Hash(), Is.Not.EqualTo(plain.Hash()));
        }

        [Test]
        public void TheStartKitNamesASystemAndLoadsWithoutTheFeatureThatLaysSystemsOut()
        {
            var sol = SolFeature.Topics().Select(t => t.Name).ToList();
            var files = AppSimTests.RepoFiles();
            Assert.That(files["start"], Does.Contain("\"system\": \"sol\""));
            foreach (var name in sol) files.Remove(name);
            var topics = FeatureList.Topics().Where(t => !sol.Contains(t.Name)).ToArray();
            var problems = DataSet.Check(files, topics);
            Assert.That(problems, Has.None.Contains("start.json").And.None.Contains("systems"), "Core's start kit names a system id; only the feature that builds the Sim checks it");
            var rest = problems.Where(p => !p.Contains("zones \"")).ToList();   // other features' own links to Sol's zones (galaxies.json), not the start kit's
            Assert.That(rest, Is.Empty);
        }

        // --- a system without a station is on purpose

        const string StationLine = "\"stations\": [ { \"name\": \"Vega Dock\", \"body\": \"Vega b\", \"model\": \"station_disc\", \"x\": 40, \"y\": 0, \"cells\": 30 } ],";
        const string TrafficShip = "{ \"class\": \"micro\", \"kind\": \"traffic\", \"home\": \"Vega Dock\" }, ";

        static Dictionary<string, string> With(string entry)
        {
            var files = AppSimTests.RepoFiles();
            files["systems"] = Append(files["systems"], entry);
            return files;
        }

        [Test]
        public void ASystemWithoutAStationMustSayItIsStationless()
        {
            Assert.That(Entry, Does.Contain(StationLine));
            var files = With(Entry.Replace(StationLine, "\"stations\": [],").Replace(TrafficShip, ""));
            Assert.That(DataSet.Check(files, FeatureList.Topics()), Has.Some.Contains("stationless"));
        }

        [Test]
        public void AStationlessSystemIsAllowedWhenMarkedAndHasNoTraffic()
        {
            var hole = Entry.Replace(StationLine, "\"stations\": [], \"stationless\": true,").Replace(TrafficShip, "");
            var files = With(hole);
            files["orefield"] = Append(files["orefield"], Field);
            Assert.That(DataSet.Check(files, FeatureList.Topics()), Is.Empty);
            var sim = Run(DataSet.Load(files, FeatureList.Topics()), new SaveData { System = Id }, out _, 300);
            Assert.That(Enumerable.Range(1, sim.World.NextId - 1).Count(sim.World.Find<Station>().Has), Is.EqualTo(0));

            var docking = With(hole.Replace("\"cast\": [ ", "\"cast\": [ " + TrafficShip));
            Assert.That(DataSet.Check(docking, FeatureList.Topics()), Has.Some.Contains("stationless"), "traffic docks at a station");
        }

        // --- every system's other data names a system that exists

        [Test]
        public void EverySystemNamedByTheOreFieldsAndTheFixedRocksIsOneTheDataLays()
        {
            var data = AppSimTests.RepoData();
            var systems = data.Get(StarSystem.Topic()).Select(s => s.Id).ToList();
            Assert.That(data.Get(OreField.Topic()).Select(o => o.System), Is.SubsetOf(systems), "orefield.json");
            Assert.That(data.Get(RockSpot.Topic()).Select(r => r.System).Distinct(), Is.SubsetOf(systems), "rocks.json");
            Assert.That(data.Get(OreField.Topic()).Select(o => o.System), Is.Unique, "one ore field per system");
        }
    }
}
