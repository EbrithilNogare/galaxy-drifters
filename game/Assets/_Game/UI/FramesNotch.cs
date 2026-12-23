using UnityEngine;

namespace GD.UI
{
    /// <summary>The notched look (decisions 2026-12-20, board 33 of the design canvas): a frame whose outline is chamfered and stepped instead of rounded, bold at the corners,
    /// the key that is a square with two cut corners, and the soft light round it. All 9-sliced and made once, like the rest of <see cref="Frames"/>.</summary>
    public static partial class Frames
    {
        /// <summary>The notch sizes in units: a small one (the status panel) and a big one (a menu screen): corner cut, how far the step is from the corner, how deep the step is.</summary>
        public static readonly (int c, int j, int g) NotchSmall = (5, 14, 3), NotchBig = (8, 26, 4);

        /// <summary>The outline of a notched frame w × h (any unit): the top-left and bottom-right corners cut, a step down in the top edge near the right and a step up in the bottom edge near the left,
        /// the other two corners cut a little less. The steps are 45 degrees. Needs j &gt; c.</summary>
        public static Vector2[] NotchPoints(float w, float h, float c, float j, float g) => new[]
        {
            new Vector2(0, c), new Vector2(c, 0), new Vector2(w - j - g, 0), new Vector2(w - j, g), new Vector2(w - c, g), new Vector2(w, g + c),
            new Vector2(w, h - c), new Vector2(w - c, h), new Vector2(j + g, h), new Vector2(j, h - g), new Vector2(c, h - g), new Vector2(0, h - g - c),
        };

        /// <summary>The fixed border of a notched frame, left and right / top and bottom, in units: the corner and the step must fit inside it.</summary>
        public static (int across, int down) NotchBorder(int c, int j, int g) => (j + g + 2, c + g + 2);

        /// <summary>A notched frame (see <see cref="NotchPoints"/>), 9-sliced: stretch it to any size at least twice its border. The bold strokes at the top-left corner, the step and the bottom-right corner are the
        /// frame's top colour at full strength.</summary>
        public static Sprite Notch((int c, int j, int g) size, FrameStyle style)
        {
            var key = $"notch{size.c}_{size.j}_{size.g}";
            if (Cache.TryGetValue((key, 0, style), out var cached) && cached) return cached;
            int k = TexelsPerUnit;
            var (across, down) = NotchBorder(size.c, size.j, size.g);
            int w = (2 * across + 2) * k, h = (2 * down + 2) * k;
            float c = size.c * k, j = size.j * k, g = size.g * k;
            var shape = NotchPoints(w, h, c, j, g);
            var px = Shapes.Draw(w, h, (x, y) => Shapes.Polygon(x, y, shape), style.Fill, style.Edge, style.Top, EdgeUnits * k, k * 1.5f);
            var bold = new Color32(style.Top.r, style.Top.g, style.Top.b, 235);
            var strokes = new[]
            {
                new[] { new Vector2(0, c + 16 * k), new Vector2(0, c), new Vector2(c, 0), new Vector2(c + 20 * k, 0) },
                new[] { new Vector2(w - j - g, 0), new Vector2(w - j, g), new Vector2(w - j + 10 * k, g) },
                new[] { new Vector2(w, h - c - 16 * k), new Vector2(w, h - c), new Vector2(w - c, h), new Vector2(w - c - 20 * k, h) },
            };
            Stroke(px, w, h, strokes, 1.4f * k, bold, (x, y) => Shapes.Polygon(x, y, shape));
            return Cache[(key, 0, style)] = Make(px, w, h, new Vector4(across * k, down * k, across * k, down * k));
        }

