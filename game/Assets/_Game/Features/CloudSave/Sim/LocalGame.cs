using System;
using System.Globalization;
using GD.Core.Sim;

namespace GD.Features.CloudSave.Sim
{
    /// <summary>What a sign-out gives back: a new game; the guest game set aside; or the guest game, but only until the account has it (Pending: an account with no save yet, which this device's game is about to fill).</summary>
    public enum LocalKept { NewGame, Guest, Pending }

    /// <summary>What the device must do before it syncs, so that the device save belongs to who is signed in.</summary>
    public enum LocalStep { Stay, MarkAccount, GiveBack, TakeUnsent }

    /// <summary>The mark on the device while its save belongs to an account: whose (0: a deleted account, nothing of it is kept), what a sign-out gives back, and whether the guest's last sync still described the guest game at the sign-in.
    /// Written as "7 Guest 1".</summary>
    public readonly struct LocalMark
    {
        public long User { get; }
        public LocalKept Kept { get; }
        public bool GuestSynced { get; }

        public LocalMark(long user, LocalKept kept, bool guestSynced) { User = user; Kept = kept; GuestSynced = guestSynced; }

        public LocalMark With(LocalKept kept) => new LocalMark(User, kept, GuestSynced);

        public override string ToString() => User.ToString(CultureInfo.InvariantCulture) + " " + Kept + " " + (GuestSynced ? "1" : "0");

        /// <summary>The mark in <paramref name="text"/>. One that cannot be read still says that the save is an account's: the guest game is looked for.</summary>
        public static LocalMark Read(string text)
        {
            var parts = (text ?? "").Split(' ');
            if (parts.Length == 3 && long.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out var user) && (parts[2] == "0" || parts[2] == "1"))
                foreach (var kept in new[] { LocalKept.NewGame, LocalKept.Guest, LocalKept.Pending })
                    if (kept.ToString() == parts[1]) return new LocalMark(user, kept, parts[2] == "1");
            return new LocalMark(0, LocalKept.Guest, false);
        }
    }

    /// <summary>The game set aside, as a sign-out finds it.</summary>
    public readonly struct LocalReturn
    {
        /// <summary>The save to play; null: a new game.</summary>
        public string Text { get; }
        /// <summary>The older copy that goes with it; null: none.</summary>
        public string Backup { get; }
        /// <summary>A guest game was expected and there is none this game reads: one warning.</summary>
        public bool Broken { get; }

        public LocalReturn(string text, string backup, bool broken) { Text = text; Backup = backup; Broken = broken; }
    }

    /// <summary>Which game follows a sign-in and a sign-out (docs/design/12-save.md → Sync): signing in sets this device's own game aside, signing out gives it back, and an account's game is never playable signed out.
    /// Pure functions; the View (LocalGameStore) only reads and writes the device's storage.</summary>
    public static class LocalGame
    {
        /// <summary>What a sign-out will give back, decided at the sign-in. A guest game the server moved into the account (<paramref name="adopted"/>) is the account's now.</summary>
        public static LocalKept AtSignIn(bool adopted, bool accountHasSave, bool deviceHasSave) =>
            adopted || !deviceHasSave ? LocalKept.NewGame : accountHasSave ? LocalKept.Guest : LocalKept.Pending;

        /// <summary>The account's copy on the server is this device's save now: a pending guest game has moved into the account.</summary>
        public static LocalKept AfterStored(LocalKept kept) => kept == LocalKept.Pending ? LocalKept.NewGame : kept;

        /// <summary>The account turned out to have a game (another device's), which replaces the device save: the guest game never moved.</summary>
        public static LocalKept AfterTaken(LocalKept kept) => kept == LocalKept.Pending ? LocalKept.Guest : kept;

        /// <param name="marked">The device save is marked as an account's.</param>
        /// <param name="unsent">This account left a game on this device that never reached the server.</param>
        public static LocalStep Next(bool signedIn, bool marked, bool unsent)
        {
            if (!signedIn) return marked ? LocalStep.GiveBack : LocalStep.Stay;
            if (!marked) return LocalStep.MarkAccount;
            return unsent ? LocalStep.TakeUnsent : LocalStep.Stay;
        }

        /// <summary>The game after a sign-out. A kept text this game does not read is not played: it stays as the older copy, unless the guest had one.</summary>
        public static LocalReturn GiveBack(LocalKept kept, string text, string backup, SaveRules rules)
        {
            if (kept == LocalKept.NewGame) return new LocalReturn(null, null, false);
            if (Readable(text, rules)) return new LocalReturn(text, Some(backup), false);
            return new LocalReturn(null, Some(backup) ?? Some(text), true);
        }

        /// <summary>Whether the account's game must be kept (not playable) for its next sign-in here: it changed since the account's last sync, so the server does not have it.</summary>
        public static bool KeepUnsent(long user, string text, long? writtenMs, long lastSyncDeviceMs) =>
            user > 0 && Some(text) != null && SyncDecision.DeviceChanged(writtenMs ?? 0, lastSyncDeviceMs);

        public static bool Readable(string text, SaveRules rules)
        {
            if (Some(text) == null) return false;
            try { Save.Read(text, rules); return true; }
            catch (FormatException) { return false; }
        }

        static string Some(string text) => string.IsNullOrEmpty(text) ? null : text;
    }
}
