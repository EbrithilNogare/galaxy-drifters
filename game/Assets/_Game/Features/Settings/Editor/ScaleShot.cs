using GD.App.View;
using GD.EditorTools;
using GD.Features.Hud.Editor;
using GD.Features.Hud.View;
using GD.Features.Settings.Sim;
using GD.Features.Settings.View;
using GD.Data;
using GD.UI;
using UnityEngine;

namespace GD.Features.Settings.Editor
{
    /// <summary>The UI scale from end to end (scale-&lt;screen&gt;-&lt;percent&gt;[-phone|-4k].png; at 100% also scale-&lt;screen&gt;-&lt;width&gt;.png): the HUD, the widest menu and the Settings, and the question that keeps a new size.</summary>
    public static class ScaleShot
    {
        [SnapshotShot(23)]
        public static void Shots(GameRoot root, Camera cam)
        {
            var hud = Object.FindAnyObjectByType<HudView>();
            var g = GraphicsTuning.Of(GameData.Load());
            GraphicsPrefs.Start(g, false);
            HudShot.Crisp(() =>
            {
                foreach (var percent in new[] { 25, 50, 100, 200, 400 })
                {
                    UiScale.Percent = percent;
                    foreach (var id in new[] { null, "Missions", "Settings" })
                    {
                        void Show(HudView h) { if (id == null) h.Close(); else h.Open(id); }
                        var name = "scale-" + (id ?? "hud").ToLowerInvariant() + "-" + percent;
                        HudShot.Take(root, cam, hud, 1920, 1080, false, name, Show);
                        HudShot.Take(root, cam, hud, 2340, 1080, true, name + "-phone", Show);
                        HudShot.Take(root, cam, hud, 3840, 2160, false, name + "-4k", Show);
                    }
                }
                UiScale.Percent = UiScale.Normal;   // what a new player sees, on the desktop sizes between
                foreach (var (w, h) in new[] { (1366, 768), (1600, 900), (2560, 1440) })
                    foreach (var id in new[] { null, "Fit", "Lab", "Map", "Missions", "Settings" })
                        HudShot.Take(root, cam, hud, w, h, false, "scale-" + (id ?? "hud").ToLowerInvariant() + "-" + w, v => { if (id == null) v.Close(); else v.Open(id); });
                foreach (var phone in new[] { false, true })
                {
                    UiScale.Percent = 100;
                    KeepSize.Try(phone ? 140 : 180, 10f);
                    KeepSize.Open.Count(Time.unscaledTime + 2.5f);
                    HudShot.Take(root, cam, hud, phone ? 2340 : 1920, 1080, phone, phone ? "scale-ask-phone" : "scale-ask", h =>
                    {
                        h.Open("Settings");
                        KeepSize.Open.Root.DrawThrough(h.Root.Canvas.worldCamera); KeepSize.Open.Root.Apply(phone ? 2340 : 1920, 1080, phone);
                    });
                    KeepSize.Open.Back();
                }
                hud.Close();
            });
            UiScale.Use(1f);
        }
    }
}
