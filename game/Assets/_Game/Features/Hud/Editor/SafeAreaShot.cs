using GD.App.View;
using GD.EditorTools;
using GD.Features.Hud.View;
using GD.UI;
using UnityEngine;

namespace GD.Features.Hud.Editor
{
    /// <summary>Pictures of the HUD on a phone with a fake cut-out (out/unity/hud-safe-*.png): 2340 × 1080 with 90 px of the screen's left edge and 40 px of its right unusable, as on a phone with a notch
    /// (docs/design/07-ui-controls.md → Landscape only). The editor has no safe area, so each canvas is told one by hand once <see cref="HudShot.Take"/> has sized it.</summary>
    public static class SafeAreaShot
    {
        const int W = 2340, H = 1080, UiLayer = 5;

        [SnapshotShot(6)]
        public static void Shots(GameRoot root, Camera cam)
        {
            var hud = Object.FindAnyObjectByType<HudView>();
            if (!hud) { Debug.LogError("Snapshot: no HudView in the game"); return; }
            HudShot.Crisp(() =>
            {
                HudShot.Go(root, hud, true);
                HudShot.Take(root, cam, hud, W, H, true, "hud-safe-station", Cut);
                HudShot.Take(root, cam, hud, W, H, true, "hud-safe-screen", h => { h.Open("Lab"); Cut(h); });
                hud.Close();
                HudShot.Go(root, hud, false);
            });
        }

        /// <summary>Tells every canvas drawn through the picture's camera the cut-out (their layouts are made again at the new size) and puts what that made on the GUI layer.</summary>
        static void Cut(HudView hud)
        {
            var inset = SafeInset.Of(W, H, new Rect(90f, 0f, W - 90f - 40f, H));
            foreach (var r in Object.FindObjectsByType<UiRoot>(FindObjectsSortMode.None))
                if (r.Canvas.worldCamera) r.Apply(W, H, true, inset);
            foreach (var canvas in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None)) SetLayer(canvas.transform);
        }

        static void SetLayer(Transform t)
        {
            t.gameObject.layer = UiLayer;
            foreach (Transform child in t) SetLayer(child);
        }
    }
}
