using System.IO;
using GD.UI;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace GD.EditorTools
{
    /// <summary>Pictures of the UI kit drawn by the editor: node tools/unity.js shot (after the Boot picture) → out/unity/ui-1920x1080.png,
    /// ui-2340x1080.png (a phone, Big) and ui-2880x1620.png. The same parts as the design doc's §system canvas (design/gdd.html, #kit), at the
    /// same coordinates on a desktop screen, so the two can be put side by side. Needs a graphics card, so not on GitHub.</summary>
    public static class UiKitShot
    {
        static readonly (int w, int h, bool big)[] Screens = { (1920, 1080, false), (2340, 1080, true), (2880, 1620, false) };

        public static void Run()
        {
            UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene, UnityEditor.SceneManagement.NewSceneMode.Single); // nothing of the game in the picture
            // The game draws its GUI as an overlay on the finished screen; this picture draws it through a camera, which the render pipeline would draw at its render scale
            // (0.8 in the Mobile asset) and stretch: soft pixels. Full scale for the pictures, then back.
            var rp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            var scale = rp ? rp.renderScale : 1f;
            if (rp) rp.renderScale = 1f;
            try { foreach (var (w, h, big) in Screens) Render(w, h, big, Path.GetFullPath($"../out/unity/ui-{w}x{h}.png")); }
            finally { if (rp) rp.renderScale = scale; }
        }

        public static void Render(int w, int h, bool big, string path)
        {
            var camGo = new GameObject("UiShotCamera");
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true; cam.orthographicSize = h / 2f; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Palette.Space;
            cam.nearClipPlane = 0.1f; cam.farClipPlane = 1000f;
            var rt = new RenderTexture(w, h, 24);
            cam.targetTexture = rt;
            var root = UiRoot.Create("UiShot", 0, null, cam);
            root.Apply(w, h, big);
            Sample(root.Art, big);
            Canvas.ForceUpdateCanvases();
            cam.Render();
            Canvas.ForceUpdateCanvases();
            cam.Render();
            RenderTexture.active = rt;
            var png = new Texture2D(w, h, TextureFormat.RGB24, false);
            png.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllBytes(path, png.EncodeToPNG());
            RenderTexture.active = null;
            Debug.Log($"UiKitShot: {path} (scale {root.Scale}, art {root.Width} × {root.Height}, big {big})");
            Object.DestroyImmediate(root.gameObject); Object.DestroyImmediate(camGo); Object.DestroyImmediate(rt); Object.DestroyImmediate(png);
        }

        /// <summary>A desktop screen draws design/gdd.html §system (the text colours, the four bars, the menu row, the three cards) at its coordinates, then the three
        /// text sizes. A phone has larger parts: size-2 text, the 250-wide bars of the HUD, 100-wide menu hexagons, icons twice as large.</summary>
        static void Sample(RectTransform a, bool big)
        {
            var z = big ? 2 : 1;
            Kit.Text(a, "Titles", 16, 14, Palette.White, 2);
            if (!big)
            {
                Kit.Text(a, "Normal text", 16, 38, Palette.Normal); Kit.Text(a, "Less important", 16, 52, Palette.Dim);
                Kit.Text(a, "Coins", 120, 38, Palette.Coins); Kit.Text(a, "Good", 120, 52, Palette.Good);
                Kit.Text(a, "Bad", 176, 52, Palette.Bad); Kit.Text(a, "Chosen", 176, 38, Palette.Chosen);
            }
            else
            {
                Kit.Text(a, "Normal text", 16, 38, Palette.Normal, 2); Kit.Text(a, "Less important", 16, 56, Palette.Dim, 2);
                Kit.Text(a, "Coins", 16, 76, Palette.Coins, 2); Kit.Text(a, "Good", 96, 76, Palette.Good, 2);
                Kit.Text(a, "Bad", 160, 76, Palette.Bad, 2); Kit.Text(a, "Chosen", 210, 76, Palette.Chosen, 2);
            }

            int bw = big ? 250 : 160, bh = big ? 26 : 16, by = big ? 100 : 74;
            var bars = new[] { (BarKind.Hp, "HP", 100f, 100f), (BarKind.Shield, "Shield", 21f, 50f), (BarKind.Cargo, "Cargo", 300f, 700f), (BarKind.Xp, "XP", 58f, 165f) };
            for (var i = 0; i < bars.Length; i++)
            {
                var (kind, name, v, max) = bars[i];
                Kit.Bar(a, 16, by + i * (bh + 1), bw, bh, kind, name, z).Set(v, max);
            }

            int mw = big ? 100 : 54, mh = Kit.HexHeight(mw), mx = big ? 300 : 222, pitch = big ? 101 : 55;
            var menu = new[] { "Fit", "Lab", "Missions", "Achievements", "Account", "Trade", "Garage" };   // the order of the design doc
            for (var i = 0; i < menu.Length; i++)
            {
                var id = menu[i];
                Kit.Button(a, mx + i * pitch, 14, mw, mh, "", null, z, id, z);
                Kit.Text(a, id, mx + i * pitch + mw / 2f, big ? 14 + mh + 4 + i % 2 * 18 : i % 2 == 1 ? 77 : 66, Palette.Dim, z, .5f);
            }

            Kit.Button(a, mx + menu.Length * pitch, 14, mw, mh, "On", null, z).SetOn(true);   // the lit button (not in the doc)

            var cards = new[] { ("Can buy", FrameStyle.CanBuy, Palette.White), ("Chosen", FrameStyle.Chosen, Palette.ChosenText), ("Too dear", FrameStyle.TooDear, Palette.Hex("#8a94a6")) };
            int cw = big ? 164 : 96, ch = big ? 72 : 40, cx = big ? 300 : 240, cy = big ? 150 : 92, cp = big ? 172 : 104;
            for (var i = 0; i < cards.Length; i++)
            {
                var (name, style, color) = cards[i];
                Kit.Card(a, cx + i * cp, cy, cw, ch, 6, style);
                Kit.Text(a, name, cx + i * cp + cw / 2f, cy + (ch - 7 * z) / 2f, color, z, .5f);
            }

            Kit.Text(a, "Size 4", 16, big ? 216 : 150, Palette.White, 4, 0, true);
            Kit.Text(a, "Size 2 with a rim", big ? 300 : 240, big ? 250 : 150, Palette.White, 2, 0, true);
            Kit.Text(a, "Size 1 with a rim", big ? 300 : 240, big ? 290 : 172, Palette.White, 1, 0, true);
        }
    }
}
