using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace GD.UI
{
    /// <summary>One layer of a small drawing: an SVG path on a 24-unit grid, stroked (a line <see cref="Width"/> grid units wide, round ends) or filled (even-odd), in one colour.</summary>
    public readonly struct VectorLayer
    {
        public readonly string Path;
        public readonly Color32 Colour;
        public readonly float Width;   // 0: filled

        public VectorLayer(string path, Color32 colour, float width = 0f) { Path = path; Colour = colour; Width = width; }
    }

    /// <summary>Draws the icons of docs/design-system.md → Parts: SVG paths (M L H V C A Z, absolute and relative) flattened into lines and drawn with smooth edges
    /// into a texture, so an icon is a few lines of text and no picture file. Pure code apart from the texture made by <see cref="Frames.Make"/>.</summary>
    public static class VectorArt
    {
        /// <summary>The path as lines: a list of points per sub-path, and whether it is closed.</summary>
        public static List<(List<Vector2> points, bool closed)> Flatten(string d)
        {
            var paths = new List<(List<Vector2>, bool)>();
            List<Vector2> cur = null;
            Vector2 p = Vector2.zero, start = Vector2.zero;
            var tokens = Tokens(d);
            var i = 0;
            char cmd = 'M';
            float Num() => float.Parse(tokens[i++], CultureInfo.InvariantCulture);
            while (i < tokens.Count)
            {
                if (char.IsLetter(tokens[i][0])) cmd = tokens[i++][0];
                var rel = char.IsLower(cmd);
                Vector2 o = rel ? p : Vector2.zero;
                switch (char.ToUpperInvariant(cmd))
                {
                    case 'M':
                        p = o + new Vector2(Num(), Num()); start = p;
                        cur = new List<Vector2> { p }; paths.Add((cur, false));
                        cmd = rel ? 'l' : 'L';   // more pairs after a move are lines
                        break;
                    case 'L': p = o + new Vector2(Num(), Num()); cur.Add(p); break;
                    case 'H': p = new Vector2((rel ? p.x : 0) + Num(), p.y); cur.Add(p); break;
                    case 'V': p = new Vector2(p.x, (rel ? p.y : 0) + Num()); cur.Add(p); break;
                    case 'C':
                        {
                            Vector2 c1 = o + new Vector2(Num(), Num()), c2 = o + new Vector2(Num(), Num()), e = o + new Vector2(Num(), Num());
                            for (var t = 1; t <= 12; t++) { float u = t / 12f, v = 1 - u; cur.Add(v * v * v * p + 3 * v * v * u * c1 + 3 * v * u * u * c2 + u * u * u * e); }
                            p = e; break;
                        }
                    case 'A':
                        {
                            float rx = Num(), ry = Num(), rot = Num(), large = Num(), sweep = Num();
                            var e = o + new Vector2(Num(), Num());
                            Arc(cur, p, e, rx, ry, rot, large != 0, sweep != 0);
                            p = e; break;
                        }
                    case 'Z':
                        paths[paths.Count - 1] = (cur, true); p = start;
                        break;
                    default: throw new FormatException($"path command {cmd} is not drawn");
                }
            }
            return paths;
        }

        static List<string> Tokens(string d)
        {
            var list = new List<string>();
            var n = 0;
            while (n < d.Length)
            {
                var c = d[n];
                if (char.IsLetter(c) && c != 'e') { list.Add(c.ToString()); n++; continue; }
                if (c == ' ' || c == ',') { n++; continue; }
                var s = n++;
                var dot = c == '.';
                while (n < d.Length && (char.IsDigit(d[n]) || d[n] == '.' && !dot || d[n] == 'e'))
                {
                    if (d[n] == '.') dot = true;
                    n++;
                }
                list.Add(d.Substring(s, n - s));
            }
            return list;
        }

        /// <summary>SVG's elliptic arc from <paramref name="a"/> to <paramref name="b"/> (its end-point form turned into a centre and two angles), as 16 lines a half turn.</summary>
        static void Arc(List<Vector2> into, Vector2 a, Vector2 b, float rx, float ry, float rotDeg, bool large, bool sweep)
        {
            if (rx == 0 || ry == 0) { into.Add(b); return; }
            float phi = rotDeg * Mathf.Deg2Rad, cs = Mathf.Cos(phi), sn = Mathf.Sin(phi);
            float dx = (a.x - b.x) / 2, dy = (a.y - b.y) / 2, x1 = cs * dx + sn * dy, y1 = -sn * dx + cs * dy;
            rx = Mathf.Abs(rx); ry = Mathf.Abs(ry);
            var lambda = x1 * x1 / (rx * rx) + y1 * y1 / (ry * ry);
            if (lambda > 1) { rx *= Mathf.Sqrt(lambda); ry *= Mathf.Sqrt(lambda); }
            float num = rx * rx * ry * ry - rx * rx * y1 * y1 - ry * ry * x1 * x1, den = rx * rx * y1 * y1 + ry * ry * x1 * x1;
            var k = Mathf.Sqrt(Mathf.Max(0, num / den)) * (large == sweep ? -1 : 1);
            float cx1 = k * rx * y1 / ry, cy1 = -k * ry * x1 / rx;
            float cx = cs * cx1 - sn * cy1 + (a.x + b.x) / 2, cy = sn * cx1 + cs * cy1 + (a.y + b.y) / 2;
            float t0 = Mathf.Atan2((y1 - cy1) / ry, (x1 - cx1) / rx), t1 = Mathf.Atan2((-y1 - cy1) / ry, (-x1 - cx1) / rx), dt = t1 - t0;
            if (sweep && dt < 0) dt += 2 * Mathf.PI;
            if (!sweep && dt > 0) dt -= 2 * Mathf.PI;
            var steps = Mathf.Max(4, Mathf.CeilToInt(Mathf.Abs(dt) / Mathf.PI * 16));
            for (var s = 1; s <= steps; s++)
            {
                var t = t0 + dt * s / steps;
                float ex = rx * Mathf.Cos(t), ey = ry * Mathf.Sin(t);
                into.Add(new Vector2(cs * ex - sn * ey + cx, sn * ex + cs * ey + cy));
            }
        }

        /// <summary>Draws the layers (first one at the bottom) into n × n texels, top row first, straight alpha. The 24-unit grid fills the square.</summary>
        public static Color32[] Render(int n, VectorLayer[] layers)
        {
            var acc = new Color[n * n];
            float k = n / 24f;
            foreach (var layer in layers)
            {
                var paths = Flatten(layer.Path);
                for (var j = 0; j < n; j++)
                    for (var i = 0; i < n; i++)
                    {
                        float cover = layer.Width > 0 ? StrokeCover(paths, (i + .5f) / k, (j + .5f) / k, layer.Width / 2f, 1f / k) : FillCover(paths, i, j, k);
                        if (cover <= 0f) continue;
                        var c = (Color)layer.Colour;
                        var a = c.a * cover;
                        var under = acc[j * n + i];
                        var outA = a + under.a * (1 - a);
                        if (outA <= 0) continue;
                        acc[j * n + i] = new Color((c.r * a + under.r * under.a * (1 - a)) / outA, (c.g * a + under.g * under.a * (1 - a)) / outA, (c.b * a + under.b * under.a * (1 - a)) / outA, outA);
                    }
            }
            var px = new Color32[n * n];
            for (var q = 0; q < px.Length; q++) px[q] = acc[q];
            return px;
        }

        static float StrokeCover(List<(List<Vector2> points, bool closed)> paths, float x, float y, float half, float texel)
        {
            var best = float.MaxValue;
            var p = new Vector2(x, y);
            foreach (var (pts, closed) in paths)
            {
                var m = closed ? pts.Count : pts.Count - 1;
                for (var s = 0; s < m; s++) best = Mathf.Min(best, Segment(p, pts[s], pts[(s + 1) % pts.Count]));
            }
            return Shapes.Clamp01((half - best) / texel + .5f);
        }

        static float Segment(Vector2 p, Vector2 a, Vector2 b)
        {
            var ab = b - a;
            var t = ab.sqrMagnitude > 0 ? Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude) : 0f;
            return (p - (a + ab * t)).magnitude;
        }

        /// <summary>The share of a texel inside the paths (even-odd), from 3 × 3 samples.</summary>
        static float FillCover(List<(List<Vector2> points, bool closed)> paths, int i, int j, float k)
        {
            var inside = 0;
            for (var sy = 0; sy < 3; sy++)
                for (var sx = 0; sx < 3; sx++)
                {
                    float x = (i + (sx + .5f) / 3f) / k, y = (j + (sy + .5f) / 3f) / k;
                    var odd = false;
                    foreach (var (pts, _) in paths)
                        for (int a = 0, b = pts.Count - 1; a < pts.Count; b = a++)
                            if (pts[a].y > y != pts[b].y > y && x < (pts[b].x - pts[a].x) * (y - pts[a].y) / (pts[b].y - pts[a].y) + pts[a].x) odd = !odd;
                    if (odd) inside++;
                }
            return inside / 9f;
        }
    }
}
