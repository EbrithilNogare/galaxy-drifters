using System.Collections.Generic;
using System.Linq;
using GD.Core.Sim;
using GD.Data;
using GD.Features.Books.Sim;
using GD.Features.Map.Sim;
using GD.Features.Paints.Sim;
using GD.Features.Sol.Sim;
using NUnit.Framework;

namespace GD.App.Sim.Tests
{
    /// <summary>The Moss paint (docs/design/01-ship.md → Paints): sold at every station of Ember Reach that trades with you, nowhere else.</summary>
    public class MossTests
    {
        static readonly DataSet Data = AppSimTests.RepoData();
        const string Elsewhere = "Only in Ember Reach.";

        static IEnumerable<(string System, SystemStation Station)> Stations(bool ember)
        {
            var there = new HashSet<string>(Data.Get(StarNode.Topic()).Where(n => n.Galaxy == "ember").Select(n => n.Id));
            return Data.Get(StarSystem.Topic()).Where(s => there.Contains(s.Id) == ember).SelectMany(s => s.Stations.Select(d => (s.Id, d)));
        }

        /// <summary>Buys Moss over the station with the lode for it (speaking every language unless told not to): the refusal, or null.</summary>
        static string Buy(string system, SystemStation station, bool speaks = true)
        {
            var save = new SaveData { System = system, X = station.At.X, Y = station.At.Y, Lode = 100000 };
            if (speaks) foreach (var race in Data.Get(BookRace.Topic())) save.Lab.Done.Add(race.Id);
            var sim = NewGame.Create(1, Data, out var player, save, 0);
            sim.Step(3);
            sim.Send(new Command(PaintsFeature.BuyOf("green"), player));
            sim.Step(2);
            var why = sim.World.Find<Wardrobe>().Get(player).Message;
            Assert.That(PaintsFeature.Owns(Data, sim.World, player, "green"), Is.EqualTo(why == null), station.Name);
            return why;
        }

        [Test]
        public void EveryStationOfEmberReachSellsItOnceItTradesWithYou()
        {
            var all = Stations(true).ToArray();
            Assert.That(all.Length, Is.GreaterThan(1));
            foreach (var (system, station) in all)
            {
                Assert.That(station.Opens, Is.Null, station.Name + ": a shut harbour would need its technology here");
                Assert.That(Buy(system, station), Is.Null, station.Name);
                if (station.Race != null) Assert.That(Buy(system, station, false), Is.EqualTo("They speak only " + Speech.NameOf(station.Race) + "."), station.Name);
            }
        }

        [Test]
        public void NoStationElsewhereSellsIt()
        {
            foreach (var (system, station) in Stations(false).Where(s => s.Station.Opens == null))
                Assert.That(Buy(system, station), Is.EqualTo(Elsewhere), station.Name);
        }

        [Test]
        public void WhoOwnsItKeepsItAndPutsItOnAnywhere()
        {
            var sol = StarSystem.Find(Data, "sol").Stations[0];
            var old = new SaveData { System = "sol", X = sol.At.X, Y = sol.At.Y, Paints = new List<string> { "steel", "green" } };
            var rules = GameSave.Rules(Data);
            var sim = NewGame.Create(1, Data, out var player, Save.Read(Save.Write(old, rules), rules), 0);
            sim.Step(3);
            sim.Send(new Command(PaintsFeature.SetOf("green"), player));
            sim.Step(2);
            Assert.That(sim.World.Find<Wardrobe>().Get(player).Message, Is.Null);
            Assert.That(GameSave.Capture(sim, player, old, 0).Paints, Is.EqualTo(new[] { "steel", "green" }));
        }

        [Test]
        public void APaintOfAGalaxyThatIsNotThereIsRefused()
        {
            var files = AppSimTests.RepoFiles();
            files["paints"] = files["paints"].Replace("\"galaxy\": \"ember\"", "\"galaxy\": \"embr\"");
            var broken = DataSet.Load(files, FeatureList.Topics());
            Assert.That(CastChecks.Problems(broken), Has.Some.Contains("\"embr\", which is not in galaxies.json"));
        }
    }
}
