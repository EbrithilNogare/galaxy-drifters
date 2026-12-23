using GD.App.View;
using GD.EditorTools;
using GD.Features.Hud.View;
using UnityEngine;

namespace GD.Features.Hud.Editor
{
    /// <summary>Every screen on the two smallest phones (out/unity/small-*.png): 1334 × 750 (an iPhone SE, the narrowest stage there is: 1029 units) and 1600 × 720 (a cheap Android). At a station, so the menu
    /// row has all its keys.</summary>
    public static class SmallPhoneShot
    {
        [SnapshotShot(8)]
        public static void Shots(GameRoot root, Camera cam)
        {
            var hud = Object.FindAnyObjectByType<HudView>();
            if (!hud) { Debug.LogError("Snapshot: no HudView in the game"); return; }
            HudShot.Crisp(() =>
            {
                HudShot.Go(root, hud, true);
                foreach (var (w, h, name) in new[] { (1334, 750, "se"), (1600, 720, "720") })
                {
                    HudShot.Take(root, cam, hud, w, h, true, $"small-{name}-hud");
                    foreach (var screen in new[] { "Fit", "Lab", "Missions", "Map", "Trade", "Garage", "Settings" })
                    {
                        HudShot.Take(root, cam, hud, w, h, true, $"small-{name}-{screen.ToLowerInvariant()}", x => x.Open(screen));
                        hud.Close();
                    }
                }
                HudShot.Go(root, hud, false);
            });
        }
    }
}
