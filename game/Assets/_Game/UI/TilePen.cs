using System;
using UnityEngine;

namespace GD.UI
{
    /// <summary>Draws thin white lines on one tile of a repeating pattern, in GUI units (y down). What crosses an edge of the tile comes back in at the other side, so the tile never shows a seam.</summary>
    public sealed class TilePen
    {
        /// <summary>The width of every line, in units.</summary>
        const float LineUnits = .9f;
        const int K = Frames.TexelsPerUnit;

        readonly float[] cover;

        /// <summary>The tile's size in texels.</summary>
        public readonly int Width, Height;

        public TilePen(int width, int height)
        {
            Width = width * K; Height = height * K;
            cover = new float[Width * Height];
        }

        /// <summary>The tile, row 0 on top, for <see cref="Frames.Make"/>.</summary>
        public Color32[] Texels()
        {
            var px = new Color32[cover.Length];
            for (var i = 0; i < px.Length; i++) px[i] = new Color32(255, 255, 255, (byte)(cover[i] * 255f + .5f));
            return px;
        }

        /// <summary>A line through the points x, y, x, y, ...: flat ends, round bends (also where it closes).</summary>
        public void Line(params float[] at)
        {
            var points = new Vector2[at.Length / 2];
            for (var i = 0; i < points.Length; i++) points[i] = new Vector2(at[2 * i], at[2 * i + 1]);
            Line(points);
        }

        void Line(Vector2[] p)
        {
            for (var i = 1; i < p.Length; i++) Stroke(p[i - 1], p[i]);
            for (var i = 1; i < p.Length - 1; i++) Dot(p[i].x, p[i].y, LineUnits / 2);
            if (p.Length > 2 && p[0] == p[^1]) Dot(p[0].x, p[0].y, LineUnits / 2);
        }

        void Stroke(Vector2 a, Vector2 b)
        {
            a *= K; b *= K;
            var along = b - a;
            var length = along.magnitude;
            if (length <= 0f) return;
            along /= length;
            const float half = LineUnits * K / 2f;
            Paint(Vector2.Min(a, b), Vector2.Max(a, b), half, (x, y) =>
            {
                float dx = x - a.x, dy = y - a.y, t = dx * along.x + dy * along.y, off = Math.Abs(dx * along.y - dy * along.x);
                return Shapes.Clamp01(half - off + .5f) * Shapes.Clamp01(Math.Min(t, length - t) + .5f);
            });
        }

        public void Cross(float x, float y, float r)
        {
            Line(x - r, y, x + r, y);
            Line(x, y - r, x, y + r);
        }

        public void Dot(float x, float y, float r) => Round(x, y, r, d => r * K - d);

        public void Ring(float x, float y, float r) => Round(x, y, r, d => LineUnits * K / 2f - Math.Abs(d - r * K));

        void Round(float x, float y, float r, Func<float, float> inside)
        {
            var c = new Vector2(x, y) * K;
            Paint(c, c, (r + LineUnits) * K, (px, py) => Shapes.Clamp01(inside((float)Math.Sqrt((px - c.x) * (px - c.x) + (py - c.y) * (py - c.y))) + .5f));
        }

        /// <summary>A hexagon line standing on a point, its corners <paramref name="r"/> from the middle.</summary>
        public void Hexagon(Vector2 middle, float r)
        {
            var p = new Vector2[7];
            for (var i = 0; i < 6; i++) p[i] = middle + r * new Vector2(Mathf.Cos((i + .5f) * Mathf.PI / 3f), Mathf.Sin((i + .5f) * Mathf.PI / 3f));
            p[6] = p[0];
            Line(p);
        }

        /// <summary>A filled triangle (an arrow's head) with the line's own width round it.</summary>
        public void Fill(float ax, float ay, float bx, float by, float cx, float cy)
        {
            var p = new[] { new Vector2(ax, ay) * K, new Vector2(bx, by) * K, new Vector2(cx, cy) * K };
            const float half = LineUnits * K / 2f;
            Paint(Vector2.Min(p[0], Vector2.Min(p[1], p[2])), Vector2.Max(p[0], Vector2.Max(p[1], p[2])), half, (x, y) => Shapes.Clamp01(half - Shapes.Polygon(x, y, p) + .5f));
        }

        /// <summary>Small capitals <paramref name="high"/> units high standing on y, drawn with the pen like a plan's stencil (corners cut as in the game's typeface); only the signs the patterns use.</summary>
        public void Letters(string words, float x, float y, float high)
        {
            float w = high * .72f, step = high * 1.14f;
            foreach (var letter in words)
            {
                if (letter == ' ') { x += high * .5f; continue; }
                foreach (var line in Strokes(letter))
                {
                    var p = new Vector2[line.Length / 2];
                    for (var i = 0; i < p.Length; i++) p[i] = new Vector2(x + line[2 * i] * w, y - high + line[2 * i + 1] * high);
                    Line(p);
                }
                x += letter == '1' ? high * .7f : step;
            }
        }

        /// <summary>A sign's lines in a box 1 × 1, y down.</summary>
        static float[][] Strokes(char letter) => letter switch
        {
            '1' => new[] { new[] { 0f, .2f, .4f, 0, .4f, 1 } },
            '4' => new[] { new[] { .6f, 0f, 0, .7f, 1, .7f }, new[] { .75f, .4f, .75f, 1 } },
            '8' => new[] { new[] { .2f, 0f, .8f, 0, 1, .2f, 1, .8f, .8f, 1, .2f, 1, 0, .8f, 0, .2f, .2f, 0 }, new[] { 0f, .48f, 1, .48f } },
            'A' => new[] { new[] { 0f, 1, 0, .3f, .3f, 0, .7f, 0, 1, .3f, 1, 1 }, new[] { 0f, .62f, 1, .62f } },
            'C' => new[] { new[] { 1f, 0, .2f, 0, 0, .2f, 0, .8f, .2f, 1, 1, 1 } },
            'D' => new[] { new[] { 0f, 0, .75f, 0, 1, .25f, 1, .75f, .75f, 1, 0, 1, 0, 0 } },
            'E' => new[] { new[] { 1f, 0, 0, 0, 0, 1, 1, 1 }, new[] { 0f, .5f, .85f, .5f } },
            'K' => new[] { new[] { 0f, 0, 0, 1 }, new[] { 1f, 0, .35f, .5f, 1, 1 }, new[] { 0f, .5f, .35f, .5f } },
            'M' => new[] { new[] { 0f, 1, 0, 0, .5f, .55f, 1, 0, 1, 1 } },
            _ => throw new ArgumentException($"TilePen has no sign '{letter}'"),
        };

        /// <summary>Puts a shape on the tile: every texel of the box (and <paramref name="pad"/> texels round it) takes the shape's cover where it is the stronger one.</summary>
        void Paint(Vector2 min, Vector2 max, float pad, Func<float, float, float> shape)
        {
            int x0 = Mathf.FloorToInt(min.x - pad - 1), x1 = Mathf.CeilToInt(max.x + pad + 1), y0 = Mathf.FloorToInt(min.y - pad - 1), y1 = Mathf.CeilToInt(max.y + pad + 1);
            for (var y = y0; y < y1; y++)
                for (var x = x0; x < x1; x++)
                {
                    var a = shape(x + .5f, y + .5f);
                    if (a <= 0f) continue;
                    var at = (y % Height + Height) % Height * Width + (x % Width + Width) % Width;
                    if (a > cover[at]) cover[at] = a;
                }
        }
    }
}
