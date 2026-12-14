using System.Collections.Generic;
using System.Reflection;
using GD.App.View;
using GD.Features.Hud.Editor;
using GD.Features.Hud.View;
using GD.Features.Map.Sim;
using GD.Features.Map.View;
using GD.UI;
using UnityEngine;
using UnityEngine.UI;

namespace GD.Proposals
{
    /// <summary>Star maps, round 4: the galaxy map (and the universe map for some) with ten ways to draw its stars sharp → out/unity/r4/stars/NN-id.png and NN-id-universe.png (1920 × 1080).
    /// Today the whole galaxy is baked once into a 640-pixel picture (MapArt.Dust) that is stretched over about 1 500 screen pixels, so every speck is a smear. Each variant takes the same specks
    /// (MapPlan.Dust) and draws them its own way over the same rect.</summary>
    public static class StarsR4
    {
        const string Topic = "stars";
        public delegate void Paint(R4Stars g, RawImage dust, Speck[] specks, System.Func<float, float, Vector2> at, float px, System.Random rng);

        public static void Shots(GameRoot root, Camera cam)
        {
            var hud = Object.FindAnyObjectByType<HudView>();
            HudShot.Crisp(() =>
            {
                HudShot.Go(root, hud, false);
                Take(root, cam, hud, "00-today", null, true);
                Take(root, cam, hud, "01-sharp-bake", StarsLooks.SharpBake, false);
                Take(root, cam, hud, "02-point-mesh", StarsLooks.Points, true);
                Take(root, cam, hud, "03-core-halo", StarsLooks.CoreHalo, false);
                Take(root, cam, hud, "04-spectral", StarsLooks.Spectral, true);
                Take(root, cam, hud, "05-magnitudes", StarsLooks.Magnitudes, false);
                Take(root, cam, hud, "06-gas-and-stars", StarsLooks.GasAndStars, true);
                Take(root, cam, hud, "07-three-depths", StarsLooks.Depths, false);
                Take(root, cam, hud, "08-pixel-snapped", StarsLooks.Pixels, false);
                Take(root, cam, hud, "09-dot-matrix", StarsLooks.DotMatrix, true);
                Take(root, cam, hud, "10-contours", StarsLooks.Contours, false);
                hud.Close();
            });
        }

        static void Take(GameRoot root, Camera cam, HudView hud, string name, Paint paint, bool universe)
        {
            try { TakeOne(root, cam, hud, name, paint, universe); } catch (System.Exception e) { Debug.LogError("R4 stars " + name + ": " + e); }
        }

        static void TakeOne(GameRoot root, Camera cam, HudView hud, string name, Paint paint, bool universe)
        {
            HudShot.Take(root, cam, hud, 1920, 1080, false, "r4-stars", h => Show(h, "Galaxy", paint));
            R4.Keep("r4-stars", Topic, name);
            if (!universe) return;
            HudShot.Take(root, cam, hud, 1920, 1080, false, "r4-stars", h => Show(h, "Universe", paint));
            R4.Keep("r4-stars", Topic, name + "-universe");
        }

        static void Show(HudView hud, string tab, Paint paint)
        {
            hud.Open(MapView.Screen);
            var screen = hud.FrameRoot.GetComponentInChildren<MapScreen>();
            screen.Pose(5f, tab);
            if (paint == null) return;
            var any = BindingFlags.NonPublic | BindingFlags.Instance;
            var plan = (MapPlan)typeof(MapScreen).GetField("plan", any).GetValue(screen);
            var tune = (MapTuning)typeof(MapScreen).GetField("tune", any).GetValue(screen);
            var dusts = new List<RawImage>();
            foreach (var img in screen.GetComponentsInChildren<RawImage>(true)) if (img.name == "Dust") dusts.Add(img);
            for (var i = 0; i < dusts.Count; i++)
            {
                var gi = tab == "Universe" ? i : screen.GalaxyShown;
                var gal = plan.Galaxies[gi];
                var b = plan.Bounds(gal.Id);
                float x0 = b.x0 - .7f - 3f, y0 = b.y0 - .7f - 3f, x1 = b.x1 + .7f + 3f, y1 = b.y1 + .7f + 3f;   // as MapScreen.Draw: the margin and the Pad
                var dust = dusts[i];
                var rt = dust.rectTransform;
                var canvas = dust.GetComponentInParent<Canvas>(true).rootCanvas;
                var px = canvas.scaleFactor * rt.lossyScale.x / canvas.transform.lossyScale.x;   // real pixels per GUI unit here (the universe's canvas is zoomed)
                float w = rt.sizeDelta.x, h = rt.sizeDelta.y;
                var g = R4Stars.Make(rt.parent, "R4 stars", rt.anchoredPosition.x, -rt.anchoredPosition.y, w, h);
                g.raycastTarget = false;
                g.transform.SetSiblingIndex(rt.GetSiblingIndex() + 1);
                paint(g, dust, plan.Dust(gal.Id, tune.Dust), (x, y) => new Vector2((x - x0) / (x1 - x0) * w, (y - y0) / (y1 - y0) * h), px, new System.Random(gi * 7919 + 13));
            }
            Canvas.ForceUpdateCanvases();
        }
    }
}
