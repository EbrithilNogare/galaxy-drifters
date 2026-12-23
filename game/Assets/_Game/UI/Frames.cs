using System.Collections.Generic;
using UnityEngine;

namespace GD.UI
{
    /// <summary>The 9-sliced sprites of panels, keys, hexagons and glows, made once from <see cref="Shapes"/> and kept. They are drawn at <see cref="TexelsPerUnit"/>
    /// texels a GUI unit, with mipmaps and smooth filtering, so an edge stays smooth from a desktop made smaller to a large phone; a border of n units stays n units.</summary>
    public static partial class Frames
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

        /// <summary>A hexagon plate h units high, pointed left and right; it stretches across only (hexagons pointed left and right, proposal pictures).</summary>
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

        /// <summary>A hexagon h units high standing on a point (the HUD's level, menu keys and map), drawn whole (not sliced: show it at its own size, w = <see cref="HexWidth"/>).</summary>
        public static Sprite Hex(int h, FrameStyle style)
        {
            if (Cache.TryGetValue(("hex", h, style), out var cached) && cached) return cached;
            int k = TexelsPerUnit, ht = h * k, w = Mathf.CeilToInt(HexWidth(h) * k);
            var px = Shapes.Draw(w, ht, (x, y) => Shapes.Hexagon(x, y, w, ht), style.Fill, style.Edge, style.Top, EdgeUnits * k, ht * .28f);
            return Cache[("hex", h, style)] = Make(px, w, ht, Vector4.zero);
        }

        /// <summary>The width of a hexagon h high that stands on a point.</summary>
        public static float HexWidth(float h) => h * 0.8660254f;

        /// <summary>A white hexagon line <paramref name="line"/> units wide just inside the edge of a hexagon h high (tint it; fill it radially from the top for a gauge along the edge).</summary>
        public static Sprite HexRing(int h, float line)
        {
            var key = "hexring" + line.ToString(System.Globalization.CultureInfo.InvariantCulture);
            if (Cache.TryGetValue((key, h, default), out var cached) && cached) return cached;
            int k = TexelsPerUnit, ht = h * k, w = Mathf.CeilToInt(HexWidth(h) * k);
            var white = new Color32(255, 255, 255, 255);
            var px = Shapes.Draw(w, ht, (x, y) => Shapes.Hexagon(x, y, w, ht), default, white, white, line * k, 0);
            return Cache[(key, h, default)] = Make(px, w, ht, Vector4.zero);
        }

        /// <summary>One side of <see cref="HexRing"/>, the same line from corner to corner: <paramref name="side"/> 0 to 5, clockwise from the top point (0: the upper right).</summary>
        public static Sprite HexSide(int h, float line, int side)
        {
            var key = "hexside" + side + line.ToString(System.Globalization.CultureInfo.InvariantCulture);
            if (Cache.TryGetValue((key, h, default), out var cached) && cached) return cached;
            int k = TexelsPerUnit, ht = h * k, w = Mathf.CeilToInt(HexWidth(h) * k);
            var white = new Color32(255, 255, 255, 255);
            var px = Shapes.Draw(w, ht, (x, y) => Shapes.Hexagon(x, y, w, ht), default, white, white, line * k, 0);
            for (var i = 0; i < px.Length; i++)
            {
                float x = i % w + .5f - w / 2f, y = i / w + .5f - ht / 2f;   // rows from the top
                if (Mathf.FloorToInt(Mathf.Repeat(Mathf.Atan2(x, -y) * Mathf.Rad2Deg, 360f) / 60f) != side) px[i] = default;
            }
            return Cache[(key, h, default)] = Make(px, w, ht, Vector4.zero);
        }

        /// <summary>A soft light round a hexagon h high, reaching <paramref name="reach"/> units out (a lit hexagon key); the sprite is h + 2 reach high.</summary>
        public static Sprite HexGlow(int h, int reach, Color32 colour)
        {
            if (Glows.TryGetValue((-h, reach, colour), out var cached) && cached) return cached;
            int k = TexelsPerUnit, ht = (h + 2 * reach) * k, w = Mathf.CeilToInt((HexWidth(h) + 2 * reach) * k);
            float pad = reach * k;
            var px = Shapes.Glow(w, ht, (x, y) => Shapes.Hexagon(x - pad, y - pad, w - 2 * pad, ht - 2 * pad), colour, pad);
            return Glows[(-h, reach, colour)] = Make(px, w, ht, Vector4.zero);
        }

