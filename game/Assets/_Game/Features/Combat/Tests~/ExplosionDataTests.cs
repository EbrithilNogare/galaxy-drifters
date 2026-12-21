using System.Collections.Generic;
using GD.App.Sim;
using GD.App.Sim.Tests;
using GD.Data;
using GD.Features.Combat.Sim;
using NUnit.Framework;

namespace GD.Features.Combat.Tests
{
    /// <summary>How long the View's explosion of a lost ship lasts is data (data/combat.json explosionSeconds, 0 to 10 seconds, 0 = no explosion); the Sim never reads it.</summary>
    public class ExplosionDataTests
    {
        static Dictionary<string, string> With(string now)
        {
            var files = AppSimTests.RepoFiles();
            Assert.That(files["combat"], Does.Contain("\"explosionSeconds\": 2.0"), "the test changes this value of data/combat.json");
            files["combat"] = files["combat"].Replace("\"explosionSeconds\": 2.0", "\"explosionSeconds\": " + now);
            return files;
        }

        [Test]
        public void TheRepoExplosionLastsTwoSeconds() => Assert.That(CombatTuning.Of(AppSimTests.RepoData()).ExplosionSeconds, Is.EqualTo(2f));

        [TestCase("0")]
        [TestCase("10")]
        public void ZeroAndTenAreAllowed(string seconds) => Assert.That(CombatTuning.Of(DataSet.Load(With(seconds), FeatureList.Topics())).ExplosionSeconds, Is.EqualTo(float.Parse(seconds)));

        [TestCase("-0.1")]
        [TestCase("10.5")]
        public void NumbersOutsideZeroToTenAreRefusedByName(string seconds) =>
            Assert.That(() => DataSet.Load(With(seconds), FeatureList.Topics()), Throws.TypeOf<DataException>().With.Message.Contains("explosionSeconds"));
    }
}
