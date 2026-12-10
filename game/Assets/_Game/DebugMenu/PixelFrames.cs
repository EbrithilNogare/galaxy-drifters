using System.Collections.Generic;
using UnityEngine;

namespace GD.DebugMenu
{
    /// <summary>Plain stand-ins for the pixel frames of the UI kit (task ui-kit), drawn by code with the colours of design/hud.js:
    /// a long hexagon plate (9-sliced across, so it can be any width) and a square-cornered box. Point filter, one texel = one art pixel.</summary>
    public static class PixelFrames
    {
        static readonly Color Outline = Hex("#07070c"), Light = Hex("#8793a8"), Dark = Hex("#465066"), Fill = Hex("#0e1424e8");
        static readonly Color AccentLight = Hex("#ffc07a"), AccentDark = Hex("#b5641a"), AccentFill = Hex("#3a210ef0");
        static readonly Dictionary<(int, int, bool), Sprite> Cache = new();

        public static Color Hex(string html) => ColorUtility.TryParseHtmlString(html, out var c) ? c : Color.magenta;

        /// <summary>A hexagon plate pointed left and right, w × h art pixels; accent = the orange "on" look.</summary>
        public static Sprite Plate(int w, int h, bool accent = false)
        {
            if (Cache.TryGetValue((w, h, accent), out var cached) && cached) return cached;
            var slant = Mathf.Max(2, Mathf.RoundToInt(h / 2f * 0.577f)); // how far the pointed ends reach in: a regular hexagon at 60°
            var pixels = new Color[w * h];
            float halfW = w / 2f, halfH = h / 2f, len = Mathf.Sqrt(halfH * halfH + slant * slant);
            for (var y = 0; y < h; y++)
                for (var x = 0; x < w; x++)
                {
                    float dx = Mathf.Abs(x + 0.5f - halfW), dy = y + 0.5f - halfH;
                    var depth = Mathf.Min(halfH - Mathf.Abs(dy), ((halfW - dx) * halfH - Mathf.Abs(dy) * slant) / len); // pixels from the edge
                    pixels[y * w + x] = Shade(depth, dy > 0, accent);
                }
            return Make(w, h, pixels, new Vector4(slant + 1, 0, slant + 1, 0), accent, w, h);
        }

        /// <summary>A rectangle with a black outline and a light-and-dark metal border; size is the art-pixel side of its picture, 9-sliced.</summary>
        public static Sprite Box()
        {
            const int n = 12;
            if (Cache.TryGetValue((n, 0, false), out var cached) && cached) return cached;
            var pixels = new Color[n * n];
            for (var y = 0; y < n; y++)
                for (var x = 0; x < n; x++)
                {
                    float left = x, right = n - 1 - x, bottom = y, top = n - 1 - y, edge = Mathf.Min(Mathf.Min(left, right), Mathf.Min(top, bottom));
                    pixels[y * n + x] = Shade(edge + 0.5f, edge == left || edge == top, false); // light on the left and top, dark on the right and bottom
                }
            return Make(n, n, pixels, new Vector4(4, 4, 4, 4), false, n, 0);
        }

        /// <summary>Outside is clear, then a black outline, a 2-pixel border (light above, dark below), then the plate's fill.</summary>
        static Color Shade(float depth, bool upperHalf, bool accent)
        {
            if (depth < 0) return Color.clear;
            if (depth < 1) return Outline;
            if (depth < 3) return upperHalf ? (accent ? AccentLight : Light) : (accent ? AccentDark : Dark);
            return accent ? AccentFill : Fill;
        }

        static Sprite Make(int w, int h, Color[] pixels, Vector4 border, bool accent, int keyW, int keyH)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            tex.SetPixels(pixels);
            tex.Apply(false, true);
            var sprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border); // 100 = the canvas's reference pixels per unit: a sliced border of 4 texels stays 4 art pixels
            sprite.hideFlags = HideFlags.HideAndDontSave; // runtime-made: keep them when a scene change unloads what nothing in a scene uses
            Cache[(keyW, keyH, accent)] = sprite;
            return sprite;
        }
    }
}
