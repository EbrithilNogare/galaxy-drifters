using System.Collections.Generic;
using System.Linq;
using GD.Core.Sim;
using GD.Features.Keys.Sim;
using NUnit.Framework;

namespace GD.Features.Keys.Tests
{
    /// <summary>What a station sells for what.</summary>
    public partial class KeysTests
    {
        // ---- buying

        [TestCase("boost1", "Earth Station", 1000, 0, 100, 1000)]
        [TestCase("boost1", "Rime Station", 995, 0, 99, 990)]
        [TestCase("boost2", "Flint Station", 100000, 0, 100, 8000)]
        [TestCase("boost3", "Folio Station", 1999, 0, 9, 1800)]
        [TestCase("leech", "Riddle Station", 60, 0, 1, 60)]
        [TestCase("cell", "Stile Station", 100000, 0, 100, 15000)]
        public void OnePressFillsAKeyUpOrAsFarAsTheLodeGoes(string key, string station, int lode, int antimatter, int charges, int cost)
        {
            Game(null, lode, antimatter);
            Visit(station);
            var offer = KeysFeature.OfferOf(sim.World, ship, Key(key));
            Assert.That((offer.Charges, offer.Lode, offer.Antimatter, offer.No), Is.EqualTo((charges, cost, 0, (string)null)));
            Assert.That(Do(KeysFeature.BuyOf(key)), Is.Null);
            Assert.That((Count(key), Spent), Is.EqualTo((charges, cost)));
        }

        [TestCase(0, 0, 0, "Not enough Antimatter.")]
        [TestCase(3, 15, 0, null)]
        [TestCase(50, 100, 30, null)]
        public void DarkBoostCostsOneAntimatterForFiveAndNeverMoreThanThereIs(int have, int charges, int left, string no)
        {
            Game(null, 0, have);
            Visit("Folio Station");
            Assert.That(Do(KeysFeature.BuyOf("dark")), Is.EqualTo(no));
            Assert.That((Count("dark"), Antimatters, Spent), Is.EqualTo((charges, left, 0)));
            if (have != 50) Assert.That(Do(KeysFeature.BuyOf("dark")), Is.EqualTo("Not enough Antimatter."));
            Assert.That(Antimatters, Is.EqualTo(left));
        }

        [Test]
        public void TheRestOfAPackThatDoesNotFitIsNotSold()
        {
            Game(With("normal", ("dark", 93)), 0, 10);
            Visit("Splinter Station");
            Do(KeysFeature.BuyOf("dark"));
            Assert.That((Count("dark"), Antimatters), Is.EqualTo((98, 9)));
            Assert.That(Do(KeysFeature.BuyOf("dark")), Is.EqualTo("You cannot carry more."));
            Assert.That((Count("dark"), Antimatters), Is.EqualTo((98, 9)));
        }

        [Test]
        public void ARefusedDealSaysWhyAndTakesNothing()
        {
            Assert.That(Do(KeysFeature.BuyOf("boost1")), Is.EqualTo("Only at a station."));
            Visit("Earth Station");
            Assert.That(Do(KeysFeature.BuyOf("boost2")), Is.EqualTo("This is not sold here."));
            Assert.That(Do(KeysFeature.BuyOf("normal")), Is.EqualTo("This is not sold here."));
            Do(KeysFeature.BuyOf("boost1"));
            Assert.That(Spent, Is.EqualTo(1000));
            Assert.That(Do(KeysFeature.BuyOf("boost1")), Is.EqualTo("You cannot carry more."));
            Game(null, 9);
            Visit("Earth Station");
            Assert.That(Do(KeysFeature.BuyOf("boost1")), Is.EqualTo("Not enough lode."));
            Assert.That((Spent, Count("boost1")), Is.EqualTo((0, 0)));
            sim.World.Docks.Get(dock).Race = "krett";
            sim.World.AddStore<Tongues>(Tongues.Hash).Set(ship, new Tongues { Races = new[] { "krett" }, How = new[] { Tongue.HasBook } });
            Assert.That(Do(KeysFeature.BuyOf("boost1")), Is.EqualTo("They speak only Krett."));
        }

        [Test]
        public void EveryKindIsSoldWhereTheUserSaid()
        {
            string At(string station) { var into = new List<FightKey>(); KeysFeature.SoldAt(All, station, into); return string.Join(" ", into.Select(k => k.Id)); }
            Assert.That(new[] { "Earth Station", "Rime Station", "Stile Station", "Flint Station", "Loom Station", "Splinter Station", "Hark Station", "Folio Station", "Adit Station" }.Select(At),
                Is.EqualTo(new[] { "boost1", "boost1", "boost1 cell", "boost2 cell", "boost2 cell", "boost2 dark", "boost3", "boost3 dark leech cell", "" }));
        }
    }
}
