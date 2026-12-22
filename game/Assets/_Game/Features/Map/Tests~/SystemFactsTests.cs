using GD.App.Sim.Tests;
using GD.Features.Map.Sim;
using NUnit.Framework;

namespace GD.Features.Map.Tests
{
    /// <summary>The words of a system's plate for its enemies and its rule: from the data's foes and the data's names, strongest kind first.</summary>
    public class SystemFactsTests
    {
        static MapTuning Tuning() => MapTuning.Of(AppSimTests.RepoData());

        [Test]
        public void TheDangerListsTheStrongestKindsFirstWithTheirCountsAndSaysWakefulOnce()
        {
            var foes = new[] { "mili", "mili", "kiter", "mili", "bigs", "kiter", "mili", "mili", "kiter" };
            Assert.That(SystemFacts.Danger(foes, Tuning()), Is.EqualTo("1 Wakeful hunter, 3 kiters, 5 raiders"));
            Assert.That(SystemFacts.Danger(foes, Tuning(), 2), Is.EqualTo("1 Wakeful hunter, 3 kiters +5 more"), "kinds that do not fit are counted");
            Assert.That(SystemFacts.Count(foes, Tuning()), Is.EqualTo(9));
        }

        [Test]
        public void CrewsThatStandForOtherPlayersAreNoDangerAndNoEnemyIsAnEmptyWord()
        {
            Assert.That(SystemFacts.Danger(new[] { "midt", "midt" }, Tuning()), Is.EqualTo(""), "the Mining crew stands for other players");
            Assert.That(SystemFacts.Danger(new[] { "midt", "mili", "midt" }, Tuning()), Is.EqualTo("1 Wakeful raider"), "and takes no place among the enemies");
            Assert.That(SystemFacts.Count(new[] { "midt", "mili", "midt" }, Tuning()), Is.EqualTo(1));
            Assert.That(SystemFacts.Danger(new string[0], Tuning()), Is.EqualTo(""));
            Assert.That(SystemFacts.Danger(new[] { "ghost" }, Tuning()), Is.EqualTo(""), "a foe the table does not name is not counted");
        }

        [Test]
        public void WhoSaysHowManyAndTheNameTheyShare()
        {
            var t = Tuning();
            Assert.That(SystemFacts.Who(new[] { "mili", "bigs", "midt", "kiter" }, t), Is.EqualTo("3 Wakeful"));
            Assert.That(SystemFacts.Who(new[] { "mili", "drone" }, t), Is.EqualTo("2 enemies"));
            Assert.That(SystemFacts.Who(new[] { "midt" }, t), Is.EqualTo(""));
            Assert.That(t.FoeWord("frontier"), Is.EqualTo("calm until you shoot"));
            Assert.That((t.AttackOnSight("badlands"), t.AttackOnSight("frontier")), Is.EqualTo((true, false)));
        }

        [Test]
        public void ARuleHasAShortNameInTheData()
        {
            var t = Tuning();
            Assert.That(t.RuleName("heat"), Is.EqualTo("Heat: engines slow"));
            Assert.That(t.RuleName("radiation"), Does.StartWith("Radiation"));
            Assert.That(t.RuleName("odd"), Is.EqualTo(""));
        }
    }
}
