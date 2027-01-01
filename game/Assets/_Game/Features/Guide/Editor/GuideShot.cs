using System.Linq;
using GD.App.View;
using GD.Core.View;
using GD.EditorTools;
using GD.Features.Guide.View;
using GD.Features.Hud.Editor;
using GD.Features.Hud.View;
using UnityEngine;

namespace GD.Features.Guide.Editor
{
    /// <summary>The cheat sheet's pictures for <c>node tools/unity.js shot</c>: an enemy, an ore, a module and the controls on a desktop and the smallest phone (out/unity/guide-&lt;page&gt;[-phone].png), and the keys that open it.
    /// Every page on both, for a pilot who has been everywhere: set GD_GUIDE=all.</summary>
    public static class GuideShot
    {
        [SnapshotShot(24)]
        public static void Shots(GameRoot root, Camera cam)
        {
            var hud = Object.FindAnyObjectByType<HudView>();
            if (!hud) { Debug.LogError("Snapshot: no HudView in the game"); return; }
            var pages = new[] { ("enemies", "enemy"), ("ores.iron", "ore"), ("modules.shield", "module"), ("mouse", "controls") };
            if (System.Environment.GetEnvironmentVariable("GD_GUIDE") == "all")
            {
                GuideView.Start(new ViewContext(root.Driver, Object.FindAnyObjectByType<GameCamera>(), root.Bodies, GameData.Load(), 1, null, hud.Slots) { OpenScreen = hud.Open }, new GD.App.Sim.Met(GameData.Load(), null, true));
                pages = GD.Features.Guide.Sim.GuideFeature.Sheets(GameData.Load()).Select(s => (s.Id, "all-" + s.Id.Replace('.', '-'))).ToArray();
            }
            HudShot.Crisp(() =>
            {
                foreach (var (page, name) in pages)
                {
                    HudShot.Take(root, cam, hud, 1920, 1080, false, "guide-" + name, _ => Open(hud, page));
                    HudShot.Take(root, cam, hud, 844, 390, true, "guide-" + name + "-phone", _ => Open(hud, page));
                }
                foreach (var screen in new[] { "Settings", "Fit" })
                {
                    HudShot.Take(root, cam, hud, 1920, 1080, false, "guide-key-" + screen.ToLowerInvariant(), h => h.Open(screen));
                    HudShot.Take(root, cam, hud, 844, 390, true, "guide-key-" + screen.ToLowerInvariant() + "-phone", h => h.Open(screen));
                }
                hud.Close();
            });
        }

        static void Open(HudView hud, string page)
        {
            ShipPicture.FreeAll();
            hud.Close();
            hud.Slots.Explain(page);
            hud.FrameRoot.GetComponentInChildren<GuideScreen>().Finish();
        }
    }
}
