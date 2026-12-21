using System.Linq;
using GD.App.Sim.Tests;
using GD.Features.Levels.Sim;
using NUnit.Framework;

namespace GD.Features.Levels.Tests
{
    /// <summary>The ranks of data/ranks.json: star classes from M to O over levels 1 to 30, the step inside a class counted from 1, and past level 30 the last class stays full.</summary>
    public class RanksTests
    {
        [Test]
        public void SevenStarClassesCoverLevelsOneToThirtyAndTheLastOneStays()
        {
            var ranks = AppSimTests.RepoData().Get(StarRank.Topic());
            Assert.That(string.Concat(ranks.Select(r => r.Letter)), Is.EqualTo("MKGFABO"));
            Assert.That(ranks.Sum(r => r.Levels), Is.EqualTo(30), "the ladder ends at level 30");
            Assert.That(ranks.Select(r => r.Size), Is.Ordered, "each class's star is bigger");
            Assert.That(StarRank.Of(ranks, 1).Value.rank.Letter, Is.EqualTo("M"));
            Assert.That(StarRank.Of(ranks, 1).Value.step, Is.EqualTo(1));
            Assert.That(StarRank.Of(ranks, 7).Value.rank.Letter, Is.EqualTo("K"));
            Assert.That(StarRank.Of(ranks, 7).Value.step, Is.EqualTo(3));
            Assert.That(StarRank.Of(ranks, 15).Value.rank.Letter, Is.EqualTo("F"));
            Assert.That(StarRank.Of(ranks, 30).Value, Is.EqualTo((ranks.Last(), 5)));
            Assert.That(StarRank.Of(ranks, 45).Value, Is.EqualTo((ranks.Last(), 5)), "past the ladder: the last class, full");
        }
    }
}
