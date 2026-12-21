using System;
using UnityEngine;

namespace GD.UI
{
    /// <summary>How a panel, key or row looks (docs/design-system.md → Parts): a flat fill and a thin edge line, the top edge lit brighter (the light strip on the glass).
    /// The named ones are the kit's; a screen uses those, or <see cref="Tint"/> for a colour that means something (a module's kind, a zone).</summary>
    public readonly struct FrameStyle : IEquatable<FrameStyle>
    {
        public readonly Color32 Edge, Fill, Top;

        public FrameStyle(Color32 edge, Color32 fill) : this(edge, fill, Brighter(edge)) { }
        public FrameStyle(Color32 edge, Color32 fill, Color32 top) { Edge = edge; Fill = fill; Top = top; }

        static Color32 Brighter(Color32 c) => new Color32(c.r, c.g, c.b, (byte)Math.Min(255, c.a * 2));

        /// <summary>A panel over the world: dark glass you see a little through.</summary>
        public static readonly FrameStyle Glass = new(Palette.A(Palette.Holo, .4f), Palette.A(Palette.Glass, .9f));
        /// <summary>A menu screen's panel: nearly solid, so the GUI behind does not show.</summary>
        public static readonly FrameStyle Screen = new(Palette.A(Palette.Holo, .45f), Palette.Hex("#050e14ff"));
        /// <summary>A row or a card inside a panel.</summary>
        public static readonly FrameStyle Row = new(Palette.A(Palette.Holo, .16f), Palette.A(Palette.Hex("#0e2a36"), .55f), Palette.A(Palette.Holo, .26f));
        /// <summary>A key (a button).</summary>
        public static readonly FrameStyle Key = new(Palette.A(Palette.Holo, .45f), Palette.Hex("#0a2632e6"));
        /// <summary>The key or tab that is on: lit.</summary>
        public static readonly FrameStyle Lit = new(Palette.Holo, Palette.Hex("#1a5a6ee0"), Palette.Ink);
        /// <summary>A key of the station's own screens (docked).</summary>
        public static readonly FrameStyle Docked = new(Palette.A(Palette.Amber, .5f), Palette.Hex("#2a1c0ce6"));
        public static readonly FrameStyle DockedLit = new(Palette.Amber, Palette.Hex("#5a3a12e0"), Palette.AmberInk);
        /// <summary>Orange: a message to you, or what you aimed at.</summary>
        public static readonly FrameStyle Chosen = new(Palette.Chosen, Palette.Hex("#2e1a0ae8"));
        /// <summary>A field you type in, or the track of a bar.</summary>
        public static readonly FrameStyle Field = new(Palette.A(Palette.Holo, .3f), Palette.Hex("#020a0ee6"));
        /// <summary>Something you cannot take (locked, too dear).</summary>
        public static readonly FrameStyle Off = new(Palette.A(Palette.Dim, .2f), Palette.Hex("#0a1016c0"));

        /// <summary>A frame in a colour that means something: its edge, and a fill of the colour darkened.</summary>
        public static FrameStyle Tint(Color32 colour, float edge = .7f, float fill = .18f) =>
            new(Palette.A(colour, edge), Palette.A(Color32.Lerp(Palette.Glass, colour, fill), .9f), colour);

        public bool Equals(FrameStyle o) => Edge.Equals(o.Edge) && Fill.Equals(o.Fill) && Top.Equals(o.Top);
        public override bool Equals(object o) => o is FrameStyle s && Equals(s);
        public override int GetHashCode() => HashCode.Combine(Pack(Edge), Pack(Fill), Pack(Top));
        static int Pack(Color32 c) => c.r | c.g << 8 | c.b << 16 | c.a << 24;
    }

    /// <summary>The flat shapes of the GUI as pure functions: each fills a top-down array of w × h texels (row 0 on top), smooth edges by distance, straight alpha.
    /// Sizes are in texels; <see cref="Frames"/> draws them at <see cref="Frames.TexelsPerUnit"/> texels a GUI unit.</summary>
    public static class Shapes
    {
        /// <summary>Signed distance from (px, py) to a box w × h (from 0, 0) with round corners of radius r: negative inside.</summary>
        public static float RoundBox(float px, float py, float w, float h, float r)
        {
            float qx = Math.Abs(px - w / 2f) - (w / 2f - r), qy = Math.Abs(py - h / 2f) - (h / 2f - r);
            float ox = Math.Max(qx, 0f), oy = Math.Max(qy, 0f);
            return (float)Math.Sqrt(ox * ox + oy * oy) + Math.Min(Math.Max(qx, qy), 0f) - r;
        }

        /// <summary>Signed distance to a hexagon w × h pointed left and right, flat on top; each point reaches in by a quarter of h (hexagons pointed left and right, proposal pictures).</summary>
        public static float HexBox(float px, float py, float w, float h)
        {
            float x = Math.Abs(px - w / 2f), y = Math.Abs(py - h / 2f), hw = w / 2f, hh = h / 2f, tip = hh / 2f;
            var flat = y - hh;
            // the slanted side from (hw - tip, hh) to (hw, 0): its outward normal
            float nx = hh, ny = tip, len = (float)Math.Sqrt(nx * nx + ny * ny);
            var slant = ((x - hw) * nx + y * ny) / len;
            return Math.Max(flat, slant);
        }

