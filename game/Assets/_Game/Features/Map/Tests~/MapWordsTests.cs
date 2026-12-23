using GD.App.Sim.Tests;
using GD.Features.Map.Sim;
using NUnit.Framework;

namespace GD.Features.Map.Tests
{
    /// <summary>The words of the map and the shake of an irregular galaxy are data (data/maptuning.json, task data-audit): the text of today's game is what the file says, an unknown id falls back as the code did.</summary>
    public class MapWordsTests
    {
        static MapTuning Tuning() => MapTuning.Of(AppSimTests.RepoData());

        [Test]
        public void TheDataSaysWhatTheCodeOnceSaid()
        {
            var t = Tuning();
            Assert.That(t.Shake, Is.EqualTo(0.3f));
            Assert.That(t.Kind("hole"), Is.EqualTo("Black hole"));
            Assert.That(t.Kind("built"), Is.EqualTo("Built system"));
            Assert.That(t.Owner("people"), Is.EqualTo("Earth's people"));
            Assert.That(t.Owner("nobody"), Is.EqualTo("Nobody"));
            Assert.That(t.Rule("heat"), Is.EqualTo("Heat: your engines run slower here."));
            Assert.That(t.Rule("radiation"), Does.StartWith("Radiation eats your shield"));
        }

        [Test]
        public void ANameTheDataDoesNotKnowFallsBack()
        {
            var t = Tuning();
            Assert.That(t.Kind("odd"), Is.EqualTo("odd"));
            Assert.That(t.Owner("kai"), Is.EqualTo("Kai"));
            Assert.That(t.Rule("odd"), Is.EqualTo(""));
        }

    }
}
