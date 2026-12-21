using System;
using System.Globalization;
using GD.Core.View;
using UnityEngine;

namespace GD.Features.CloudSave.View
{
    /// <summary>What CloudSave remembers in PlayerPrefs, none of it secret: the last sync of each server copy (the device's written time and the server's updated time when both were last the same)
    /// and the clock difference (the server's minus the device's) the last answer showed. Owner 0 is the guest save; an account's pair is kept under its user id and stays after sign-out and 401,
    /// so signing back in on this device gets the usual check (an account this device never synced with: 0, 0, and its copy wins: <see cref="Sim.AccountSavePlan"/>).
    /// Each pair also keeps the count of copies taken on this device when it was made (<see cref="CopyTaken"/>); a pair from before the last copy taken reads as 0, 0 (<see cref="Sim.SyncDecision.LastSync"/>),
    /// so another account's game, or the guest's, never goes over a copy as if it were that copy's own. Nothing is kept in the Editor.</summary>
    static class CloudMemory
    {
        const string Skew = "gd.cloud.skew", Taken = "gd.cloud.taken";

        static string DeviceName(long owner) => owner > 0 ? "gd.cloud.account." + owner.ToString(CultureInfo.InvariantCulture) + ".device" : "gd.cloud.device";
        static string ServerName(long owner) => owner > 0 ? "gd.cloud.account." + owner.ToString(CultureInfo.InvariantCulture) + ".server" : "gd.cloud.server";
        static string TakenName(long owner) => owner > 0 ? "gd.cloud.account." + owner.ToString(CultureInfo.InvariantCulture) + ".taken" : "gd.cloud.taken.guest";

        /// <summary>The pair to decide with: (0, 0) when none, or when it was made before the last copy taken on this device.</summary>
        public static (long device, long server) LastSync(long owner) => Sim.SyncDecision.LastSync(Read(DeviceName(owner)), Read(ServerName(owner)), Read(TakenName(owner)), Read(Taken));

        /// <summary>The guest's pair as it was kept, however old (an adoption carries it over: <see cref="Sim.AccountSavePlan.AfterAdoption"/>).</summary>
        public static (long device, long server) GuestPair => (Read(DeviceName(0)), Read(ServerName(0)));

        /// <summary>The server time of the last sync with this owner's copy, for the screen.</summary>
        public static long ServerUpdated(long owner) => Read(ServerName(owner));

        /// <summary>A server copy is about to replace the device save: every pair made until now stops describing it.</summary>
        public static void CopyTaken()
        {
            if (!DeviceSave.Enabled) return;
            PlayerPrefs.SetString(Taken, (Read(Taken) + 1).ToString(CultureInfo.InvariantCulture));
            PlayerPrefs.Save();
        }
        public static long SkewMs => Read(Skew);

        public static void Remember(long owner, long deviceMs, long serverUpdated)
        {
            if (!DeviceSave.Enabled) return;
            PlayerPrefs.SetString(DeviceName(owner), deviceMs.ToString(CultureInfo.InvariantCulture));
            PlayerPrefs.SetString(ServerName(owner), serverUpdated.ToString(CultureInfo.InvariantCulture));
            PlayerPrefs.SetString(TakenName(owner), Read(Taken).ToString(CultureInfo.InvariantCulture));
            PlayerPrefs.Save();
        }

        /// <summary>The server's clock minus the device's, from the updated time of an answer that came just now (to the accuracy of one round trip).</summary>
        public static void LearnSkew(long serverUpdated)
        {
            if (DeviceSave.Enabled) PlayerPrefs.SetString(Skew, (serverUpdated - DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()).ToString(CultureInfo.InvariantCulture));
        }

        /// <summary>A server time as the player's clock shows it ("2026-12-12 14:03"); null for none.</summary>
        public static string Shown(long serverUpdated)
        {
            if (serverUpdated <= 0) return null;
            try { return DateTimeOffset.FromUnixTimeMilliseconds(serverUpdated).ToLocalTime().ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture); }
            catch (ArgumentOutOfRangeException) { return null; }
        }

        /// <summary>A stored whole number (a time in ms), 0 when it is missing or broken; the clock difference may be negative.</summary>
        static long Read(string name) => DeviceSave.Enabled && long.TryParse(PlayerPrefs.GetString(name, "0"), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var n) ? n : 0;
    }
}
