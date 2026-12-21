using GD.Features.CloudSave.Sim;
using NUnit.Framework;

namespace GD.Features.CloudSave.Tests
{
    /// <summary>What the game does at start: every branch of SyncDecision.AtStart, including a device clock that is behind or ahead of the server's.</summary>
    public class SyncDecisionTests
    {
        const long Hour = 3_600_000, T = 1_800_000_000_000;

        static SyncAction At(long? device, long lastDevice, long lastServer, long? server, long skewMs = 0) => SyncDecision.AtStart(device, lastDevice, lastServer, server, skewMs);

        [Test] public void NothingOnEitherSideDoesNothing() => Assert.That(At(null, 0, 0, null), Is.EqualTo(SyncAction.Nothing));
        [Test] public void NoServerCopyUploadsTheDeviceSave() => Assert.That(At(T, 0, 0, null), Is.EqualTo(SyncAction.Upload));
        [Test] public void NoServerCopyEvenAfterASyncUploadsAgain() => Assert.That(At(T, T, T, null), Is.EqualTo(SyncAction.Upload), "the server lost it (a delete): it gets the copy again");
        [Test] public void NoDeviceSaveTakesTheServerCopy() => Assert.That(At(null, 0, 0, T), Is.EqualTo(SyncAction.TakeServer));
        [Test] public void NoDeviceSaveTakesTheServerCopyEvenWhenOldEnough() => Assert.That(At(null, T, T, T), Is.EqualTo(SyncAction.TakeServer), "the device lost its save: a copy that is no news still beats nothing");

        [Test]
        public void ADeviceTimeThatWasNeverStoredCountsAsChanged()
        {
            Assert.That(At(0, 0, T, T), Is.EqualTo(SyncAction.Upload), "0 = 0 would look unchanged");
            Assert.That(At(0, 0, 0, T), Is.EqualTo(SyncAction.TakeServer), "both changed, an unknown time is the oldest");
            Assert.That(SyncDecision.DeviceChanged(0, 0), Is.True);
            Assert.That(SyncDecision.DeviceChanged(T, T), Is.False);
        }

        [Test] public void NothingChangedSinceTheLastSyncDoesNothing() => Assert.That(At(T, T, T + 5, T + 5), Is.EqualTo(SyncAction.Nothing));
        [Test] public void OnlyTheDeviceChangedUploads() => Assert.That(At(T + 9, T, T + 5, T + 5), Is.EqualTo(SyncAction.Upload));
        [Test] public void AServerCopyOlderThanTheLastSyncIsNotNewsAndTheChangedDeviceUploads() => Assert.That(At(T + 9, T, T + 5, T + 1), Is.EqualTo(SyncAction.Upload));
        [Test] public void AServerCopyOlderThanTheLastSyncWithTheDeviceUnchangedDoesNothing() => Assert.That(At(T, T, T + 5, T + 1), Is.EqualTo(SyncAction.Nothing));
        [Test] public void OnlyTheServerChangedTakesTheServerCopy() => Assert.That(At(T, T, T + 5, T + 99), Is.EqualTo(SyncAction.TakeServer));
        [Test] public void NeverSyncedWithBothSidesPresentComparesTheTimes() => Assert.That((At(T, 0, 0, T + 1), At(T + 1, 0, 0, T)), Is.EqualTo((SyncAction.TakeServer, SyncAction.Upload)));

        [Test]
        public void BothChangedTheNewerWins()
        {
            Assert.That(At(T + 100, T, T + 5, T + 50), Is.EqualTo(SyncAction.Upload), "the device is newer");
            Assert.That(At(T + 50, T, T + 5, T + 100), Is.EqualTo(SyncAction.TakeServer), "the server is newer");
            Assert.That(At(T + 50, T, T + 5, T + 50), Is.EqualTo(SyncAction.Upload), "a tie keeps the device's");
        }

        [Test]
        public void ADeviceClockBehindTheServerIsCorrectedBySkew()
        {
            // The device clock runs an hour behind: the player played 10 minutes after the server copy was made, but the device stamped it an hour minus 10 minutes earlier.
            long server = T, device = T - Hour + 600_000;
            Assert.That(At(device, T - 2 * Hour, T - Hour, server), Is.EqualTo(SyncAction.TakeServer), "without the skew the server copy looks newer: the play is lost");
            Assert.That(At(device, T - 2 * Hour, T - Hour, server, skewMs: Hour), Is.EqualTo(SyncAction.Upload), "with the skew the device's play is the newer");
        }

        [Test]
        public void ADeviceClockAheadOfTheServerIsCorrectedBySkew()
        {
            // The device clock runs an hour ahead: the server copy was made 10 minutes after the last play, but the device stamp looks an hour later.
            long server = T, device = T + Hour - 600_000;
            Assert.That(At(device, T - 2 * Hour, T - Hour, server), Is.EqualTo(SyncAction.Upload), "without the skew the device looks newer: the other device's play is lost");
            Assert.That(At(device, T - 2 * Hour, T - Hour, server, skewMs: -Hour), Is.EqualTo(SyncAction.TakeServer), "with the skew the server copy is the newer");
        }

        [Test]
        public void SkewDoesNotMatterWhileOnlyOneSideChanged()
        {
            Assert.That(At(T, T, T + 5, T + 5, skewMs: 99 * Hour), Is.EqualTo(SyncAction.Nothing));
            Assert.That(At(T + 9, T, T + 5, T + 5, skewMs: -99 * Hour), Is.EqualTo(SyncAction.Upload));
            Assert.That(At(T, T, T + 5, T + 99, skewMs: 99 * Hour), Is.EqualTo(SyncAction.TakeServer));
        }

        [Test]
        public void AfterTakingTheServerCopyTheNextStartDoesNothing()
        {
            // TakeServer remembers (server, server) as the last sync and writes the device save with the server's time: the reload then finds nothing to do, so it can never loop.
            Assert.That(At(T + 99, T + 99, T + 99, T + 99), Is.EqualTo(SyncAction.Nothing));
        }
    }
}