        /// <summary>Paints each polyline 2 × <paramref name="half"/> texels wide over the texels that are inside the shape (a bold stroke on the edge).</summary>
        static void Stroke(Color32[] px, int w, int h, Vector2[][] lines, float half, Color32 colour, System.Func<float, float, float> dist)
        {
            for (var j = 0; j < h; j++)
                for (var i = 0; i < w; i++)
                {
                    var d = dist(i + .5f, j + .5f);
                    if (d > .5f || d < -2.6f * TexelsPerUnit) continue;
                    var near = float.MaxValue;
                    foreach (var line in lines) for (var s = 1; s < line.Length; s++) near = Mathf.Min(near, Shapes.Segment(i + .5f, j + .5f, line[s - 1], line[s]));
                    var a = Shapes.Clamp01(half - near + .5f) * Shapes.Clamp01(.5f - d) * (colour.a / 255f);
                    if (a <= 0f) continue;
                    var old = px[j * w + i];
                    var oa = old.a / 255f;
                    var outA = a + oa * (1f - a);
                    px[j * w + i] = new Color32((byte)((colour.r * a + old.r * oa * (1f - a)) / outA), (byte)((colour.g * a + old.g * oa * (1f - a)) / outA), (byte)((colour.b * a + old.b * oa * (1f - a)) / outA), (byte)(outA * 255f));
                }
        }

        static Vector2[] CutPoints(float w, float h, float c) => new[] { new Vector2(c, 0), new Vector2(w, 0), new Vector2(w, h - c), new Vector2(w - c, h), new Vector2(0, h), new Vector2(0, c) };

        /// <summary>A key or label that is a square with two cut corners (top-left and bottom-right) of <paramref name="c"/> units; 9-sliced, any size at least 2 c + 2.</summary>
        public static Sprite Cut(int c, FrameStyle style)
        {
            var key = "cut" + c;
            if (Cache.TryGetValue((key, 0, style), out var cached) && cached) return cached;
            int k = TexelsPerUnit, b = c + 1, w = (2 * b + 2) * k;
            var shape = CutPoints(w, w, c * k);
            var px = Shapes.Draw(w, w, (x, y) => Shapes.Polygon(x, y, shape), style.Fill, style.Edge, style.Top, EdgeUnits * k, k * 1.5f);
            return Cache[(key, 0, style)] = Make(px, w, w, new Vector4(b * k, b * k, b * k, b * k));
        }

        /// <summary>The corner brackets of a box with two cut corners of <paramref name="c"/> units: lines <paramref name="line"/> wide and <paramref name="length"/> long along the edge from each corner, across the cut at the two that are cut.
        /// White on clear (tint it), 9-sliced like <see cref="Cut"/>.</summary>
        public static Sprite CutBrackets(int c, int length, int line)
        {
            var key = $"cutbrackets{c}_{length}";
            if (Cache.TryGetValue((key, line, default), out var cached) && cached) return cached;
            int k = TexelsPerUnit, b = c + length + 1, w = (2 * b + 2) * k;
            float cut = c * k, far = (c + length) * k;
            var shape = CutPoints(w, w, cut);
            var px = new Color32[w * w];
            var strokes = new[]
            {
                new[] { new Vector2(0, far), new Vector2(0, cut), new Vector2(cut, 0), new Vector2(far, 0) },
                new[] { new Vector2(w, w - far), new Vector2(w, w - cut), new Vector2(w - cut, w), new Vector2(w - far, w) },
                new[] { new Vector2(w - length * k, 0), new Vector2(w, 0), new Vector2(w, length * k) },
                new[] { new Vector2(0, w - length * k), new Vector2(0, w), new Vector2(length * k, w) },
            };
            Stroke(px, w, w, strokes, line * k, new Color32(255, 255, 255, 255), (x, y) => Shapes.Polygon(x, y, shape));
            return Cache[(key, line, default)] = Make(px, w, w, new Vector4(b * k, b * k, b * k, b * k));
        }

        /// <summary>A soft light round a <see cref="Cut"/> key, reaching <paramref name="reach"/> units out; sliced like it (put it under the key, larger by the reach on every side).</summary>
        public static Sprite CutGlow(int c, int reach, Color32 colour)
        {
            if (Glows.TryGetValue((2000 + c, reach, colour), out var cached) && cached) return cached;
            int k = TexelsPerUnit, b = c + reach + 1, w = (2 * b + 2) * k;
            float pad = reach * k;
            var shape = CutPoints(w - 2 * pad, w - 2 * pad, c * k);
            var px = Shapes.Glow(w, w, (x, y) => Shapes.Polygon(x - pad, y - pad, shape), colour, pad);
            return Glows[(2000 + c, reach, colour)] = Make(px, w, w, new Vector4(b * k, b * k, b * k, b * k));
        }
    }
}
