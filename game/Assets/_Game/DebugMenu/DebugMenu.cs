using System;
using GD.Core.Sim;
using GD.Core.View;
using GD.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GD.DebugMenu
{
    /// <summary>The Debug section of the Settings screen (the gear in the menu row): the model viewer and buttons that make testing quick (XP, lode, cargo, health, lab gas, the FPS counter). A plugin: it adds its
    /// section to <see cref="SettingsSections"/> when the first scene has loaded and nothing refers to it, so deleting this folder removes it (and the viewer scene from the build list, by ProjectSetup).
    /// In every build until the store release (docs/decisions.md 2026-12-10). Built from the UI kit (GD.UI). It knows no feature: each button sends a Sim command by its name (the Sim side of each is tested in
    /// App/Sim/Tests~/DebugCommandsTests.cs) to the player's ship.</summary>
    public static class DebugMenu
    {
        public const string ViewerScene = "ModelViewer";
        public const string Id = "Debug";

        /// <summary>How much Lode "Lode +" gives.</summary>
        public const int Credits = 100000;
        /// <summary>How much Antimatter "Antimatter +" gives.</summary>
        public const int Premium = 10;

        /// <summary>When the viewer was asked for, so it can say how long the scene took to open.</summary>
        public static float ViewerRequestedAt;

        /// <summary>The buttons: their label, and what each does. The commands are the features' own names (Levels, Trade, Mining, Combat, Lab).</summary>
        static readonly (string label, Action act)[] Tools =
        {
            ("Model viewer", () => { ViewerRequestedAt = Time.realtimeSinceStartup; SceneManager.LoadScene(ViewerScene); }),
            ("XP +", () => Send("levels.nearly")),
            ("Lode +", () => Send("debug.lode", new Vec2(Credits, 0))),
            ("Antimatter +", () => Send("debug.antimatter", new Vec2(Premium, 0))),
            ("Next day", () => Send("debug.nextday")),   // the daily reward's next calendar day (the first mission counts as done): the panel shows at once
            ("Daily reset", () => Send("debug.dailyreset")),   // forgets the days and the streak of the daily reward
            ("Jump drive", () => Send("debug.jumpdrive")),   // the pilot owns the jump drive (Past Mars gives it in the game)
            ("Fill cargo", () => Send("debug.cargo")),
            ("Heal", () => Send("debug.heal")),
            ("Lab gas", () => Send("lab.fill:gas")),
            ("FPS counter", () => PerfOverlay.Toggle()),   // frame times, draw calls, memory (PerfOverlay); off it does not exist
            ("Load test", () => LoadTest.Toggle()),   // makes the world 2, 4, 8 ... times as full while the frame rate holds (WorldLoad), with a live readout and a Stop button (LoadTest)
        };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        public static void Register() => SettingsSections.Add(Id, Id, Fill);

        /// <summary>Sends a command for the player's ship to the Sim that runs now (nothing happens in the viewer scene, which has no game).</summary>
        internal static void Send(string type, Vec2 point = default)
        {
            var driver = UnityEngine.Object.FindAnyObjectByType<TickDriver>();
            var pointer = UnityEngine.Object.FindAnyObjectByType<PointerInput>();
            if (driver == null || driver.Sim == null || pointer == null || pointer.Entity == 0) return;
            driver.Sim.Send(new Command(type, pointer.Entity, point));
        }

        /// <summary>The inside of the section: the buttons in rows that wrap at the pane's width, then the build line.</summary>
        static void Fill(RectTransform pane, bool big)
        {
            int z = big ? 2 : 1, bh = big ? SettingsSections.TapMin : 24, gap = 4 * z, width = (int)pane.sizeDelta.x, x = 0, y = 0;
            foreach (var (label, act) in Tools)
            {
                var run = act;
                int w = Kit.KeyWidth(label, z);
                if (x > 0 && x + w > width) { x = 0; y += bh + gap; }
                Kit.Button(pane, x, y, w, bh, label, () => run(), z);
                x += w + gap;
            }
            y += bh + 3 * gap;
            Kit.Text(pane, UiFont.Normalize(BuildInfo.Line), 0, y, Palette.Dim, z);
            Kit.Text(pane, UiFont.Normalize(DataOverlay.Line), 0, y + 10 * z, Palette.Dim, z);   // where the numbers came from: the build, or the server (RemoteConfig)
        }
    }
}
