using System;
using UnityEngine;

namespace GD.UI
{
    /// <summary>The three colours of a plate or card: light edge (top half), dark edge (bottom half), fill. Colours exactly as design/hud.js.</summary>
    public readonly struct FrameStyle : IEquatable<FrameStyle>
    {
        public readonly Color32 Edge, Dark, Fill;

        public FrameStyle(string edge, string dark, string fill) { Edge = Palette.Hex(edge); Dark = Palette.Hex(dark); Fill = Palette.Hex(fill); }
        public FrameStyle(Color32 edge, Color32 dark, Color32 fill) { Edge = edge; Dark = dark; Fill = fill; }

        public static readonly FrameStyle Default = new("#8793a8", "#465066", "#0e1424e8");
        public static readonly FrameStyle Accent = new("#ffc07a", "#b5641a", "#3a210ef0");   // the button that is on
        public static readonly FrameStyle Bar = new("#8793a8", "#465066", "#0a0e1aee");
        public static readonly FrameStyle CanBuy = new("#6d7a90", "#465066", "#111828");
        public static readonly FrameStyle Chosen = new("#ffc07a", "#b5641a", "#2a1a10");
        public static readonly FrameStyle TooDear = new("#3c465a", "#2a3142", "#111828");

        public bool Equals(FrameStyle o) => Edge.Equals(o.Edge) && Dark.Equals(o.Dark) && Fill.Equals(o.Fill);
        public override bool Equals(object o) => o is FrameStyle s && Equals(s);
        public override int GetHashCode() => HashCode.Combine(Edge.r | Edge.g << 8 | Edge.b << 16 | Edge.a << 24, Dark.r | Dark.g << 8 | Dark.b << 16 | Dark.a << 24, Fill.r | Fill.g << 8 | Fill.b << 16 | Fill.a << 24);
    }

    /// <summary>The pixel shapes, a port of design/hud.js frame and card: pure functions that fill a top-down array of w × h pixels
    /// (row 0 on top) at whole art pixels. The sprites of <see cref="Frames"/> are their smallest size; a test proves that
    /// stretching a sprite by its 9-slice gives the same pixels as drawing the shape at that size.</summary>
    public static class Shapes
    {
        /// <summary>How far the pointed end of a hexagon h high is cut in on row j.</summary>
        public static int Tip(int j, int h) => (int)Math.Floor(Math.Max(0.0, h / 2.0 - .5 - Math.Min(j, h - 1 - j)) / 2);

        /// <summary>Hexagon pointed left and right, flat on top, with a black outline and a metal frame, light from the top (hud.js frame).</summary>
        public static Color32[] Hexagon(int w, int h, FrameStyle s)
        {
            var px = new Color32[w * h];
            for (var j = 0; j < h; j++)
            {
                int t = Tip(j, h), l = t, width = w - 2 * t;
                var c = j < h / 2.0 ? s.Edge : s.Dark;
                if (j == 0 || j == h - 1) { Run(px, w, l, j, width, Palette.Outline); continue; }
                Run(px, w, l, j, 1, Palette.Outline); Run(px, w, l + width - 1, j, 1, Palette.Outline);
                if (j == 1 || j == h - 2) { Run(px, w, l + 1, j, width - 2, c); continue; }
                Run(px, w, l + 1, j, 1, c); Run(px, w, l + width - 2, j, 1, c); Run(px, w, l + 2, j, width - 4, s.Fill);
            }
            return px;
        }

        /// <summary>Card or panel of any size: four fixed corners, as wide as high, and straight edges (hud.js card). h must be at least 2 × corner + 2.</summary>
        public static Color32[] Card(int w, int h, int corner, FrameStyle s)
        {
            var px = new Color32[w * h];
            for (var j = 0; j < h; j++)
            {
                var t = Math.Max(0, corner - Math.Min(j, h - 1 - j));
                var c = j < h - 1 - corner ? s.Edge : s.Dark;
                if (j == 0 || j == h - 1) { Run(px, w, t, j, w - 2 * t, Palette.Outline); continue; }
                Run(px, w, t, j, 1, Palette.Outline); Run(px, w, w - 1 - t, j, 1, Palette.Outline);
                if (j == 1 || j == h - 2) { Run(px, w, t + 1, j, w - 2 * t - 2, c); continue; }
                var n = t > 0 ? 2 : 1; // slanted lines are 2 px wide, so they look as strong as straight ones
                Run(px, w, t + 1, j, n, c); Run(px, w, w - 1 - t - n, j, n, c); Run(px, w, t + 1 + n, j, w - 2 * (t + 1 + n), s.Fill);
            }
            return px;
        }

        static void Run(Color32[] px, int w, int x, int y, int n, Color32 c)
        {
            for (var i = 0; i < n; i++)
                if (x + i >= 0 && x + i < w) px[y * w + x + i] = c;
        }
    }
}
