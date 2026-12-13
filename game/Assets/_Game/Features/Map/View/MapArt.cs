using System.Collections.Generic;
using GD.Features.Map.Sim;
using GD.UI;
using UnityEngine;

namespace GD.Features.Map.View
{
    /// <summary>The pictures the map draws that are not UI parts: a soft round light (every star's glow) and the baked dust of a galaxy. Both are made by code, once, and kept.</summary>
    static class MapArt
    {
        static Sprite soft;
        static readonly Dictionary<string, Texture2D> Dusts = new Dictionary<string, Texture2D>();

        /// <summary>A white disc that is bright in the middle and fades to nothing at its edge (tint it with the Image's colour).</summary>
        public static Sprite Soft()
        {
            if (soft) return soft;
            const int n = 64;
            var px = new Color32[n * n];
            for (var j = 0; j < n; j++)
                for (var i = 0; i < n; i++)
                {
                    var d = Mathf.Sqrt((i + .5f - n / 2f) * (i + .5f - n / 2f) + (j + .5f - n / 2f) * (j + .5f - n / 2f)) / (n / 2f);
                    var a = Mathf.Clamp01(1f - d);
                    px[j * n + i] = new Color32(255, 255, 255, (byte)(a * a * 255f));
                }
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, name = "Map soft" };
            tex.SetPixels32(px); tex.Apply();
            return soft = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(.5f, .5f), n);
        }

        /// <summary>The dust of a galaxy as a picture: each speck a small soft dot, added together and tone mapped, blue in the thin parts and nearly white where it is thick. It covers the rectangle
        /// (<paramref name="x0"/>, <paramref name="y0"/>) to (<paramref name="x1"/>, <paramref name="y1"/>) of the galaxy's own units; the screen puts it on that rectangle.</summary>
        public static Texture2D Dust(string key, System.Func<Speck[]> make, float x0, float y0, float x1, float y1, int width)
        {
            if (Dusts.TryGetValue(key, out var cached) && cached) return cached;   // made once: the specks are not even worked out again
            var specks = make();
            int w = width, h = Mathf.Max(32, Mathf.RoundToInt(width * (y1 - y0) / (x1 - x0)));
            var acc = new float[w * h * 3];
            void Splat(float cx, float cy, float r, float strength, float hot)
            {
                int ix0 = Mathf.Max(0, Mathf.FloorToInt(cx - r)), ix1 = Mathf.Min(w - 1, Mathf.CeilToInt(cx + r)), iy0 = Mathf.Max(0, Mathf.FloorToInt(cy - r)), iy1 = Mathf.Min(h - 1, Mathf.CeilToInt(cy + r));
                for (var y = iy0; y <= iy1; y++)
                    for (var x = ix0; x <= ix1; x++)
                    {
                        var d = Mathf.Sqrt((x + .5f - cx) * (x + .5f - cx) + (y + .5f - cy) * (y + .5f - cy)) / r;
                        if (d >= 1f) continue;
                        var a = (1f - d) * (1f - d) * strength;
                        var k = (y * w + x) * 3;
                        acc[k] += a * (.26f + .62f * hot); acc[k + 1] += a * (.52f + .42f * hot); acc[k + 2] += a * (1f - .05f * hot);
                    }
            }
            foreach (var s in specks)
            {
                float cx = (s.X - x0) / (x1 - x0) * w, cy = (s.Y - y0) / (y1 - y0) * h, hot = s.Bright * s.Bright;
                Splat(cx, cy, 1.3f + 2.2f * s.Bright, .08f + .22f * s.Bright, hot);   // the speck
                if (s.Bright > .5f) Splat(cx, cy, 9f + 9f * s.Bright, .012f * s.Bright, hot);   // the light round a bright one: arms read as light, not as grains
            }
            var px = new Color32[w * h];
            for (var j = 0; j < h; j++)
                for (var i = 0; i < w; i++)
                {
                    var k = (j * w + i) * 3;
                    float r = 1f - Mathf.Exp(-1.7f * acc[k]), g = 1f - Mathf.Exp(-1.7f * acc[k + 1]), b = 1f - Mathf.Exp(-1.7f * acc[k + 2]);
                    var alpha = Mathf.Max(r, Mathf.Max(g, b));
                    px[(h - 1 - j) * w + i] = alpha <= 0.002f ? default : new Color32((byte)(r / alpha * 255f), (byte)(g / alpha * 255f), (byte)(b / alpha * 255f), (byte)(alpha * 255f));   // texture row 0 is the bottom
                }
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, name = "Map dust " + key };
            tex.SetPixels32(px); tex.Apply();
            Dusts[key] = tex;
            return tex;
        }
    }
}
