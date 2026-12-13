using System.Linq;
using GD.App.Sim;
using GD.App.Sim.Tests;
using GD.Data;
using GD.Features.Sol.Sim;
using NUnit.Framework;

namespace GD.Features.Sol.Tests
{
    /// <summary>The sun looks of data/sun.json (the round 3 proposals; Editor/SunShot.cs renders each): every look loads, the ids are unique,
    /// and the light keeps the decided share (decisions 2026-12-13: about 20 % from the sun).</summary>
    public class SunLookTests
    {
        [Test]
        public void EveryLookLoadsWithAUniqueIdAndAboutAFifthOfTheLightFromTheSun()
        {
            var looks = AppSimTests.RepoData().Get(SunLook.Topic());
            Assert.That(looks.Count, Is.GreaterThan(0));
            Assert.That(looks.Select(l => l.Id).Distinct().Count(), Is.EqualTo(looks.Count));
            Assert.That(looks.Select(l => l.SunShare), Is.All.InRange(0.15f, 0.25f));
        }

        [TestCase("\"exposure\": 1.6", "\"exposure\": 9", "exposure")]
        [TestCase("\"core\": \"#fff8e8\"", "\"core\": \"white\"", "core")]
        public void TheSunDataRefusesWhatIsOutOfRange(string from, string to, string saysSo)
        {
            var files = AppSimTests.RepoFiles();
            Assert.That(files["sun"], Does.Contain(from));
            files["sun"] = files["sun"].Replace(from, to);
            Assert.That(DataSet.Check(files, FeatureList.Topics()), Has.Some.Contains(saysSo));
        }
    }
}
