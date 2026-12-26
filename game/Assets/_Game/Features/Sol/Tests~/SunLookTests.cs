using System.Linq;
using GD.App.Sim;
using GD.App.Sim.Tests;
using GD.Data;
using GD.Features.Sol.Sim;
using NUnit.Framework;

namespace GD.Features.Sol.Tests
{
    /// <summary>The sun look of data/sun.json (the user's round 3 pick, "white-hot"): it loads, Sol's sun uses it, and the data refuses what is out of range.</summary>
    public class SunLookTests
    {
        [Test]
        public void TheWhiteHotLookLoadsAndSolsSunUsesIt()
        {
            var data = AppSimTests.RepoData();
            var looks = data.Get(SunLook.Topic());
            Assert.That(looks.Select(l => l.Id), Is.EqualTo(new[] { "white-hot", "red-dwarf", "orange-dwarf", "blue-giant", "orange-giant", "twin-gold", "red-giant", "shedding", "silk-star", "ice-dwarf", "pale-yellow", "brown-dwarf", "brown-ember", "last-ember", "ringed-orange", "pulsar", "ringed-yellow" }), "Sol's, the Narrows', the Sieve's and the Kilns' suns");
            Assert.That(SolFeature.Home(data).Backdrop.Single(b => b.Id == "sun").Sun, Is.EqualTo("white-hot"));
        }

        [TestCase("\"exposure\": 2", "\"exposure\": 9", "exposure")]
        [TestCase("\"beamSeconds\": 8", "\"beamSeconds\": 2", "beamSeconds")]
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
