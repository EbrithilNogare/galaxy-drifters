using GD.App.Sim;
using GD.App.Sim.Tests;
using GD.Core.Sim;
using GD.Features.CloudSave.Sim;
using NUnit.Framework;

namespace GD.Features.CloudSave.Tests
{
    /// <summary>The device save is written only when the game changed: capturing an idle game with the same lab stamp gives the same text (the lab stamps every capture with the time it is given).</summary>
    public class IdleSaveTests
    {
        static string Capture(Simulation sim, int player, SaveData basis, long stamp, SaveRules rules) => Save.Write(GameSave.Capture(sim, player, basis, stamp), rules);

        [Test]
        public void TwoCapturesOfAnIdleGameWithTheSameStampAreEqual()
        {
            var data = AppSimTests.RepoData();
            var rules = GameSave.Rules(data);
            var sim = NewGame.Create(1, data, out var player);
            sim.Step(60);
            var first = Capture(sim, player, null, 1_800_000_000, rules);
            Assert.That(Capture(sim, player, null, 1_800_000_000, rules), Is.EqualTo(first), "no tick between");
            sim.Step(2);
            Assert.That(Capture(sim, player, null, 1_800_000_000, rules), Is.EqualTo(first), "two idle ticks later");
            Assert.That(Capture(sim, player, null, 1_800_000_015, rules), Is.Not.EqualTo(first), "a new stamp is a different text: that is why the saver captures with the old one first");
        }

        [Test]
        public void ALoadedSaveCapturedWithItsOwnStampIsItself()
        {
            var data = AppSimTests.RepoData();
            var rules = GameSave.Rules(data);
            var sim = NewGame.Create(1, data, out var player);
            sim.Step(30);
            var text = Capture(sim, player, null, 1_800_000_000, rules);
            var loaded = Save.Read(text, rules);
            Assert.That(loaded.Lab.Saved, Is.EqualTo(1_800_000_000));
            var again = NewGame.Create(1, data, out var player2, loaded, loaded.Lab.Saved);
            Assert.That(Capture(again, player2, loaded, loaded.Lab.Saved, rules), Is.EqualTo(text), "start, capture at once with the loaded stamp: nothing to write");
        }

        [Test]
        public void ADeviceDeadlineIsTheTimeoutPlusTwoSeconds() =>
            Assert.That(UploadPlan.DeadlineMs(5000, new CloudTuning("https://x.example", 300, 10, 10)), Is.EqualTo(5000 + 12_000));
    }
}
