using GD.Features.CloudSave.Sim;
using NUnit.Framework;

namespace GD.Features.CloudSave.Tests
{
    /// <summary>Every branch of the account save: the start (StartPlan plus the revision; the account's copy wins at a first sign-in), the PUT's answer, the GET after a conflict (newest wins silently,
    /// one retry) and the adoption's carry-over.</summary>
    public class AccountSavePlanTests
    {
        const long T = 1_800_000_000_000;
        const long BigRevision = 1_800_000_000_123;   // revisions start at the time in ms: far above int.MaxValue

        static AccountStart Start(long status, long? updated = T, long? revision = BigRevision, bool readable = true, long? device = T, long lastDevice = T, long lastServer = T, long skew = 0, bool taken = false) =>
            AccountSavePlan.Start(status, updated, revision, readable, device, lastDevice, lastServer, skew, taken);

        static void Expect(AccountStart s, SyncAction action, bool uploads, StartNote note, long baseRevision) =>
            Assert.That((s.Answer.Action, s.Answer.UploadsAllowed, s.Answer.Note, s.BaseRevision), Is.EqualTo((action, uploads, note, baseRevision)));

        [Test] public void StartWithNoServerCopyUploadsWithBaseZero() => Expect(Start(404, null, null), SyncAction.Upload, true, StartNote.None, 0);
        [Test] public void StartWithANewerServerCopyTakesItAndKeepsItsRevision() => Expect(Start(200, T + 5), SyncAction.TakeServer, true, StartNote.None, BigRevision);
        [Test] public void StartWithANewerDeviceUploadsOverTheSeenRevision() => Expect(Start(200, T, device: T + 9), SyncAction.Upload, true, StartNote.None, BigRevision);
        [Test] public void StartWithNothingNewDoesNothingButKnowsTheRevision() => Expect(Start(200), SyncAction.Nothing, true, StartNote.None, BigRevision);
        [Test] public void AFirstSignInTakesTheAccountsCopyWhateverTheTimes()
        {
            Expect(Start(200, T + 100, device: T + 50, lastDevice: 0, lastServer: 0), SyncAction.TakeServer, true, StartNote.None, BigRevision);
            Expect(Start(200, T + 50, device: T + 100, lastDevice: 0, lastServer: 0), SyncAction.TakeServer, true, StartNote.None, BigRevision);
            Expect(Start(200, T + 100, device: T + 50, lastDevice: 0, lastServer: 0, skew: 3_600_000), SyncAction.TakeServer, true, StartNote.None, BigRevision);
            Expect(Start(200, T, device: null, lastDevice: 0, lastServer: 0), SyncAction.TakeServer, true, StartNote.None, BigRevision);
        }

        /// <summary>Standing rule (docs/decisions.md 2026-12-12, user): whatever the device holds and whatever the clocks say, a device that never synced with the account does not upload over its copy.</summary>
        [Test] public void AFirstSignInNeverUploadsOverAnExistingAccountCopy()
        {
            foreach (var device in new long?[] { null, 1, T - 1_000_000, T, T + 1, T + 1_000_000_000 })
            foreach (var skew in new long[] { -3_600_000, 0, 3_600_000 })
            foreach (var taken in new[] { false, true })
            foreach (var readable in new[] { false, true })
            {
                var a = Start(200, T, BigRevision, readable, device, 0, 0, skew, taken).Answer;
                Assert.That(a.Action, Is.Not.EqualTo(SyncAction.Upload), $"device {device}, skew {skew}, taken {taken}, readable {readable}");
                if (a.Action == SyncAction.Nothing) Assert.That(a.UploadsAllowed, Is.False, "a copy it cannot take is never overwritten either");
            }
            Expect(Start(200, null, BigRevision, device: T, lastDevice: 0, lastServer: 0), SyncAction.Nothing, false, StartNote.AnswerUnreadable, BigRevision);
        }

        [Test] public void AFirstSignInToAnAccountWithoutASaveUploadsTheDevices() =>
            Expect(Start(404, null, null, device: T, lastDevice: 0, lastServer: 0), SyncAction.Upload, true, StartNote.None, 0);

        [Test] public void SigningBackInOnTheSameDeviceLetsTheNewestWin()
        {
            Expect(Start(200, T + 100, device: T + 50, lastDevice: T, lastServer: T), SyncAction.TakeServer, true, StartNote.None, BigRevision);
            Expect(Start(200, T + 50, device: T + 100, lastDevice: T, lastServer: T), SyncAction.Upload, true, StartNote.None, BigRevision);
            Expect(Start(200, T, device: T + 100, lastDevice: T, lastServer: T), SyncAction.Upload, true, StartNote.None, BigRevision);
        }
        [Test] public void StartWithoutXRevisionUploadsNothing() => Expect(Start(200, T + 5, null), SyncAction.Nothing, false, StartNote.AnswerUnreadable, 0);
        [Test] public void StartWithACopyTheReaderRefusesUploadsNothing() => Expect(Start(200, T + 5, readable: false), SyncAction.Nothing, false, StartNote.ServerCopyRefused, BigRevision);
        [Test] public void StartTakesTheServerCopyOnlyOnce() => Expect(Start(200, T + 5, taken: true), SyncAction.Nothing, false, StartNote.AlreadyTaken, BigRevision);

