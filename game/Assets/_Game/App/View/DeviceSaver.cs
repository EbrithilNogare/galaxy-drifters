using System;
using GD.Core.Saving;
using GD.Core.Sim;
using GD.Core.View;
using UnityEngine;

namespace GD.App.View
{
    /// <summary>Writes the game on the device (docs/architecture.md → Rules → Save): captures the running Sim as a save when the rules of <see cref="AutoSavePlan"/> say so (every 15 s, when the page or app is left, at quit)
    /// and hands the text to <see cref="DeviceSave"/>, which writes it only when it changed. The save the game started from stays the basis of every capture, so the fields no system owns survive.
    /// It runs before the other Views, so a feature that copies the save on leaving finds the fresh text. A save that cannot be made never stops the game: one warning, no text of the save in it.</summary>
    [DefaultExecutionOrder(-100)]
    public sealed class DeviceSaver : MonoBehaviour
    {
        TickDriver driver;
        SaveRules rules;
        int player;
        SaveData basis;
        long lastMs;
        long stamp; // the lab time of the save last written or loaded (unix seconds): an idle game is captured with it again, so it gives the same text
        bool warned;

        public static DeviceSaver Attach(GameObject host, TickDriver driver, SaveRules rules, int player, SaveData basis)
        {
            var self = host.AddComponent<DeviceSaver>();
            self.driver = driver; self.rules = rules; self.player = player; self.basis = basis;
            self.lastMs = Steady();
            self.stamp = basis != null ? basis.Lab.Saved : DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            return self;
        }

        static long Steady() => (long)(Time.realtimeSinceStartupAsDouble * 1000.0);

        void Update() => Write(SaveReason.Timer);

        void OnApplicationFocus(bool focused) { if (!focused) Write(SaveReason.Leaving); }

        void OnApplicationPause(bool paused) { if (paused) Write(SaveReason.Leaving); }

        void OnApplicationQuit() => Write(SaveReason.Quit);

        void Write(SaveReason reason)
        {
            if (DeviceSave.Blocked) return;
            var now = Steady();
            if (!AutoSavePlan.Due(now, lastMs, reason)) return;
            lastMs = now;
            string text;
            var wall = DateTimeOffset.UtcNow;
            var seconds = wall.ToUnixTimeSeconds();
            try
            {
                var sim = driver.Sim;
                if (sim == null) return;
                text = Save.Write(GameSave.Capture(sim, player, basis, stamp), rules); // with the old lab stamp first: an idle game gives the text it gave before
                if (text == DeviceSave.Text) return;                                    // nothing changed: nothing is written, nothing is uploaded
                if (seconds != stamp) text = Save.Write(GameSave.Capture(sim, player, basis, seconds), rules); // something changed: the save says when
            }
            catch (Exception) // whatever the Sim holds, saving must not stop the game; the exception's text could hold a piece of the save, so it is not logged
            {
                if (!warned) { warned = true; Debug.LogWarning("device save skipped: the game could not be written as a save"); }
                return;
            }
            if (DeviceSave.Write(text, wall.ToUnixTimeMilliseconds())) stamp = seconds;
        }
    }
}
