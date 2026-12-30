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
    /// A release build shows it to an admin only (<see cref="Shown"/>). Built from the UI kit (GD.UI). It knows no feature: each button sends a Sim command by its name (the Sim side of each is tested in
    /// App/Sim/Tests~/DebugCommandsTests.cs) to the player's ship.</summary>
    public static class DebugMenu
    {
        public const string ViewerScene = "ModelViewer";
        public const string Id = "Debug";

        /// <summary>How much Lode "Lode +" gives.</summary>
        public const int Credits = 100_000_000;
        /// <summary>How much Antimatter "Antimatter +" gives.</summary>
        public const int Premium = 1_000_000;

        /// <summary>When the viewer was asked for, so it can say how long the scene took to open.</summary>
        public static float ViewerRequestedAt;

        /// <summary>The buttons by category (the category's icon of <see cref="Icons"/> and its name): their label, and what each does. The commands are the features' own names (Levels, Trade, Mining, Combat, Lab).</summary>
        static readonly (string icon, string name, (string label, Action act)[] keys)[] Groups =
        {
            ("Star", "Pilot", new (string, Action)[]
            {
                ("XP +", () => Send("levels.nearly")),
                ("Jump drive", () => Send("debug.jumpdrive")),   // the pilot owns the jump drive (Past Mars gives it in the game)
            }),
            ("Lode", "Money", new (string, Action)[]
            {
                ("Lode +", () => Send("debug.lode", new Vec2(Credits, 0))),
                ("Antimatter +", () => Send("debug.antimatter", new Vec2(Premium, 0))),
            }),
            ("Garage", "Ship", new (string, Action)[]
            {
                ("Fill cargo", () => Send("debug.cargo")),
                ("Heal", () => Send("debug.heal")),
                ("Lab gas", () => Send("lab.fill:gas")),
                ("One of everything", () => Send("debug.everything")),   // every module at every mark, every ship, paint, ore and salvage, a fuel cell and a module part
            }),
            ("Clock", "Days", new (string, Action)[]
            {
                ("Next day", () => Send("debug.nextday")),   // the daily reward's next calendar day (the first mission counts as done): the panel shows at once
                ("Daily reset", () => Send("debug.dailyreset")),   // forgets the days and the streak of the daily reward
            }),
            ("Debug", "Tools", new (string, Action)[]
            {
                ("Model viewer", () => { ViewerRequestedAt = Time.realtimeSinceStartup; SceneManager.LoadScene(ViewerScene); }),
                ("FPS counter", () => PerfOverlay.Toggle()),   // frame times, draw calls, memory (PerfOverlay); off it does not exist
                ("Load test", () => LoadTest.Toggle()),   // makes the world 2, 4, 8 ... times as full while the frame rate holds (WorldLoad), with a live readout and a Stop button (LoadTest)
            }),
        };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        public static void Register()
        {
            SessionStore.RoleChanged -= Follow;
            SessionStore.RoleChanged += Follow;
            Follow();
        }

        static void Follow() { if (Shown) SettingsSections.Add(Id, Id, Fill); else SettingsSections.Remove(Id); }

        /// <summary>Always in the editor and in development builds (tests, pictures and scenarios use it), else for a signed-in admin. This only hides the section and is NOT protection: the game runs on the player's
        /// device, where a changed build can show it or send the same commands. Only the server protects data: it reads the role from its database on every admin request (docs/security.md → Admins).</summary>
        static bool Shown => Application.isEditor || UnityEngine.Debug.isDebugBuild || SessionStore.IsAdmin;

        /// <summary>Sends a command for the player's ship to the Sim that runs now (nothing happens in the viewer scene, which has no game).</summary>
        internal static void Send(string type, Vec2 point = default)
        {
            var driver = UnityEngine.Object.FindAnyObjectByType<TickDriver>();
            var pointer = UnityEngine.Object.FindAnyObjectByType<PointerInput>();
            if (driver == null || driver.Sim == null || pointer == null || pointer.Entity == 0) return;
            driver.Sim.Send(new Command(type, pointer.Entity, point));
        }

        /// <summary>The inside of the section: a row for each category, its icon and name on the left and its keys beside them (they wrap under each other), then the build line.</summary>
        static void Fill(RectTransform pane, bool big)
        {
            int z = big ? 2 : 1, bh = big ? SettingsSections.TapMin : 24, gap = 4 * z, width = (int)pane.sizeDelta.x, y = 0;
            float icon = big ? 1.5f : .75f, side = Icons.Size * icon;
            var names = 0;
            foreach (var g in Groups) names = Mathf.Max(names, UiFont.WidthUnits(g.name, z));
            int left = Mathf.CeilToInt(side) + 2 * gap + names + 3 * gap;
            foreach (var (mark, name, keys) in Groups)
            {
                Kit.Icon(pane, mark, side / 2f, y + bh / 2f, icon);
                Kit.Text(pane, name, side + 2 * gap, y + (bh - UiFont.Cap * z) / 2f, Palette.Label, z);
                var x = left;
                foreach (var (label, act) in keys)
                {
                    var run = act;
                    int w = Kit.KeyWidth(label, z);
                    if (x > left && x + w > width) { x = left; y += bh + gap; }
                    Kit.Button(pane, x, y, w, bh, label, () => run(), z);
                    x += w + gap;
                }
                y += bh + 2 * gap;
                Kit.Rule(pane, 0, y - gap - 1, width);
            }
            if (DebugPlaces.Go != null)
            {
                Kit.Icon(pane, "Map", side / 2f, y + bh / 2f, icon);
                Kit.Text(pane, "Jump to", side + 2 * gap, y + (bh - UiFont.Cap * z) / 2f, Palette.Label, z);
                var x = left;
                foreach (var (id, name) in DebugPlaces.All)
                {
                    var to = id;
                    int w = Kit.KeyWidth(name, z);
                    if (x > left && x + w > width) { x = left; y += bh + gap; }
                    Kit.Button(pane, x, y, w, bh, name, () => DebugPlaces.Go(to), z);
                    x += w + gap;
                }
                y += bh + 2 * gap;
                Kit.Rule(pane, 0, y - gap - 1, width);
            }
            y += 2 * gap;
            Kit.Text(pane, UiFont.Normalize(BuildInfo.Line), 0, y, Palette.Dim, z);
            Kit.Text(pane, UiFont.Normalize(DataOverlay.Line), 0, y + 10 * z, Palette.Dim, z);   // where the numbers came from: the build, or the server (RemoteConfig)
        }
    }
}