        [TestCase(0L)] [TestCase(429L)] [TestCase(500L)] [TestCase(403L)]
        public void StartWithoutAnAnswerUploadsNothing(long status) => Expect(Start(status, null, null), SyncAction.Nothing, false, StartNote.GetFailed, 0);

        [Test]
        public void ARevisionAboveIntMaxIsKeptWhole()
        {
            const long beyond = 2_147_483_648L;
            Expect(Start(200, T, beyond, device: T + 1), SyncAction.Upload, true, StartNote.None, beyond);
            Assert.That(AccountSavePlan.AfterConflictGet(200, T, 9_007_199_254_740_991L, true, T + 1, 0, false).BaseRevision, Is.EqualTo(9_007_199_254_740_991L));
        }

        [Test] public void OnlyA401MeansSignedOut()
        {
            Assert.That(AccountSavePlan.SignedOut(401), Is.True);
            Assert.That(AccountSavePlan.SignedOut(403), Is.False);
            Assert.That(AccountSavePlan.SignedOut(0), Is.False);
        }

        [TestCase(200L, false, PutStep.Stored)] [TestCase(201L, false, PutStep.Stored)] [TestCase(201L, true, PutStep.Stored)]
        [TestCase(409L, false, PutStep.FetchServer)] [TestCase(409L, true, PutStep.WaitForSlot)]
        [TestCase(401L, false, PutStep.SignedOut)] [TestCase(401L, true, PutStep.SignedOut)]
        [TestCase(0L, false, PutStep.Failed)] [TestCase(429L, false, PutStep.Failed)] [TestCase(413L, false, PutStep.Failed)] [TestCase(503L, true, PutStep.Failed)] [TestCase(400L, false, PutStep.Failed)]
        public void AfterPut(long status, bool retry, PutStep step) => Assert.That(AccountSavePlan.AfterPut(status, retry), Is.EqualTo(step));

        static void Conflict(ConflictAnswer a, ConflictStep step, long baseRevision) => Assert.That((a.Step, a.BaseRevision), Is.EqualTo((step, baseRevision)));

        [Test] public void AfterAConflictANewerServerCopyIsTaken() => Conflict(AccountSavePlan.AfterConflictGet(200, T + 10, BigRevision, true, T, 0, false), ConflictStep.TakeServer, BigRevision);
        [Test] public void AfterAConflictANewerDevicePutsAgainWithTheServersRevision() => Conflict(AccountSavePlan.AfterConflictGet(200, T, BigRevision, true, T + 10, 0, false), ConflictStep.PutAgain, BigRevision);
        [Test]
        public void AfterAConflictTheServerCopyThatLosesIsKeptAsTheBackup()
        {
            Assert.IsTrue(AccountSavePlan.AfterConflictGet(200, T, BigRevision, true, T + 10, 0, false).KeepServerCopy, "the other device's copy goes under the backup key before the device's goes over it");
            Assert.IsFalse(AccountSavePlan.AfterConflictGet(200, T + 10, BigRevision, true, T, 0, false).KeepServerCopy, "the server's wins: the device's save is the one kept (TakeServer)");
            Assert.IsFalse(AccountSavePlan.AfterConflictGet(404, null, null, false, T, 0, false).KeepServerCopy, "no copy, nothing to keep");
            Assert.IsFalse(AccountSavePlan.AfterConflictGet(200, T, BigRevision, false, T + 10, 0, false).KeepServerCopy, "an unreadable copy is never taken anywhere");
        }

