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
    /// <summary>Settings' pictures for <c>node tools/unity.js shot</c>: each section of the Settings screen on a desktop and a phone (out/unity/settings-&lt;section&gt;[-phone].png), and the HUD on a desktop and on a phone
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
            GraphicsPrefs.Start(g, false);   // the choices a desktop starts with, as the running game does (the Editor applies none of them)
            DebugMenu.DebugMenu.Register();
            HudShot.Crisp(() =>
            {
                HudShot.Take(root, cam, hud, 1920, 1080, false, "gui-desktop");
                HudShot.Take(root, cam, hud, 2340, 1080, true, "gui-phone");
                foreach (var section in new[] { "Graphics", "Achievements", "Sound", "Account", "Debug" })
                {
                    HudShot.Take(root, cam, hud, 1920, 1080, false, "settings-" + section.ToLowerInvariant(), h => Section(h, section));
                    HudShot.Take(root, cam, hud, 2340, 1080, true, "settings-" + section.ToLowerInvariant() + "-phone", h => Section(h, section));
                }
                hud.Close();
            });
            UiScale.Use(1f, 1f, 1f);
        }

        static void Section(HudView hud, string id)
        {
            hud.Open("Settings");
            hud.FrameRoot.GetComponentInChildren<SettingsScreen>().Show(id);
            if (id != "Sound") return;
            var sliders = hud.FrameRoot.GetComponentsInChildren<UiSlider>();
            sliders[0].Show(100); sliders[1].Drag(35); sliders[2].Show(0); sliders[3].Show(80);   // one held, one at each end
        }
    }
}
