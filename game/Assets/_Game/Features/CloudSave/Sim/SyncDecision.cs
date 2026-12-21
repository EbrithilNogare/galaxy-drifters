namespace GD.Features.CloudSave.Sim
{
    public enum SyncAction { Nothing, Upload, TakeServer }

    /// <summary>What the game does at start, once it knows the device save and the server's copy. Times are unix milliseconds: the device's from the device clock, the server's the <c>updated</c> it answered.
    /// "Last sync" is the pair remembered when the two copies were last the same: the device's written time and the server's updated time of that moment (0, 0: never).
    /// <para>The user decided (decisions.md): the newer copy wins, silently. When both changed since the last sync the two clocks are compared; <paramref name="skewMs"/> is the server's clock minus the device's
    /// as the last answer showed (0: unknown), added to the device time first, so a device clock that runs an hour behind does not lose to a copy that is really older.</para></summary>
    public static class SyncDecision
    {
        /// <param name="deviceWrittenMs">When the device save was written; null: the device has none.</param>
        /// <param name="serverUpdatedMs">When the server's copy was written; null: the server has none.</param>
        public static SyncAction AtStart(long? deviceWrittenMs, long lastSyncDeviceMs, long lastSyncServerUpdated, long? serverUpdatedMs, long skewMs = 0)
        {
            if (serverUpdatedMs == null) return deviceWrittenMs == null ? SyncAction.Nothing : SyncAction.Upload;   // no copy up there: send ours
            if (deviceWrittenMs == null) return SyncAction.TakeServer;                                               // nothing here: take theirs
            var deviceChanged = DeviceChanged(deviceWrittenMs.Value, lastSyncDeviceMs);
            var serverChanged = serverUpdatedMs.Value > lastSyncServerUpdated;
            if (!serverChanged) return deviceChanged ? SyncAction.Upload : SyncAction.Nothing;
            if (!deviceChanged) return SyncAction.TakeServer;
            return serverUpdatedMs.Value > deviceWrittenMs.Value + skewMs ? SyncAction.TakeServer : SyncAction.Upload;   // both changed: the newer wins (a tie keeps the device's)
        }

        /// <summary>The last sync to decide with. Each pair is remembered with the count of copies this device had taken from a server by then (guest and accounts alike); a pair whose count
        /// is behind the count now was made before another copy replaced the device save (another account's, the guest's), so it no longer describes it: (0, 0), never synced.</summary>
        public static (long device, long server) LastSync(long deviceMs, long serverUpdated, long takenAt, long takenNow) => takenAt < takenNow ? (0, 0) : (deviceMs, serverUpdated);

        /// <summary>Whether the device save is not the one last synced. A device time of 0 or less (the time was never stored) counts as changed: nothing proves the save is the synced one.</summary>
        public static bool DeviceChanged(long deviceWrittenMs, long lastSyncDeviceMs) => deviceWrittenMs <= 0 || deviceWrittenMs != lastSyncDeviceMs;
    }
}
