namespace GD.Features.CloudSave.Sim
{
    /// <summary>What the start answer needs the game to tell the player's log (never shown to the player).</summary>
    public enum StartNote { None, GetFailed, AnswerUnreadable, ServerCopyRefused, AlreadyTaken, LateServerCopy }

    /// <summary>What the game does with the answer of the first GET: the action, whether this session may upload at all, and the note for the log.</summary>
    public readonly struct StartAnswer
    {
        public SyncAction Action { get; }
        /// <summary>False: nothing is uploaded this session (no schedule upload, no upload on leaving). A blind PUT could overwrite a newer copy that the game could not look at.</summary>
        public bool UploadsAllowed { get; }
        public StartNote Note { get; }

        public StartAnswer(SyncAction action, bool uploadsAllowed, StartNote note) { Action = action; UploadsAllowed = uploadsAllowed; Note = note; }
    }

    /// <summary>The whole tree of the start: the GET's answer, the server copy as the reader sees it, and <see cref="SyncDecision"/>. Pure, so every branch is tested.
    /// <list type="bullet">
    /// <item>404: the server has nothing: <see cref="SyncDecision.AtStart"/> says upload (a device save exists) or nothing; uploads are allowed.</item>
    /// <item>200 and a copy the game reads: <see cref="SyncDecision.AtStart"/> decides, uploads are allowed.</item>
    /// <item>200 and a copy the reader refuses (broken, too big, a format of a newer build): it is kept as it is, never taken and never overwritten this session.</item>
    /// <item>Any other answer or none (offline, 429, 5xx, timeout, 401/403): nothing is known about the server copy, so nothing is uploaded this session.</item>
    /// </list>
    /// If the server copy was already taken this start (the reload came back to TakeServer) it is not taken again and nothing is uploaded: something is wrong, the loop stops.</summary>
    public static class StartPlan
    {
        /// <summary>True when the device's save is about to go over a server copy that changed since this device last synced (another device wrote it): the game keeps that copy as its backup,
        /// so the rule "the newest wins" loses nothing (the device's own save is kept the same way when the server's wins). A copy this device uploaded itself is no loss.</summary>
        public static bool ServerCopyLost(SyncAction action, bool serverReadable, long? serverUpdatedMs, long lastSyncServerUpdated) =>
            action == SyncAction.Upload && serverReadable && serverUpdatedMs.HasValue && serverUpdatedMs.Value != lastSyncServerUpdated;

        /// <summary>The revision the next PUT of the guest save names (X-Base-Revision): the one the start's 200 answered (its updated time for a server that sends none), 0 when there is no copy.</summary>
        public static long GuestBase(long status, long? revision, long? updatedMs) => status == 200 ? revision ?? updatedMs ?? 0 : 0;

        /// <summary>A start GET asked again after a failed one (<paramref name="late"/>) never takes the server copy: a reload would drop what was played since. A 200 then means keep playing and upload nothing this session (the next start decides); a 404 or a failure is left as decided.</summary>
        public static StartAnswer Late(StartAnswer answer, long status, bool late) =>
            late && status == 200 ? new StartAnswer(SyncAction.Nothing, false, StartNote.LateServerCopy) : answer;

        /// <param name="status">The HTTP status of the GET; 0 or less when no answer came.</param>
        /// <param name="serverUpdatedMs">X-Updated of a 200; null when it was missing or not a number.</param>
        /// <param name="serverReadable">The bytes of a 200 are UTF-8, within the limit and a save <c>Save.Read</c> accepts (<see cref="SaveWire.TryDecode"/>).</param>
        public static StartAnswer Decide(long status, long? serverUpdatedMs, bool serverReadable, long? deviceWrittenMs, long lastSyncDeviceMs, long lastSyncServerUpdated, long skewMs, bool alreadyTookServerCopy)
        {
            if (status == 404) return new StartAnswer(SyncDecision.AtStart(deviceWrittenMs, lastSyncDeviceMs, lastSyncServerUpdated, null, skewMs), true, StartNote.None);
            if (status != 200) return new StartAnswer(SyncAction.Nothing, false, StartNote.GetFailed);
            if (serverUpdatedMs == null) return new StartAnswer(SyncAction.Nothing, false, StartNote.AnswerUnreadable);
            if (!serverReadable) return new StartAnswer(SyncAction.Nothing, false, StartNote.ServerCopyRefused);
            var action = SyncDecision.AtStart(deviceWrittenMs, lastSyncDeviceMs, lastSyncServerUpdated, serverUpdatedMs, skewMs);
            if (action == SyncAction.TakeServer && alreadyTookServerCopy) return new StartAnswer(SyncAction.Nothing, false, StartNote.AlreadyTaken);
            return new StartAnswer(action, true, StartNote.None);
        }
    }
}
