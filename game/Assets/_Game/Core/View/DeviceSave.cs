using System;
using System.Globalization;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GD.Core.View
{
    /// <summary>The save on this device (docs/architecture.md → Rules → Save): the text of the save and the device time it was written (unix ms) live in PlayerPrefs, which on the web is IndexedDB.
    /// The game always saves here first; a feature that copies the save elsewhere (CloudSave) reads <see cref="Text"/> and <see cref="WrittenMs"/>, listens to <see cref="Changed"/> and, to put another
    /// save in place, calls <see cref="Replace"/>. Nothing here knows GameRoot or any feature. The Editor does not use it (its PlayerPrefs would leak from one test run into the next):
    /// set <see cref="Enabled"/> to try it there.</summary>
    public static class DeviceSave
    {
        /// <summary>The PlayerPrefs keys: the save, its device time, the backup (tests put the player's aside and back).</summary>
        public const string TextKey = "gd.save", WrittenKey = "gd.save.at", BackupKey = "gd.save.backup";

        static bool? enabled;
        static string text;
        static long? writtenMs;
        static bool loaded, reloading;
        static int holds;

        /// <summary>The save text changed (written or replaced); handlers must be removed when their object goes (the event is static).</summary>
        public static event Action Changed;

        /// <summary>False in the Editor unless a test turns it on: then there is no device save and nothing is written.</summary>
        public static bool Enabled { get => enabled ?? !Application.isEditor; set { enabled = value; loaded = false; } }

        /// <summary>The saved text, or null when there is none.</summary>
        public static string Text { get { Load(); return text; } }

        /// <summary>When <see cref="Text"/> was written, in unix milliseconds of this device's clock; null when there is no save.</summary>
        public static long? WrittenMs { get { Load(); return writtenMs; } }

        /// <summary>True while a feature has asked the game not to write yet (<see cref="Hold"/>) or a replacing reload is under way: nothing is written then.</summary>
        public static bool Blocked => holds > 0 || reloading;

        /// <summary>The device save was put in place and the scene is about to load afresh from it: nothing else may replace it now.</summary>
        public static bool Reloading => reloading;

        /// <summary>A feature that must look at the saved text before the game starts writing over it (CloudSave asks the server first) holds the writes, then releases them: every Hold needs its Release.</summary>
        public static void Hold() => holds++;

        public static void Release() { if (holds > 0) holds--; }

        /// <summary>A new GameRoot has started: the reload is over.</summary>
        public static void Started() => reloading = false;

        /// <summary>Writes <paramref name="newText"/> when it differs from the saved one, with the time now; true when it did. Not while <see cref="Blocked"/>.</summary>
        public static bool Write(string newText, long nowMs)
        {
            if (!Enabled || Blocked || string.IsNullOrEmpty(newText)) return false;
            Load();
            if (newText == text) return false;
            Store(newText, nowMs);
            return true;
        }

        /// <summary>Puts <paramref name="newText"/> in place with <paramref name="newWrittenMs"/> as its time, and starts the game again from it: the active scene is loaded afresh and GameRoot reads the new save.
        /// Nothing is written between this call and the new GameRoot.</summary>
        public static void Replace(string newText, long newWrittenMs)
        {
            if (!Enabled || string.IsNullOrEmpty(newText)) return;
            Store(newText, newWrittenMs);
            Reload();
        }

        static void Reload()
        {
            reloading = true;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        /// <summary>Another player's game takes the device over (CloudSave: a sign-in or sign-out): the save, its time and its backup are replaced together, null = none, and the game starts again: from the save, or as a new game.
        /// One PlayerPrefs.Save, so what the caller set just before is kept or lost with it.</summary>
        public static void Swap(string newText, long newWrittenMs, string newBackup)
        {
            if (!Enabled) return;
            if (string.IsNullOrEmpty(newBackup)) PlayerPrefs.DeleteKey(BackupKey); else PlayerPrefs.SetString(BackupKey, newBackup);
            if (!string.IsNullOrEmpty(newText)) { Replace(newText, newWrittenMs); return; }
            Forget();
            Reload();
        }

        /// <summary>Puts a save that lost to a newer one under the backup key and leaves the device save as it is (CloudSave: the server's copy that the device's newer save goes over). Nothing is lost by the
        /// rule "the newest wins": the other one is kept here. There is one backup: a newer one replaces it.</summary>
        public static void Backup(string other)
        {
            if (!Enabled || string.IsNullOrEmpty(other)) return;
            PlayerPrefs.SetString(BackupKey, other);
            PlayerPrefs.Save();
        }

        /// <summary>The save kept under the backup key, or null when there is none.</summary>
        public static string BackupText => Enabled && PlayerPrefs.HasKey(BackupKey) ? PlayerPrefs.GetString(BackupKey, null) : null;

        /// <summary>The player chose the backup (Account → Restore older copy): it becomes the device save and the game starts again from it, and the game it replaces becomes the backup, so a second
        /// restore swaps back. <paramref name="writtenMs"/> is the device time of the swap: the restored game is the newest now, so it is uploaded.</summary>
        public static void RestoreBackup(long writtenMs)
        {
            var older = BackupText;
            if (older == null || Blocked) return;
            var current = Text;
            if (current != null) Backup(current); else { PlayerPrefs.DeleteKey(BackupKey); PlayerPrefs.Save(); }
            Replace(older, writtenMs);
        }

        /// <summary>Keeps a text the game could not read under another name, so nothing a player made is thrown away; the next write replaces the main one.</summary>
        public static void KeepBackup(string unreadable)
        {
            if (!Enabled || string.IsNullOrEmpty(unreadable)) return;
            Backup(unreadable);
            Forget();
        }

        static void Forget()
        {
            PlayerPrefs.DeleteKey(TextKey);
            PlayerPrefs.DeleteKey(WrittenKey);
            PlayerPrefs.Save();
            text = null; writtenMs = null; loaded = true;
        }

        static void Store(string newText, long ms)
        {
            PlayerPrefs.SetString(TextKey, newText);
            PlayerPrefs.SetString(WrittenKey, ms.ToString(CultureInfo.InvariantCulture)); // PlayerPrefs has no 64-bit number
            PlayerPrefs.Save();
            text = newText; writtenMs = ms; loaded = true;
            Changed?.Invoke();
        }

        static void Load()
        {
            if (loaded) return;
            loaded = true;
            text = null; writtenMs = null;
            if (!Enabled) return;
            var t = PlayerPrefs.GetString(TextKey, "");
            if (t.Length == 0) return;
            text = t;
            writtenMs = long.TryParse(PlayerPrefs.GetString(WrittenKey, ""), NumberStyles.None, CultureInfo.InvariantCulture, out var ms) ? ms : 0L;
        }
    }
}