        [Test] public void AfterAConflictATieKeepsTheDevices() => Conflict(AccountSavePlan.AfterConflictGet(200, T, BigRevision, true, T, 0, false), ConflictStep.PutAgain, BigRevision);
        [Test] public void AfterAConflictTheSkewIsAddedToTheDevice()
        {
            Conflict(AccountSavePlan.AfterConflictGet(200, T + 10, BigRevision, true, T, 60_000, false), ConflictStep.PutAgain, BigRevision);   // the device clock runs a minute behind
            Conflict(AccountSavePlan.AfterConflictGet(200, T, BigRevision, true, T + 10, -60_000, false), ConflictStep.TakeServer, BigRevision);
        }
        [Test] public void AfterAConflictWithNoDeviceSaveTheServersIsTaken() => Conflict(AccountSavePlan.AfterConflictGet(200, T, BigRevision, true, null, 0, false), ConflictStep.TakeServer, BigRevision);
        [Test] public void AfterAConflictTheServerCopyIsTakenOnlyOnceAStart() => Conflict(AccountSavePlan.AfterConflictGet(200, T + 10, BigRevision, true, T, 0, true), ConflictStep.Stop, BigRevision);
        [Test] public void AfterAConflictAGoneCopyStartsAgainAtZero() => Conflict(AccountSavePlan.AfterConflictGet(404, null, null, false, T, 0, false), ConflictStep.PutAgain, 0);
        [Test] public void AfterAConflictACopyTheReaderRefusesStopsUploads()
        {
            Conflict(AccountSavePlan.AfterConflictGet(200, T + 10, BigRevision, false, T, 0, false), ConflictStep.Stop, 0);
            Conflict(AccountSavePlan.AfterConflictGet(200, null, BigRevision, true, T, 0, false), ConflictStep.Stop, 0);
            Conflict(AccountSavePlan.AfterConflictGet(200, T, null, true, T, 0, false), ConflictStep.Stop, 0);
        }
        [Test] public void AfterAConflictADeadTokenSignsOut() => Conflict(AccountSavePlan.AfterConflictGet(401, null, null, false, T, 0, false), ConflictStep.SignedOut, 0);

        [TestCase(0L)] [TestCase(429L)] [TestCase(500L)] [TestCase(503L)] [TestCase(400L)]
        public void AfterAConflictAFailedGetWaitsForTheNextSlot(long status) => Conflict(AccountSavePlan.AfterConflictGet(status, null, null, false, T, 0, false), ConflictStep.WaitForSlot, 0);

        /// <summary>A PUT that was stored but whose answer was lost makes the next one a conflict with the device's own text: nothing is loaded again and nothing sent.</summary>
        [Test] public void AfterAConflictTheDevicesOwnCopyOnTheServerIsNoConflict()
        {
            Conflict(AccountSavePlan.AfterConflictGet(200, T + 10, BigRevision, true, T, 0, false, true), ConflictStep.AlreadyThere, BigRevision);
            Conflict(AccountSavePlan.AfterConflictGet(200, T, BigRevision, true, T + 10, 0, true, true), ConflictStep.AlreadyThere, BigRevision);
        }

        [TestCase(200L, 7L, 9L, 7L)] [TestCase(200L, null, 9L, 9L)] [TestCase(404L, null, null, 0L)] [TestCase(0L, null, null, 0L)]
        public void TheGuestPutNamesTheRevisionTheStartSaw(long status, long? revision, long? updated, long names) => Assert.That(StartPlan.GuestBase(status, revision, updated), Is.EqualTo(names));

        [Test]
        public void TheWholeConflictLoopRetriesOnce()
        {
            // PUT (base seen at start) → 409 → GET → device newer → PUT again with the server's revision → 409 again → wait for the next slot
            Assert.That(AccountSavePlan.AfterPut(409, false), Is.EqualTo(PutStep.FetchServer));
            var after = AccountSavePlan.AfterConflictGet(200, T, BigRevision + 1, true, T + 5, 0, false);
            Conflict(after, ConflictStep.PutAgain, BigRevision + 1);
            Assert.That(AccountSavePlan.AfterPut(409, true), Is.EqualTo(PutStep.WaitForSlot));
        }

        [Test]
        public void AnAdoptionAlwaysCarriesTheGuestSyncOver()
        {
            Assert.That(AccountSavePlan.AfterAdoption(true, T - 3, T), Is.EqualTo(((long, long)?)(T - 3, T)));
            Assert.That(AccountSavePlan.AfterAdoption(false, T - 3, T), Is.Null, "the account had its own save: its own pair stays");
            Assert.That(AccountSavePlan.AfterAdoption(true, 0, 0), Is.EqualTo(((long, long)?)(1L, 1L)), "no guest pair: synced long ago, the newest wins");
        }

        [Test]
        public void AfterAnAdoptionTheSameSaveIsNotMovedAndOtherwiseTheNewestWins()
        {
            var (device, server) = AccountSavePlan.AfterAdoption(true, T - 3, T).Value;
            Expect(Start(200, T, BigRevision, device: T - 3, lastDevice: device, lastServer: server), SyncAction.Nothing, true, StartNote.None, BigRevision);
            Expect(Start(200, T, BigRevision, device: T + 60_000, lastDevice: device, lastServer: server), SyncAction.Upload, true, StartNote.None, BigRevision);
            (device, server) = AccountSavePlan.AfterAdoption(true, 0, 0).Value;
            Expect(Start(200, T, BigRevision, device: T + 60_000, lastDevice: device, lastServer: server), SyncAction.Upload, true, StartNote.None, BigRevision);
            Expect(Start(200, T + 60_000, BigRevision, device: T, lastDevice: device, lastServer: server), SyncAction.TakeServer, true, StartNote.None, BigRevision);
        }