        /// <summary>A slanted bar h units high leaning <paramref name="slant"/> units forward; it stretches across only (the HUD's and the Fit screen's stat bars).</summary>
        public static Sprite Slant(int h, int slant, FrameStyle style)
        {
            var key = "slant" + slant;
            if (Cache.TryGetValue((key, h, style), out var cached) && cached) return cached;
            int k = TexelsPerUnit, b = slant + 1, w = (2 * b + 2) * k, ht = h * k;
            var px = Shapes.Draw(w, ht, (x, y) => Shapes.Slant(x, y, w, ht, slant * k), style.Fill, style.Edge, style.Top, EdgeUnits * k, k);
            return Cache[(key, h, style)] = Make(px, w, ht, new Vector4(b * k, 0, b * k, 0));
        }

        /// <summary>A soft light round a slanted bar h high, reaching <paramref name="reach"/> units out on every side; sliced like <see cref="Slant"/>.</summary>
        public static Sprite SlantGlow(int h, int slant, int reach, Color32 colour)
        {
            if (Glows.TryGetValue((1000 * h + slant, reach, colour), out var cached) && cached) return cached;
            int k = TexelsPerUnit, b = slant + reach + 1, w = (2 * b + 2) * k, ht = (h + 2 * reach) * k;
            float pad = reach * k;
            var px = Shapes.Glow(w, ht, (x, y) => Shapes.Slant(x - pad, y - pad, w - 2 * pad, ht - 2 * pad, slant * k), colour, pad);
            return Glows[(1000 * h + slant, reach, colour)] = Make(px, w, ht, new Vector4(b * k, 0, b * k, 0));
        }

        /// <summary>One tile of a pattern on a bar h units high that leans <paramref name="slant"/> units, white on clear (tint it): <c>"stripes"</c>, hazard stripes leaning like the bar
        /// (a full hold; tile it across, Image.Type.Tiled); <c>"chevrons"</c>, thin chevrons pointing forward (a repair; tiled); <c>"tick"</c>, one thin line leaning like the bar (a tenth of a gauge; not tiled, slant + 1 units wide).</summary>
        public static Sprite Pattern(string kind, int h, int slant)
        {
            var key = "pat" + kind + slant;
            if (Cache.TryGetValue((key, h, default), out var cached) && cached) return cached;
            int k = TexelsPerUnit, ht = h * k, w = (kind == "stripes" ? 2 * h : kind == "tick" ? slant + 1 : 5) * k;
            float lean = slant / (float)h, period = w;
            var px = new Color32[w * ht];
            for (var j = 0; j < ht; j++)
                for (var i = 0; i < w; i++)
                {
                    float x = i + .5f, y = ht - j - .5f, a;   // y up from the bottom
                    if (kind == "stripes")
                    {
                        var u = ((x - y * lean) % period + period) % period;   // a band half the period wide, leaning as the bar does
                        a = Shapes.Clamp01(Mathf.Min(u, period / 2f - u) + .5f);
                    }
                    else if (kind == "tick") a = Shapes.Clamp01(.5f * k - Mathf.Abs(x - .5f * k - y * lean) + .5f);
                    else a = Shapes.Clamp01(.5f * k - Mathf.Abs(x - (3.2f * k - Mathf.Abs(y - ht / 2f) * .7f)) + .5f);
                    if (a > 0f) px[j * w + i] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            var sprite = Make(px, w, ht, Vector4.zero);
            if (kind != "tick") sprite.texture.wrapMode = TextureWrapMode.Repeat;
            return Cache[(key, h, default)] = sprite;
        }

        /// <summary>A soft white light, brightest in the middle and gone at the edge (a star's glow; tint it).</summary>
        public static Sprite Soft()
        {
            if (Cache.TryGetValue(("soft", 0, default), out var cached) && cached) return cached;
            const int n = 64;
            var px = new Color32[n * n];
            for (var j = 0; j < n; j++)
                for (var i = 0; i < n; i++)
                {
                    var d = Mathf.Sqrt((i + .5f - n / 2f) * (i + .5f - n / 2f) + (j + .5f - n / 2f) * (j + .5f - n / 2f)) / (n / 2f);
                    var a = Shapes.Clamp01(1f - d);
                    px[j * n + i] = new Color32(255, 255, 255, (byte)(a * a * 255f));
                }
            return Cache[("soft", 0, default)] = Make(px, n, n, Vector4.zero, n);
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
