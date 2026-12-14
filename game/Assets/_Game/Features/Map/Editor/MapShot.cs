using GD.App.View;
using GD.EditorTools;
using GD.Features.Hud.Editor;
using GD.Features.Hud.View;
using GD.Features.Map.View;
using UnityEngine;

namespace GD.Features.Map.Editor
{
    /// <summary>The Map's pictures for <c>node tools/unity.js shot</c> (out/unity/map-*.png): the galaxy, a system's card, the system you are in (and turned), the four galaxies (and a galaxy's card), on a desktop and on a phone.</summary>
    public static class MapShot
    {
        [SnapshotShot(10)]
        public static void Take(GameRoot root, Camera cam)
        {
            var hud = Object.FindAnyObjectByType<HudView>();
            if (!hud) { Debug.LogError("Snapshot: no HudView in the game"); return; }
            HudShot.Crisp(() =>
            {
                HudShot.Go(root, hud, false);
                HudShot.Take(root, cam, hud, 1920, 1080, false, "map-galaxy", h => Show(h, "Galaxy"));
                HudShot.Take(root, cam, hud, 1920, 1080, false, "map-card", h => Show(h, "Galaxy-narrows"));
                HudShot.Take(root, cam, hud, 1920, 1080, false, "map-here", h => Show(h, "Galaxy-sol"));
                HudShot.Take(root, cam, hud, 1920, 1080, false, "map-system", h => Show(h, "System"));
                HudShot.Take(root, cam, hud, 1920, 1080, false, "map-system-spin", h => Show(h, "System-spin60"));   // turned by a drag (decisions 2026-12-14)
                HudShot.Take(root, cam, hud, 1920, 1080, false, "map-universe", h => Show(h, "Universe"));
                HudShot.Take(root, cam, hud, 1920, 1080, false, "map-universe-card", h => Show(h, "Universe-ember"));
                HudShot.Take(root, cam, hud, 1920, 1080, false, "map-uncharted", h => Show(h, "Galaxy-ember"));
                HudShot.Take(root, cam, hud, 2340, 1080, true, "map-phone-galaxy", h => Show(h, "Galaxy"));
                HudShot.Take(root, cam, hud, 2340, 1080, true, "map-phone-card", h => Show(h, "Galaxy-narrows"));
                HudShot.Take(root, cam, hud, 2340, 1080, true, "map-phone-system", h => Show(h, "System"));
                HudShot.Take(root, cam, hud, 2340, 1080, true, "map-phone-universe", h => Show(h, "Universe"));
                hud.Close();
            });
        }

        static void Show(HudView hud, string tab)
        {
            hud.Open(MapView.Screen);
            hud.FrameRoot.GetComponentInChildren<MapScreen>().Pose(5f, tab);
        }
    }
}
