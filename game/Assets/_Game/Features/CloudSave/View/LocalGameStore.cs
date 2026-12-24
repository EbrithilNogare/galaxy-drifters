using System.Globalization;
using GD.Core.Sim;
using GD.Core.View;
using GD.Features.CloudSave.Sim;
using UnityEngine;

namespace GD.Features.CloudSave.View
{
    /// <summary>The device's storage behind <see cref="LocalGame"/>: the mark that the device save is an account's, the guest game set aside at the sign-in (text, time, older copy), and per account a game that never reached
    /// the server. The mark is written with the sign-in and removed with the swap, each in one PlayerPrefs.Save, so a game closed in between finishes the sign-out at its next start. Never logs a save or a user.</summary>
    static class LocalGameStore
    {
        const string MarkName = "gd.local.mark", TextName = "gd.local.save", WrittenName = "gd.local.save.at", BackupName = "gd.local.save.backup";

        static string Unsent(long user) => "gd.unsent." + user.ToString(CultureInfo.InvariantCulture);

        static bool Marked => PlayerPrefs.HasKey(MarkName);
        static LocalMark Mark
        {
            get => LocalMark.Read(PlayerPrefs.GetString(MarkName, ""));
            set => PlayerPrefs.SetString(MarkName, value.ToString());
        }

        /// <summary>Right before the sign-in is kept: this device's game goes aside. Saved to disk by the caller, together with the sign-in.</summary>
        public static void SetAside(SignedIn signedIn)
        {
            if (!DeviceSave.Enabled || Marked) return;   // marked: a sign-out has not swapped yet, the game aside is the right one
            var text = DeviceSave.Text;
            var kept = LocalGame.AtSignIn(signedIn.Adopted, signedIn.HasSave, text != null);
            var guest = CloudMemory.LastSync(0);
            Mark = new LocalMark(signedIn.UserId, kept, guest.device > 0 || guest.server > 0);
            if (kept == LocalKept.NewGame) return;
            PlayerPrefs.SetString(TextName, text);
            Number(WrittenName, DeviceSave.WrittenMs ?? 0);
            if (DeviceSave.BackupText != null) PlayerPrefs.SetString(BackupName, DeviceSave.BackupText);
        }

        /// <summary>The account's server copy equals the device save now.</summary>
        public static void Stored() => Change(LocalGame.AfterStored(Mark.Kept));

        /// <summary>The account's server copy is about to replace the device save.</summary>
        public static void Taken() => Change(LocalGame.AfterTaken(Mark.Kept));

        /// <summary>The account is deleted: nothing of its game is kept on this device.</summary>
        public static void AccountDeleted()
        {
            if (DeviceSave.Enabled && Marked) Mark = new LocalMark(0, Mark.Kept, Mark.GuestSynced);
        }

        static void Change(LocalKept kept)
        {
            if (!DeviceSave.Enabled || !Marked || kept == Mark.Kept) return;
            Mark = Mark.With(kept);
            if (kept == LocalKept.NewGame) DropAside();
            PlayerPrefs.Save();
        }

        /// <summary>Makes the device save the one of who is signed in (<paramref name="user"/>, 0: nobody); true when it was replaced and the game starts again from it.</summary>
        public static bool Settle(long user, SaveRules rules)
        {
            var unsent = user > 0 ? PlayerPrefs.GetString(Unsent(user), "") : "";
            switch (LocalGame.Next(user > 0, Marked, LocalGame.Readable(unsent, rules)))
            {
                case LocalStep.MarkAccount:   // signed in by a build that set nothing aside
                    Mark = new LocalMark(user, LocalKept.NewGame, false);
                    PlayerPrefs.Save();
                    return false;
                case LocalStep.GiveBack:
                    GiveBack(rules);
                    return true;
                case LocalStep.TakeUnsent:
                    TakeUnsent(user, unsent);
                    return true;
                default: return false;
            }
        }

        static void GiveBack(SaveRules rules)
        {
            var mark = Mark;
            var back = LocalGame.GiveBack(mark.Kept, PlayerPrefs.GetString(TextName, ""), PlayerPrefs.GetString(BackupName, ""), rules);
            var written = Number(WrittenName);
            var last = CloudMemory.LastSync(mark.User);
            var guest = back.Text != null && mark.GuestSynced ? CloudMemory.GuestPair : (0, 0);
            CloudMemory.CopyTaken();   // the pairs until now describe a save this device no longer plays: the account's copy wins at its next sign-in
            CloudMemory.Remember(0, guest.device, guest.server);
            if (LocalGame.KeepUnsent(mark.User, DeviceSave.Text, DeviceSave.WrittenMs, last.device))
            {
                var name = Unsent(mark.User);
                PlayerPrefs.SetString(name, DeviceSave.Text);
                Number(name + ".at", DeviceSave.WrittenMs ?? 0);
                Number(name + ".device", last.device);
                Number(name + ".server", last.server);
                Debug.Log("cloud save: the account's last changes wait on this device for its next sign-in");
            }
            PlayerPrefs.DeleteKey(MarkName);
            DropAside();
            if (back.Broken) Debug.LogWarning("the game kept from before the sign-in is not a save this game reads: starting a new game");
            else Debug.Log(back.Text != null ? "this device's own game is back" : "a new game after the sign-out");
            DeviceSave.Swap(back.Text, written, back.Backup);   // the one PlayerPrefs.Save of all this
        }

        /// <summary>The game this account left here unsent is the device save again, with its last sync: the usual check decides against the server's copy.</summary>
        static void TakeUnsent(long user, string text)
        {
            var name = Unsent(user);
            long written = Number(name + ".at"), device = Number(name + ".device"), server = Number(name + ".server");
            CloudMemory.CopyTaken();
            CloudMemory.Remember(user, device, server);
            foreach (var part in new[] { "", ".at", ".device", ".server" }) PlayerPrefs.DeleteKey(name + part);
            Debug.Log("cloud save: the account's unsent changes are back");
            DeviceSave.Swap(text, written, DeviceSave.Text ?? DeviceSave.BackupText);
        }

        static void DropAside()
        {
            PlayerPrefs.DeleteKey(TextName);
            PlayerPrefs.DeleteKey(WrittenName);
            PlayerPrefs.DeleteKey(BackupName);
        }

        static void Number(string name, long value) => PlayerPrefs.SetString(name, value.ToString(CultureInfo.InvariantCulture));   // PlayerPrefs has no 64-bit number

        static long Number(string name) => long.TryParse(PlayerPrefs.GetString(name, ""), NumberStyles.None, CultureInfo.InvariantCulture, out var n) ? n : 0;
    }
}
