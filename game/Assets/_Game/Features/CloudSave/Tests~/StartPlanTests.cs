using GD.Features.CloudSave.Sim;
using NUnit.Framework;

namespace GD.Features.CloudSave.Tests
{
    /// <summary>The whole start tree: the GET's answer, the server copy as the reader sees it, the device save and the last sync.</summary>
    public class StartPlanTests
    {
        const long T = 1_800_000_000_000;

        static StartAnswer Plan(long status, long? updated = null, bool readable = true, long? device = T, long lastDevice = T, long lastServer = T, bool taken = false, long skew = 0) =>
            StartPlan.Decide(status, updated, readable, device, lastDevice, lastServer, skew, taken);

        static void Expect(StartAnswer a, SyncAction action, bool uploads, StartNote note) => Assert.That((a.Action, a.UploadsAllowed, a.Note), Is.EqualTo((action, uploads, note)));

        [Test] public void NoServerCopyAndADeviceSaveUploads() => Expect(Plan(404), SyncAction.Upload, true, StartNote.None);
        [Test] public void NoServerCopyAndNoDeviceSaveDoesNothingButMayUploadLater() => Expect(Plan(404, device: null), SyncAction.Nothing, true, StartNote.None);

        [Test] public void ANewerReadableServerCopyIsTaken() => Expect(Plan(200, T + 5, true, device: T, lastDevice: T, lastServer: T), SyncAction.TakeServer, true, StartNote.None);
        [Test] public void ADeviceThatChangedUploadsOverAnOlderServerCopy() => Expect(Plan(200, T, true, device: T + 9, lastDevice: T, lastServer: T), SyncAction.Upload, true, StartNote.None);
        [Test] public void NothingNewOnEitherSideDoesNothing() => Expect(Plan(200, T, true, device: T, lastDevice: T, lastServer: T), SyncAction.Nothing, true, StartNote.None);
        [Test] public void BothChangedTheNewerWins()
        {
            Expect(Plan(200, T + 50, true, device: T + 100, lastDevice: T, lastServer: T), SyncAction.Upload, true, StartNote.None);
            Expect(Plan(200, T + 100, true, device: T + 50, lastDevice: T, lastServer: T), SyncAction.TakeServer, true, StartNote.None);
        }
        [Test]
        public void TheServerCopyThatLosesIsKeptOnlyWhenAnotherDeviceWroteIt()
        {
            Assert.IsTrue(StartPlan.ServerCopyLost(SyncAction.Upload, true, T + 50, T), "both changed, the device's is newer: the other device's copy is kept as the backup");
            Assert.IsFalse(StartPlan.ServerCopyLost(SyncAction.Upload, true, T, T), "the server holds what this device sent last: nothing is lost");
            Assert.IsFalse(StartPlan.ServerCopyLost(SyncAction.Upload, false, T + 50, T), "a copy the game cannot read is never taken anywhere");
            Assert.IsFalse(StartPlan.ServerCopyLost(SyncAction.TakeServer, true, T + 50, T), "the server's wins: the device's save is the one kept");
            Assert.IsFalse(StartPlan.ServerCopyLost(SyncAction.Upload, true, null, T), "no server copy");
        }

        [Test] public void TheSkewIsPassedOn() => Expect(Plan(200, T + 100, true, device: T + 50, lastDevice: T, lastServer: T, skew: 3600_000), SyncAction.Upload, true, StartNote.None);
        [Test] public void NoDeviceSaveTakesTheReadableServerCopy() => Expect(Plan(200, T, true, device: null, lastDevice: 0, lastServer: 0), SyncAction.TakeServer, true, StartNote.None);

        [Test]
        public void AServerCopyTheReaderRefusesIsKeptNotTakenAndNothingIsUploadedThisSession()
        {
            // it may be newer, or a newer save format from a newer build: never overwrite it, never take it
            Expect(Plan(200, T + 5, false, device: T, lastDevice: T, lastServer: T), SyncAction.Nothing, false, StartNote.ServerCopyRefused);
            Expect(Plan(200, T + 5, false, device: T + 9, lastDevice: T, lastServer: T), SyncAction.Nothing, false, StartNote.ServerCopyRefused);
            Expect(Plan(200, T + 5, false, device: null), SyncAction.Nothing, false, StartNote.ServerCopyRefused);
            Expect(Plan(200, T, false, device: T + 9, lastDevice: T, lastServer: T + 9), SyncAction.Nothing, false, StartNote.ServerCopyRefused);
        }

        [TestCase(0L)] [TestCase(-1L)] [TestCase(429L)] [TestCase(500L)] [TestCase(502L)] [TestCase(503L)] [TestCase(400L)] [TestCase(401L)] [TestCase(403L)] [TestCase(204L)]
        public void AFailedStartAnswerMeansNoUploadThisSession(long status)
        {
            // offline, timeout, 429, 5xx...: a blind PUT could overwrite a newer server copy
            Expect(Plan(status, device: T + 9, lastDevice: T), SyncAction.Nothing, false, StartNote.GetFailed);
            Expect(Plan(status, T + 5, true, device: null), SyncAction.Nothing, false, StartNote.GetFailed);
        }

        [Test] public void AnAnswerWithoutAUsableUpdatedIsNotTrusted() => Expect(Plan(200, null, true), SyncAction.Nothing, false, StartNote.AnswerUnreadable);

        [Test]
        public void TheServerCopyIsTakenOnceAStartThenTheLoopStops()
        {
            Expect(Plan(200, T + 5, true, taken: true), SyncAction.Nothing, false, StartNote.AlreadyTaken);
            Expect(Plan(200, T + 5, true, device: T, lastDevice: T, lastServer: T + 5, taken: true), SyncAction.Nothing, true, StartNote.None); // nothing to take: all is well
        }

        [Test]
        public void AMissingDeviceTimeCountsAsChanged()
        {
            Expect(Plan(404, device: 0, lastDevice: 0), SyncAction.Upload, true, StartNote.None);
            Expect(Plan(200, T, true, device: 0, lastDevice: 0, lastServer: T), SyncAction.Upload, true, StartNote.None);
            Expect(Plan(200, T + 5, true, device: 0, lastDevice: 0, lastServer: T), SyncAction.TakeServer, true, StartNote.None); // both sides changed: an unknown time is the oldest
        }
    }
}
