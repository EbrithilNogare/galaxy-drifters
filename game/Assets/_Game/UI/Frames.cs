using System.Collections.Generic;
using UnityEngine;

namespace GD.UI
{
    /// <summary>The 9-sliced sprites of panels, keys, hexagons and glows, made once from <see cref="Shapes"/> and kept. They are drawn at <see cref="TexelsPerUnit"/>
    /// texels a GUI unit, with mipmaps and smooth filtering, so an edge stays smooth from a desktop made smaller to a large phone; a border of n units stays n units.</summary>
    public static class Frames
    {
        /// <summary>Texels per GUI unit: the canvas is at most about 4 real pixels a unit (a large phone), so a sprite is never blown up.</summary>
        public const int TexelsPerUnit = 4;
        /// <summary>The edge line of every frame, in units.</summary>
        public const float EdgeUnits = 1f;

        static readonly Dictionary<(string, int, FrameStyle), Sprite> Cache = new();
        static readonly Dictionary<(int, int, Color32), Sprite> Glows = new();

        /// <summary>A rounded panel, key or row: corners of <paramref name="radius"/> units, straight edges that grow.</summary>
        public static Sprite Panel(int radius, FrameStyle style)
        {
            radius = Mathf.Max(1, radius);
            if (Cache.TryGetValue(("panel", radius, style), out var cached) && cached) return cached;
            int k = TexelsPerUnit, b = radius + 1, w = (2 * b + 2) * k;
            float r = radius * k;
            var px = Shapes.Draw(w, w, (x, y) => Shapes.RoundBox(x, y, w, w, r), style.Fill, style.Edge, style.Top, EdgeUnits * k, r * .5f + k);
            return Cache[("panel", radius, style)] = Make(px, w, w, new Vector4(b * k, b * k, b * k, b * k));
        }

        /// <summary>The fixed left and right part of a hexagon plate h units high: its point and a unit more.</summary>
        public static int PlateBorder(int h) => Mathf.CeilToInt(h / 4f) + 1;

        /// <summary>Narrowest a plate h high can be without squeezing its points.</summary>
        public static int PlateMinWidth(int h) => 2 * PlateBorder(h);

        /// <summary>A hexagon plate h units high, pointed left and right; it stretches across only (the honeycomb's cells, the old plates).</summary>
        public static Sprite Plate(int h, FrameStyle style)
        {
            if (Cache.TryGetValue(("plate", h, style), out var cached) && cached) return cached;
            int k = TexelsPerUnit, b = PlateBorder(h), w = (2 * b + 2) * k, ht = h * k;
            var px = Shapes.Draw(w, ht, (x, y) => Shapes.HexBox(x, y, w, ht), style.Fill, style.Edge, style.Top, EdgeUnits * k, k * 1.5f);
            return Cache[("plate", h, style)] = Make(px, w, ht, new Vector4(b * k, 0, b * k, 0));
        }

        /// <summary>A soft light round a rounded frame of <paramref name="radius"/> units, reaching <paramref name="reach"/> units out. Put it under the frame, larger by the reach on every side.</summary>
        public static Sprite Glow(int radius, int reach, Color32 colour)
        {
            if (Glows.TryGetValue((radius, reach, colour), out var cached) && cached) return cached;
            int k = TexelsPerUnit, b = radius + reach + 1, w = (2 * b + 2) * k;
            float pad = reach * k, r = radius * k;
            var px = Shapes.Glow(w, w, (x, y) => Shapes.RoundBox(x - pad, y - pad, w - 2 * pad, w - 2 * pad, r), colour, pad);
            return Glows[(radius, reach, colour)] = Make(px, w, w, new Vector4(b * k, b * k, b * k, b * k));
        }

        /// <summary>A white disc (dots of the map, the station; tint it with the Image's colour).</summary>
        public static Sprite Disc() => Round("disc", 0f);

        /// <summary>A white ring, <paramref name="width"/> of its radius wide (the map's rim, the level's ring).</summary>
        public static Sprite Ring(float width) => Round("ring" + width.ToString(System.Globalization.CultureInfo.InvariantCulture), width);

        static Sprite Round(string key, float width)
        {
            if (Cache.TryGetValue((key, 0, default), out var cached) && cached) return cached;
            const int n = 128;
            var px = new Color32[n * n];
            float c = n / 2f, outer = c - 1f, inner = width > 0 ? outer - width * c : -1f;
            for (var j = 0; j < n; j++)
                for (var i = 0; i < n; i++)
                {
                    var d = Mathf.Sqrt((i + .5f - c) * (i + .5f - c) + (j + .5f - c) * (j + .5f - c));
                    var a = Shapes.Clamp01(outer - d + .5f) * (inner < 0 ? 1f : Shapes.Clamp01(d - inner + .5f));
                    if (a > 0f) px[j * n + i] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            return Cache[(key, 0, default)] = Make(px, n, n, Vector4.zero, n);
        }

        /// <summary>Texels (row 0 on top) → a sprite with mipmaps and smooth filtering. Border = left, bottom, right, top, in texels.
        /// <paramref name="pixelsPerUnit"/> defaults to <see cref="TexelsPerUnit"/> × 100, the canvas's reference: a texel is a quarter of a GUI unit.</summary>
        public static Sprite Make(Color32[] top, int w, int h, Vector4 border, float pixelsPerUnit = TexelsPerUnit * 100f)
        {
            var bottom = new Color32[top.Length];
            for (var y = 0; y < h; y++) System.Array.Copy(top, y * w, bottom, (h - 1 - y) * w, w);
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, true) { filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave, mipMapBias = -.5f };
            tex.SetPixels32(bottom);
            tex.Apply(true, false);   // readable: the tests look at the texels
            var sprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), pixelsPerUnit, 0, SpriteMeshType.FullRect, border);
            sprite.hideFlags = HideFlags.HideAndDontSave; // runtime-made: a scene change must not unload what no scene uses
            return sprite;
        }
    }
}
