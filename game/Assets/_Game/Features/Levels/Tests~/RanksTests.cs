using System.Linq;
using GD.App.Sim.Tests;
using GD.Features.Levels.Sim;
using NUnit.Framework;

namespace GD.Features.Levels.Tests
{
    /// <summary>The ranks of data/ranks.json: star classes from M to O over levels 1 to 30, then what an O star becomes (levels 31 to 46), the step inside a class counted from 1, and past level 46 the
    /// last class stays full.</summary>
    public class RanksTests
    {
        [Test]
        public void TwelveStarClassesCoverLevelsOneToFortySixAndTheLastOneStays()
        {
            var data = AppSimTests.RepoData();
            var ranks = data.Get(StarRank.Topic());
            Assert.That(string.Concat(ranks.Select(r => r.Letter)), Is.EqualTo("MKGFABOWSNPH"));
            Assert.That(ranks.Select(r => r.Levels), Is.EqualTo(new[] { 4, 4, 4, 4, 4, 5, 5, 4, 2, 4, 3, 3 }));
            Assert.That(ranks.Select(r => r.Shape), Is.EqualTo(new[] { "", "", "", "", "", "", "", "wr", "nova", "neutron", "pulsar", "bhole" }), "only the classes past O have a shape of their own");
            Assert.That(ranks.Sum(r => r.Levels), Is.EqualTo(LevelTuning.Of(data).Last), "the ladder ends at the year plan's last level");
            Assert.That(ranks.Select(r => r.Size), Is.Ordered, "no class's star is smaller than the one before");
            var level = 0;
            foreach (var rank in ranks)
                for (var step = 1; step <= rank.Levels; step++)
                {
                    level++;
                    Assert.That(StarRank.Of(ranks, level).Value, Is.EqualTo((rank, step)), "level " + level);
                }
            Assert.That(level, Is.EqualTo(46));
            Assert.That(StarRank.Of(ranks, 60).Value, Is.EqualTo((ranks.Last(), 3)), "past the ladder: the last class, full");
        }
    }
}
