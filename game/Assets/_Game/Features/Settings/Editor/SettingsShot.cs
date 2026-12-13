using GD.App.View;
using GD.EditorTools;
using GD.Features.Hud.Editor;
using GD.Features.Hud.View;
using GD.Features.Settings.Sim;
using GD.Features.Settings.View;
using GD.UI;
using UnityEngine;

namespace GD.Features.Settings.Editor
{
    /// <summary>Settings' pictures for <c>node tools/unity.js shot</c>: each section of the Settings screen on a desktop and a phone (out/unity/settings-&lt;section&gt;[-phone].png) and the Graphics section's second tab, and the HUD on a desktop and on a phone
    /// with the GUI sizes of data/graphics.json (the desktop's is smaller; out/unity/gui-desktop.png and gui-phone.png). The pictures use the game's GUI scale (<see cref="UiScale"/>), which only a running game sets.</summary>
    public static class SettingsShot
    {
        [SnapshotShot(20)]
        public static void Shots(GameRoot root, Camera cam)
        {
            var hud = Object.FindAnyObjectByType<HudView>();
            if (!hud) { Debug.LogError("Snapshot: no HudView in the game"); return; }
            var g = GraphicsTuning.Of(GameData.Load());
            UiScale.Use(g.DesktopUi, g.UiSmall, g.UiLarge);
            DebugMenu.DebugMenu.Register();
            HudShot.Crisp(() =>
            {
                HudShot.Take(root, cam, hud, 1920, 1080, false, "gui-desktop");
                HudShot.Take(root, cam, hud, 2340, 1080, true, "gui-phone");
                foreach (var section in new[] { "Graphics", "Achievements", "Account", "Debug" })
                {
                    HudShot.Take(root, cam, hud, 1920, 1080, false, "settings-" + section.ToLowerInvariant(), h => Section(h, section));
                    HudShot.Take(root, cam, hud, 2340, 1080, true, "settings-" + section.ToLowerInvariant() + "-phone", h => Section(h, section));
                }
                HudShot.Take(root, cam, hud, 1920, 1080, false, "settings-graphics-interface", h => Section(h, "Graphics", 1));
                HudShot.Take(root, cam, hud, 2340, 1080, true, "settings-graphics-interface-phone", h => Section(h, "Graphics", 1));
                hud.Close();
            });
            UiScale.Use(1f, 1f, 1f);
        }

        static void Section(HudView hud, string id, int tab = 0)
        {
            hud.Open("Settings");
            hud.FrameRoot.GetComponentInChildren<SettingsScreen>().Show(id, tab);
        }
    }
}
