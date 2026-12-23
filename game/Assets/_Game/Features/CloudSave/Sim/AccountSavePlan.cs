namespace GD.Features.CloudSave.Sim
{
    /// <summary>What the start of the account save decides: the guest save's <see cref="StartAnswer"/>, and the revision the next PUT names (X-Base-Revision).</summary>
    public readonly struct AccountStart
    {
        public StartAnswer Answer { get; }
        /// <summary>The revision of the server copy this device has now seen; 0 when the server has none (a PUT then creates it).</summary>
        public long BaseRevision { get; }

        public AccountStart(StartAnswer answer, long baseRevision) { Answer = answer; BaseRevision = baseRevision; }
    }

    /// <summary>The next step after a PUT of the account save.</summary>
    public enum PutStep { Stored, FetchServer, WaitForSlot, SignedOut, Failed }

    /// <summary>The next step after the GET that follows a conflict.</summary>
    public enum ConflictStep { TakeServer, PutAgain, WaitForSlot, Stop, SignedOut, AlreadyThere }

    public readonly struct ConflictAnswer
    {
        public ConflictStep Step { get; }
        /// <summary>For <see cref="ConflictStep.PutAgain"/>: the revision to name (the server's, 0 when its copy is gone).</summary>
        public long BaseRevision { get; }
        /// <summary>For <see cref="ConflictStep.PutAgain"/> over a copy another device wrote: the game keeps that copy on this device as its backup before it goes over it (the newest wins, nothing is lost).</summary>
        public bool KeepServerCopy { get; }

        public ConflictAnswer(ConflictStep step, long baseRevision, bool keepServerCopy = false) { Step = step; BaseRevision = baseRevision; KeepServerCopy = keepServerCopy; }
    }

    /// <summary>The account save (docs/architecture.md → Server → Account save): the same rules as the guest save, plus the revision that keeps two devices from overwriting each other unseen.
    /// The guest save has a revision too: what follows a PUT (<see cref="AfterPut"/>, <see cref="AfterConflictGet"/>) is the same for both.
    /// Between devices the newest copy wins silently (docs/decisions.md 2026-12-12), as for guest saves: nothing is asked of the player. Pure; every branch is tested.
    /// <list type="bullet">
    /// <item>Start: GET with the token, then <see cref="StartPlan"/> as for the guest save; a 200 without X-Revision is an answer the game cannot use (nothing is uploaded).
    /// The first start after this device signed in to an account it never synced with (no last sync for it: 0, 0) takes the account's copy when there is one, whatever the times:
    /// a first sign-in never uploads over an existing account copy (docs/decisions.md 2026-12-12); the device's game goes under the backup key as with every copy taken.</item>
    /// <item>Upload: PUT with X-Base-Revision = the last revision seen. 409: GET the server copy, then the newest wins (its updated against the device's written time plus the clock difference):
    /// the server's → take it; the device's → PUT again with the server's revision, once; a second 409 waits for the next regular slot. A server copy that is the device save itself
    /// (a PUT was stored but its answer was lost) is no conflict.</item>
    /// <item>401 anywhere: the token is dead; the game drops it and goes back to the guest save.</item>
    /// </list></summary>
    public static class AccountSavePlan
    {
        /// <param name="revision">X-Revision of a 200; null when it was missing or not a number.</param>
        public static AccountStart Start(long status, long? serverUpdatedMs, long? revision, bool serverReadable, long? deviceWrittenMs, long lastSyncDeviceMs, long lastSyncServerUpdated, long skewMs, bool alreadyTookServerCopy)
        {
            if (status == 200 && revision == null) return new AccountStart(new StartAnswer(SyncAction.Nothing, false, StartNote.AnswerUnreadable), 0);
            var neverSynced = lastSyncDeviceMs <= 0 && lastSyncServerUpdated <= 0;
            var device = status == 200 && neverSynced ? null : deviceWrittenMs;   // the account's copy wins: as if this device had none
            var answer = StartPlan.Decide(status, serverUpdatedMs, serverReadable, device, lastSyncDeviceMs, lastSyncServerUpdated, skewMs, alreadyTookServerCopy);
            return new AccountStart(answer, status == 200 ? revision.Value : 0);
        }

        /// <summary>Whether an answer says the token is dead (401 signed_out).</summary>
        public static bool SignedOut(long status) => status == 401;

        /// <param name="wasRetry">This PUT was the one sent again after a conflict.</param>
        public static PutStep AfterPut(long status, bool wasRetry)
        {
            if (status == 200 || status == 201) return PutStep.Stored;
            if (status == 409) return wasRetry ? PutStep.WaitForSlot : PutStep.FetchServer;
            if (status == 401) return PutStep.SignedOut;
            return PutStep.Failed;
        }

        /// <summary>The GET after a 409 has answered: who wins. A copy the reader refuses (or an answer without its numbers) stops uploads for this session, as at start: it is never overwritten blindly.</summary>
        /// <param name="sameAsDevice">The server copy's text is the device save's.</param>
        public static ConflictAnswer AfterConflictGet(long status, long? serverUpdatedMs, long? revision, bool serverReadable, long? deviceWrittenMs, long skewMs, bool alreadyTookServerCopy, bool sameAsDevice = false)
        {
            if (status == 401) return new ConflictAnswer(ConflictStep.SignedOut, 0);
            if (status == 404) return new ConflictAnswer(ConflictStep.PutAgain, 0);   // the copy is gone: a new one starts
            if (status != 200) return new ConflictAnswer(ConflictStep.WaitForSlot, 0);
            if (serverUpdatedMs == null || revision == null || !serverReadable) return new ConflictAnswer(ConflictStep.Stop, 0);
            if (sameAsDevice) return new ConflictAnswer(ConflictStep.AlreadyThere, revision.Value);
            var serverNewer = deviceWrittenMs == null || serverUpdatedMs.Value > deviceWrittenMs.Value + skewMs;   // a tie keeps the device's, as SyncDecision does
            if (serverNewer) return new ConflictAnswer(alreadyTookServerCopy ? ConflictStep.Stop : ConflictStep.TakeServer, revision.Value);
            return new ConflictAnswer(ConflictStep.PutAgain, revision.Value, true);   // the second PUT: AfterPut makes its 409 wait; the copy it goes over stays here as the backup
        }

        /// <summary>The account's last sync to keep after a sign-in, or null to keep the one this device has for the account. After an adoption the account's copy is this device's own guest copy,
        /// so the guest's pair carries over (as it is, even from before a copy was taken) and the usual check runs: the same save is neither taken back nor sent again, and otherwise the newest wins.
        /// With no guest pair at all it is (1, 1): synced long ago, so both count as changed and the newest wins too, never "the account's copy wins".</summary>
        public static (long device, long server)? AfterAdoption(bool adopted, long guestSyncDeviceMs, long guestSyncServerUpdated)
        {
            if (!adopted) return null;
            return guestSyncDeviceMs > 0 || guestSyncServerUpdated > 0 ? (guestSyncDeviceMs, guestSyncServerUpdated) : (1, 1);
        }
    }
}
