using GD.App.Sim;
using GD.App.Sim.Tests;
using GD.Data;
using GD.Features.Combat.Sim;
using NUnit.Framework;

namespace GD.Features.Combat.Tests
{
    /// <summary>The guns of data/foes.json (what an NPC's model shows on its laser slots): only laser slot modules, never more than its class has laser slots; the game refuses data that breaks either.</summary>
    public class FoeGunsTests
    {
        [Test]
        public void TheRepoFoesCarryOnlyLasersAndNoMoreThanTheirSlots() => Assert.That(Foe.GunProblems(AppSimTests.RepoData()), Is.Empty);

        [Test]
        public void AFoeWithAShieldForAGunOrTooManyGunsIsRefused()
        {
            var files = AppSimTests.RepoFiles();
            var foes = files["foes"];
            Assert.That(foes, Does.Contain("\"guns\": [\"laser\", \"laser\"]"), "the test changes this line of data/foes.json");
            files["foes"] = foes.Replace("\"guns\": [\"laser\", \"laser\"]", "\"guns\": [\"shield\", \"laser\", \"laser\", \"laser\", \"heavy\"]");
            var data = DataSet.Load(files, FeatureList.Topics());
            var problems = Foe.GunProblems(data);
            Assert.That(problems, Has.Some.Contains("which is no laser"));
            Assert.That(problems, Has.Some.Contains("laser slots"));
            Assert.Throws<DataException>(() => NewGame.Create(1, data, out _), "the game does not start with such data");
        }
    }
}
