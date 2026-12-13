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

        /// <summary>The kit on one sheet (docs/design-system.md → Parts): a glass panel with the text colours and sizes, the bars thin and full, the keys of the menu row (plain, lit,
        /// docked, off), tabs, cards, corner brackets, and every icon. A phone draws the same at its larger sizes.</summary>
        static void Sample(RectTransform a, bool big)
        {
            float z = big ? 1.6f : 1f;
            int Z(float v) => Mathf.RoundToInt(v * z);
            Kit.Card(a, Z(12), Z(12), Z(300), Z(150), 6, FrameStyle.Glass);
            Kit.Text(a, "Titles size 2", Z(24), Z(22), Palette.Ink, 2 * z, 0, TextLook.Glow);
            var colours = new[] { ("Text", Palette.Text), ("Label", Palette.Label), ("Dim", Palette.Dim), ("Gold", Palette.Gold), ("Good", Palette.Good), ("Bad", Palette.Bad), ("Orange", Palette.Chosen), ("Lode", Palette.LodeText), ("Antimatter", Palette.AntimatterText) };
            for (var i = 0; i < colours.Length; i++) Kit.Text(a, colours[i].Item1, Z(24 + i % 3 * 92), Z(48 + i / 3 * 14), colours[i].Item2, z);
            var bars = new[] { (BarKind.Hp, "Hull", 100f, 100f), (BarKind.Shield, "Shield", 21f, 50f), (BarKind.Cargo, "Cargo", 300f, 700f), (BarKind.Xp, "XP", 58f, 165f) };
            for (var i = 0; i < bars.Length; i++)
            {
                var (kind, name, v, max) = bars[i];
                Kit.Bar(a, Z(24), Z(96 + i * 13), Z(270), Z(9), kind, name, z, Z(46), Z(64)).Set(v, max);
            }
            Kit.Bar(a, Z(330), Z(140), Z(220), Z(16), BarKind.Cargo, "Full bar", z).Set(420, 700);
            var menu = new[] { "Fit", "Lab", "Missions", "Map", "Settings", "Trade", "Garage" };
            int kw = MenuRow.KeyWidth(big), kh = MenuRow.KeyHeight(big);
            for (var i = 0; i < menu.Length; i++)
            {
                var b = Kit.Button(a, Z(330) + i * (kw + 6), Z(14), kw, kh, menu[i], null, .8f * z, menu[i], .85f * z);
                b.SetDocked(i >= 5);
                if (i == 1 || i == 6) b.SetOn(true);
            }
            Kit.Button(a, Z(330), Z(14) + kh + Z(10), Z(70), Z(24), "Off", null, z).Interactable = false;
            Kit.Tabs(a, Z(410), Z(14) + kh + Z(10), Z(24), new[] { "Sell", "Buy", "Cells" }, 0, null, z);
            var cards = new[] { ("Row", FrameStyle.Row, Palette.Text), ("Chosen", FrameStyle.Chosen, Palette.ChosenText), ("Off", FrameStyle.Off, Palette.Dim), ("Field", FrameStyle.Field, Palette.Text) };
            for (var i = 0; i < cards.Length; i++)
            {
                var (name, style, colour) = cards[i];
                Kit.Card(a, Z(330 + i * 86), Z(170), Z(80), Z(34), 4, style);
                Kit.Text(a, name, Z(330 + i * 86) + Z(40), Z(170) + Z(13), colour, z, .5f);
            }
            Kit.Brackets(a, Z(330), Z(214), Z(160), Z(50), Z(10), Palette.Holo, big ? 2 : 1);
            Kit.Text(a, "Corner brackets", Z(410), Z(235), Palette.Label, z, .5f);
            for (var i = 0; i < Icons.Ids.Length; i++)
                Kit.Icon(a, Icons.Ids[i], Z(30 + i % 10 * 30), Z(190 + i / 10 * 32), z);
            Kit.Text(a, "Size 4", Z(24), Z(262), Palette.White, 4 * z, 0, TextLook.Rim);
            Kit.Text(a, "Size 1 over the world, with a rim", Z(200), Z(272), Palette.White, z, 0, TextLook.Rim);
        }
    }
}
