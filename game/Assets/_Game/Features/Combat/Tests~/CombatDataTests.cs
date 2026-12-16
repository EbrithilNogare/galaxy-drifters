using GD.App.Sim.Tests;
using GD.Features.Combat.Sim;
using NUnit.Framework;

namespace GD.Features.Combat.Tests
{
    /// <summary>What an angry enemy keeps away and how wide a wreck is are data (data/combat.json, task data-audit), with the numbers the code had.</summary>
    public class CombatDataTests
    {
        [Test]
        public void TheFightsOwnNumbersAreInTheData()
        {
            var t = CombatTuning.Of(AppSimTests.RepoData());
            Assert.That((t.KeepShare, t.WreckPerCell, t.WreckSize), Is.EqualTo((0.6f, 2f, 6f)));
        }
    }
}
