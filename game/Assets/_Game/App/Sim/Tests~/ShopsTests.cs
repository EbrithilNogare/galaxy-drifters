using System.Collections.Generic;
using System.Linq;
using GD.Core.Sim;
using GD.Data;
using GD.Features.Sol.Sim;
using GD.Features.Trade.Sim;
using NUnit.Framework;

namespace GD.App.Sim.Tests
{
    /// <summary>What every station sells (data/shops.json; decisions 2026-12-21, 2027-01-01): every human module type at a human station, seven or eight different modules everywhere, one shop for each station of data/systems.json, Earth M1 only,
    /// the Milky Way's far stations one or two M2 each (all seven types between them), the Kilns the first M3.</summary>
    public class ShopsTests
    {
        static readonly DataSet Data = AppSimTests.RepoData();
        static readonly string[] Types = { "thruster", "cargo", "shield", "generator", "laser", "repair", "pickup" };

        /// <summary>The module types a station sells above M1, with the marks.</summary>
        static Dictionary<string, int> Above(string station) => TradeFeature.ShopAt(Data, station).Items.Where(i => i.Mark > 1).ToDictionary(i => i.Module, i => i.Mark);

        [Test]
        public void EveryStationHasOneShopOfSevenOrEightDifferentModules()
        {
            var shops = Data.Get(Shop.Topic());
            Assert.That(shops.Select(s => s.Station), Is.Unique, "one entry for each station");
            foreach (var s in shops.Where(s => s.Station != "Splinter Station" && s.Station != "Skein Station" && s.Station != "Bloom Station" && s.Station != "Folio Station" && s.Station != "Hark Station")) Assert.That(s.Items.Select(i => i.Module), Is.EquivalentTo(Types), s.Station);
            var home = shops.Single(s => s.Station == "Splinter Station").Items.Select(i => i.Module).ToArray();   // the Krett home sells its own two for two of ours
            Assert.That(home, Has.Length.EqualTo(7).And.Unique);
            Assert.That(home.Except(Types), Is.EquivalentTo(new[] { "shard", "prism" }));
            var wenna = shops.Single(s => s.Station == "Skein Station").Items.Select(i => i.Module).ToArray();   // the Wenna home sells its Web Spinner and its Silk Cargo beside ours, but no Cargo
            Assert.That(wenna, Has.Length.EqualTo(8).And.Unique);
            Assert.That(wenna.Except(Types), Is.EquivalentTo(new[] { "spinner", "silkcargo" }));
            var oolm = shops.Single(s => s.Station == "Bloom Station").Items.Select(i => i.Module).ToArray();   // the Oolm home sells its Lightless Drive, Budding Bot and Drift Sac for our Cargo and Repair Bot
            Assert.That(oolm, Has.Length.EqualTo(8).And.Unique);
            Assert.That(oolm.Except(Types), Is.EquivalentTo(new[] { "lightless", "budding", "drift" }));
            var umbra = shops.Single(s => s.Station == "Hark Station").Items.Select(i => i.Module).ToArray();   // the Umbra sell their Echo Dish, Muffler and Bell for our Pickup Booster, Generator and Shield
            Assert.That(umbra, Has.Length.EqualTo(7).And.Unique);
            Assert.That(umbra.Except(Types), Is.EquivalentTo(new[] { "echo", "muffler", "bell" }));
            var tesk = shops.Single(s => s.Station == "Folio Station").Items.Select(i => i.Module).ToArray();   // the Tesk home sells its Vault Cargo and Ledger for our Repair Bot and Pickup Booster
            Assert.That(tesk, Has.Length.EqualTo(7).And.Unique);
            Assert.That(tesk.Except(Types), Is.EquivalentTo(new[] { "vault", "ledger" }));
            var stations = Data.Get(StarSystem.Topic()).SelectMany(s => s.Stations).Select(t => t.Name).ToList();
            Assert.That(stations, Is.SupersetOf(shops.Select(s => s.Station)), "every shop belongs to a station of the data");
        }

        [Test]
        public void EarthSellsEverythingAtMarkOneAndNothingHigher()
        {
            Assert.That(TradeFeature.ShopAt(Data, "Earth Station").Items.Select(i => i.Mark), Is.All.EqualTo(1));
        }

        [Test]
        public void TheMilkyWaysFarStationsEachSellOneOrTwoMarkTwoItemsAndTogetherAllSeven()
        {
            var seen = new List<string>();
            foreach (var station in new[] { "Rime Station", "Riddle Station", "Stile Station", "Adit Station", "Harrow Station" })
            {
                var above = Above(station);
                Assert.That(above.Count, Is.InRange(1, 2), station);
                Assert.That(above.Values, Is.All.EqualTo(2), station);
                seen.AddRange(above.Keys);
            }
            Assert.That(seen, Is.EquivalentTo(Types), "every type has its M2 somewhere, none twice");
        }

        [Test]
        public void TheKilnsSellMarkThreeAndMarkTwoAndNothingAboveMarkThree()
        {
            Assert.That(Above("Flint Station"), Is.EquivalentTo(new Dictionary<string, int> { ["thruster"] = 3, ["laser"] = 2, ["shield"] = 2, ["cargo"] = 2, ["pickup"] = 2 }));
            Assert.That(Above("Loom Station"), Is.EquivalentTo(new Dictionary<string, int> { ["repair"] = 3, ["generator"] = 2, ["laser"] = 2, ["cargo"] = 2, ["pickup"] = 2, ["shield"] = 2 }));
            Assert.That(Above("Splinter Station"), Is.EquivalentTo(new Dictionary<string, int> { ["shard"] = 3, ["prism"] = 3, ["laser"] = 3, ["shield"] = 3, ["generator"] = 2, ["repair"] = 2, ["thruster"] = 2 }));
            Assert.That(Data.Get(Shop.Topic()).SelectMany(s => s.Items).Select(i => i.Mark), Is.All.LessThanOrEqualTo(3), "M4 is sold nowhere yet");
        }

        [Test]
        public void ARepeatedOrMissingItemOrAnUnknownModuleOrMarkIsRefusedWhenTheDataLoads()
        {
            foreach (var (from, to, words) in new[] { ("{ \"module\": \"pickup\", \"mark\": 1 }] },\n  { \"id\": \"narrows\"", "{ \"module\": \"cargo\", \"mark\": 1 }] },\n  { \"id\": \"narrows\"", "twice"),
                ("{ \"module\": \"thruster\", \"mark\": 1 }, { \"module\": \"cargo\", \"mark\": 1 }", "{ \"module\": \"thruster\", \"mark\": 1 }", "must be 7 to 8"),
                ("\"module\": \"thruster\"", "\"module\": \"nothing\"", "nothing"), ("\"module\": \"thruster\", \"mark\": 1", "\"module\": \"thruster\", \"mark\": 7", "7") })
            {
                var files = AppSimTests.RepoFiles();
                Assert.That(files["shops"], Does.Contain(from), words);
                files["shops"] = files["shops"].Replace(from, to);
                Assert.That(string.Join("\n", DataSet.Check(files, FeatureList.Topics())), Does.Contain("shops.json").And.Contain(words), words);
            }
        }
    }
}
