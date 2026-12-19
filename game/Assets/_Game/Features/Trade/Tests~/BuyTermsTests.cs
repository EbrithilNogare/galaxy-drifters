using System.Collections.Generic;
using GD.App.Sim.Tests;
using GD.Core.Sim;
using GD.Features.Trade.Sim;
using NUnit.Framework;

namespace GD.Features.Trade.Tests
{
    /// <summary>What a purchase asks of a ship, in the order the Sim refuses it: level, module parts, ore and salvage, then lode.</summary>
    public class BuyTermsTests
    {
        static ModuleCosts.BuyTerms Terms(int level, int parts, bool missing)
        {
            var data = AppSimTests.RepoData();
            var lacking = new List<(Resource resource, int need, int have)>();
            if (missing) { lacking.Add((Resource.Find(data, "titanium"), 400, 10)); lacking.Add((Resource.Find(data, "scrap"), 10, 0)); }
            return new ModuleCosts.BuyTerms(1000, Mark.Find(data, 4), level, parts, lacking);   // M4: level 42, 5 parts
        }

        [Test]
        public void TheLevelIsAskedFirstThenPartsThenOreAndSalvageThenLode()
        {
            Assert.That(Terms(1, 0, true).Refusal(0), Is.EqualTo("Needs level 42."), "everything is lacking: the level comes first");
            Assert.That(Terms(42, 0, true).Refusal(0), Is.EqualTo("Not enough module parts."));
            Assert.That(Terms(42, 5, true).Refusal(0), Is.EqualTo("Missing 390 Titanium, 10 Scrap."));
            Assert.That(Terms(42, 5, false).Refusal(999), Is.EqualTo("Not enough lode."));
            Assert.That(Terms(42, 5, false).Refusal(1000), Is.Null, "exactly the price is enough");
        }

        [Test]
        public void NoStoreOfPartsCountsAsNoneAndAMarkWithoutPartsAsksForNone()
        {
            Assert.That(Terms(42, -1, false).Refusal(5000), Is.EqualTo("Not enough module parts."));
            var data = AppSimTests.RepoData();
            var m1 = new ModuleCosts.BuyTerms(5, Mark.Find(data, 1), 1, -1, new List<(Resource, int, int)>());
            Assert.That((m1.Enough, m1.Reached, m1.Refusal(5)), Is.EqualTo((true, true, (string)null)));
        }
    }
}
