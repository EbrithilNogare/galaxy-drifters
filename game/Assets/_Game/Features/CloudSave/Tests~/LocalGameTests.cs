using GD.App.Sim.Tests;
using GD.Core.Sim;
using GD.Features.CloudSave.Sim;
using NUnit.Framework;

namespace GD.Features.CloudSave.Tests
{
    /// <summary>Which game follows a sign-in and a sign-out: the guest game comes back, a game that moved into the account does not, and nothing of a save is lost silently.</summary>
    public class LocalGameTests
    {
        const long T = 1_800_000_000_000;
        static readonly SaveRules Rules = GameSave.Rules(AppSimTests.RepoData());
        static string Good() => Save.Write(new SaveData(), Rules);

        [TestCase(false, true, true, LocalKept.Guest)]      // an account with a game of its own
        [TestCase(true, true, true, LocalKept.NewGame)]     // the server moved the guest game into the account
        [TestCase(false, false, true, LocalKept.Pending)]   // an empty account: the first upload moves it
        [TestCase(false, true, false, LocalKept.NewGame)] [TestCase(false, false, false, LocalKept.NewGame)] [TestCase(true, true, false, LocalKept.NewGame)]
        public void TheSignInDecidesWhatASignOutGivesBack(bool adopted, bool accountHasSave, bool deviceHasSave, LocalKept kept) =>
            Assert.That(LocalGame.AtSignIn(adopted, accountHasSave, deviceHasSave), Is.EqualTo(kept));

        [Test]
        public void APendingGameMovesOnlyWhenTheAccountHasIt()
        {
            Assert.That(LocalGame.AfterStored(LocalKept.Pending), Is.EqualTo(LocalKept.NewGame));
            Assert.That(LocalGame.AfterTaken(LocalKept.Pending), Is.EqualTo(LocalKept.Guest), "another device filled the account first");
            Assert.That(LocalGame.AfterStored(LocalGame.AfterTaken(LocalKept.Pending)), Is.EqualTo(LocalKept.Guest), "later uploads are the account's own game");
            foreach (var kept in new[] { LocalKept.Guest, LocalKept.NewGame })
                Assert.That((LocalGame.AfterStored(kept), LocalGame.AfterTaken(kept)), Is.EqualTo((kept, kept)));
        }

        [TestCase(false, true, false, LocalStep.GiveBack)] [TestCase(false, true, true, LocalStep.GiveBack)]
        [TestCase(false, false, false, LocalStep.Stay)] [TestCase(false, false, true, LocalStep.Stay)]
        [TestCase(true, false, false, LocalStep.MarkAccount)] [TestCase(true, true, false, LocalStep.Stay)] [TestCase(true, true, true, LocalStep.TakeUnsent)]
        public void TheDeviceSaveFollowsWhoIsSignedIn(bool signedIn, bool marked, bool unsent, LocalStep step) =>
            Assert.That(LocalGame.Next(signedIn, marked, unsent), Is.EqualTo(step));

        [TestCase(LocalKept.Guest)] [TestCase(LocalKept.Pending)]
        public void TheGuestGameComesBackWithItsOlderCopy(LocalKept kept)
        {
            var back = LocalGame.GiveBack(kept, Good(), "older", Rules);
            Assert.That((back.Text, back.Backup, back.Broken), Is.EqualTo((Good(), "older", false)));
            Assert.That(LocalGame.GiveBack(kept, Good(), "", Rules).Backup, Is.Null);
        }

        [Test]
        public void ANewGameHasNoOlderCopy()
        {
            var back = LocalGame.GiveBack(LocalKept.NewGame, Good(), "older", Rules);
            Assert.That((back.Text, back.Backup, back.Broken), Is.EqualTo(((string)null, (string)null, false)));
        }

        [Test]
        public void ABrokenGuestGameGivesANewGameAndSaysSo()
        {
            var back = LocalGame.GiveBack(LocalKept.Guest, "{broken", "", Rules);
            Assert.That((back.Text, back.Backup, back.Broken), Is.EqualTo(((string)null, "{broken", true)), "the text is not thrown away");
            Assert.That(LocalGame.GiveBack(LocalKept.Guest, "{broken", "older", Rules).Backup, Is.EqualTo("older"));
            back = LocalGame.GiveBack(LocalKept.Guest, "", "", Rules);
            Assert.That((back.Text, back.Backup, back.Broken), Is.EqualTo(((string)null, (string)null, true)));
        }

        [Test]
        public void WhatTheAccountsServerCopyLacksIsKeptForItsNextSignIn()
        {
            Assert.That(LocalGame.KeepUnsent(7, "game", T, T), Is.False, "the server has it");
            Assert.That(LocalGame.KeepUnsent(7, "game", T + 1, T), Is.True);
            Assert.That(LocalGame.KeepUnsent(7, "game", T, 0), Is.True, "never uploaded");
            Assert.That(LocalGame.KeepUnsent(7, "", T + 1, T), Is.False);
            Assert.That(LocalGame.KeepUnsent(0, "game", T + 1, T), Is.False, "a deleted account");
        }

        [Test]
        public void TheMarkSurvivesARestart()
        {
            foreach (var kept in new[] { LocalKept.NewGame, LocalKept.Guest, LocalKept.Pending })
                foreach (var synced in new[] { false, true })
                {
                    var read = LocalMark.Read(new LocalMark(T, kept, synced).ToString());
                    Assert.That((read.User, read.Kept, read.GuestSynced), Is.EqualTo((T, kept, synced)));
                }
        }

        [TestCase("")] [TestCase(null)] [TestCase("7 Guest")] [TestCase("x Guest 1")] [TestCase("7 Nothing 1")] [TestCase("7 Guest yes")]
        public void ABrokenMarkStillLooksForTheGuestGame(string text)
        {
            var read = LocalMark.Read(text);
            Assert.That((read.User, read.Kept, read.GuestSynced), Is.EqualTo((0L, LocalKept.Guest, false)));
        }
    }
}