        /// <summary>Signed distance to a regular hexagon standing on a point (pointy top and bottom, flat sides left and right) in a box w × h, h being its height (w = h × √3 / 2):
        /// the HUD's hexagons (the level, the menu keys, the map).</summary>
        public static float Hexagon(float px, float py, float w, float h)
        {
            float x = Math.Abs(px - w / 2f), y = Math.Abs(py - h / 2f), apothem = h / 2f * 0.8660254f;
            // the sides' outward normals: (1, 0) and (cos 60°, sin 60°)
            return Math.Max(x - apothem, x * .5f + y * 0.8660254f - apothem);
        }

        /// <summary>Signed distance to a parallelogram w × h leaning forward: its bottom edge from 0 to w − s, its top edge from s to w (the HUD's slanted bars).</summary>
        public static float Slant(float px, float py, float w, float h, float s)
        {
            var len = (float)Math.Sqrt(h * h + s * s);
            // the slanted sides through (0, h)→(s, 0) and (w − s, h)→(w, 0) (row 0 on top): their normals (h, s)/len
            float left = -((px - 0f) * h + (py - h) * s) / len, right = ((px - (w - s)) * h + (py - h) * s) / len;
            return Math.Max(Math.Max(-py, py - h), Math.Max(left, right));
        }

        /// <summary>Signed distance from (px, py) to a closed polygon (negative inside); the points go round in any order (row 0 on top, like every shape here).</summary>
        public static float Polygon(float px, float py, Vector2[] p)
        {
            var best = float.MaxValue;
            var inside = false;
            for (int i = 0, j = p.Length - 1; i < p.Length; j = i++)
            {
                best = Math.Min(best, Segment(px, py, p[j], p[i]));
                if ((p[i].y > py) != (p[j].y > py) && px < (p[j].x - p[i].x) * (py - p[i].y) / (p[j].y - p[i].y) + p[i].x) inside = !inside;
            }
            return inside ? -best : best;
        }

        /// <summary>Distance from (px, py) to the segment a–b.</summary>
        public static float Segment(float px, float py, Vector2 a, Vector2 b)
        {
            float dx = b.x - a.x, dy = b.y - a.y, len2 = dx * dx + dy * dy;
            var t = len2 <= 0f ? 0f : Clamp01(((px - a.x) * dx + (py - a.y) * dy) / len2);
            float qx = a.x + t * dx - px, qy = a.y + t * dy - py;
            return (float)Math.Sqrt(qx * qx + qy * qy);
        }

        /// <summary>A shape with an edge line: inside <paramref name="fill"/>, a band <paramref name="edgeWidth"/> wide just inside the border in <paramref name="edge"/>
        /// (in <paramref name="top"/> on the upper part, the lit strip). <paramref name="dist"/> is the shape's signed distance.</summary>
        public static Color32[] Draw(int w, int h, Func<float, float, float> dist, Color32 fill, Color32 edge, Color32 top, float edgeWidth, float topRows)
        {
            var px = new Color32[w * h];
            for (var j = 0; j < h; j++)
                for (var i = 0; i < w; i++)
                {
                    var d = dist(i + .5f, j + .5f);
                    var cover = Clamp01(.5f - d);
                    if (cover <= 0f) continue;
                    var line = Clamp01(.5f - d) - Clamp01(.5f - d - edgeWidth);   // the band from the border inward
                    var e = j < topRows ? top : edge;
                    var c = Over(e, line, fill, cover - line);
                    px[j * w + i] = c;
                }
            return px;
        }

        /// <summary>A soft light round a shape: strongest at its border, gone <paramref name="reach"/> texels outside; nothing inside.</summary>
        public static Color32[] Glow(int w, int h, Func<float, float, float> dist, Color32 colour, float reach)
        {
            var px = new Color32[w * h];
            for (var j = 0; j < h; j++)
                for (var i = 0; i < w; i++)
                {
                    var d = dist(i + .5f, j + .5f);
                    if (d < -1f || d > reach) continue;
                    var t = d <= 0f ? 1f + d : 1f - d / reach;
                    px[j * w + i] = Palette.A(colour, colour.a / 255f * t * t);
                }
            return px;
        }

        /// <summary>Two colours with their own coverage, one over the other, as straight alpha.</summary>
        static Color32 Over(Color32 a, float ca, Color32 b, float cb)
        {
            float aa = a.a / 255f * ca, ba = b.a / 255f * cb, out_ = aa + ba * (1f - aa);
            if (out_ <= 0f) return default;
            float k = ba * (1f - aa);
            return new Color32((byte)((a.r * aa + b.r * k) / out_), (byte)((a.g * aa + b.g * k) / out_), (byte)((a.b * aa + b.b * k) / out_), (byte)Math.Round(out_ * 255f));
        }

        public static float Clamp01(float v) => v < 0f ? 0f : v > 1f ? 1f : v;
    }
}