        // ---- One device, several copies: a pair made before another copy was taken counts as never synced (SyncDecision.LastSync)

        /// <summary>A small model of the device: its save's written time, the copies taken so far, and each owner's pair with the count it was made at (CloudMemory does this in PlayerPrefs).</summary>
        sealed class Device
        {
            public long? Written;
            public long Taken;
            readonly System.Collections.Generic.Dictionary<long, (long d, long s, long t)> pairs = new();

            public (long d, long s) Pair(long owner) => pairs.TryGetValue(owner, out var p) ? SyncDecision.LastSync(p.d, p.s, p.t, Taken) : (0, 0);
            public void Remember(long owner, long d, long s) => pairs[owner] = (d, s, Taken);

            /// <summary>The start against <paramref name="owner"/>'s copy updated at <paramref name="server"/>; carries the action out like CloudSaveView.</summary>
            public SyncAction Start(long owner, long server, ref long serverUpdated)
            {
                var (d, s) = Pair(owner);
                var a = owner > 0 ? AccountSavePlan.Start(200, server, BigRevision, true, Written, d, s, 0, false).Answer.Action
                                  : StartPlan.Decide(200, server, true, Written, d, s, 0, false).Action;
                if (a == SyncAction.TakeServer) { Taken++; Written = server; Remember(owner, server, server); }
                if (a == SyncAction.Upload) { serverUpdated = Written.Value + 1; Remember(owner, Written.Value, serverUpdated); }
                return a;
            }
        }

        /// <summary>Standing rule: sign in A, play, sign out; sign in B (B's copy is taken); sign out; sign in A again: A's copy wins again, B's game never goes over A's save.</summary>
        [Test]
        public void AToBToANeverWritesBsGameOverAsSave()
        {
            const long A = 1, B = 2;
            var dev = new Device { Written = T };
            long a = T - 100, b = T + 50, guest = 0;
            Assert.That(dev.Start(A, a, ref a), Is.EqualTo(SyncAction.TakeServer), "first sign-in to A: A's copy wins");
            dev.Written = T + 100;                                                    // play as A
            Assert.That(dev.Start(A, a, ref a), Is.EqualTo(SyncAction.Upload));        // A's copy now holds it
            var aSaved = a;
            dev.Start(0, guest = T - 500, ref guest);                                 // signed out: the guest save
            Assert.That(dev.Start(B, b, ref b), Is.EqualTo(SyncAction.TakeServer), "first sign-in to B: B's copy wins");
            dev.Start(0, guest, ref guest);
            Assert.That(dev.Start(A, aSaved, ref a), Is.EqualTo(SyncAction.TakeServer), "back to A: A's copy is taken, not overwritten");
            Assert.That(a, Is.EqualTo(aSaved), "A's server copy was never written by B's game");
        }

        [Test]
        public void WithoutTheCountTheOldPairWouldHaveUploaded() =>
            Assert.That(SyncDecision.AtStart(T + 50, T + 100, T + 101, T + 101), Is.EqualTo(SyncAction.Upload), "why the count exists: the device save changed (B's game), A's copy did not");

        /// <summary>Guest, then A (A's copy is taken), then guest again: the guest pair is behind, so the newest of the two wins instead of a blind upload over the guest copy.</summary>
        [Test]
        public void GuestToAToGuestLetsTheNewestWin()
        {
            const long A = 1;
            var dev = new Device { Written = T };
            long guest = T - 1, a = T + 1000;
            Assert.That(dev.Start(0, guest, ref guest), Is.EqualTo(SyncAction.Upload));
            Assert.That(dev.Start(A, a, ref a), Is.EqualTo(SyncAction.TakeServer));
            Assert.That(dev.Pair(0), Is.EqualTo((0L, 0L)), "made before A's copy was taken");
            Assert.That(dev.Start(0, guest, ref guest), Is.EqualTo(SyncAction.Upload), "A's game is newer than the guest copy");
            var older = new Device { Written = T };
            long g2 = T + 5000, a2 = T + 1000;
            older.Remember(0, T, T);                                                   // the guest copy was synced, then played on elsewhere
            Assert.That(older.Start(A, a2, ref a2), Is.EqualTo(SyncAction.TakeServer));
            Assert.That(older.Start(0, g2, ref g2), Is.EqualTo(SyncAction.TakeServer), "the guest copy is newer than A's game: it comes back");
        }
    }
}
