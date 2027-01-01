using System.Collections.Generic;
using UnityEngine;

namespace GD.Features.Sol.View
{
    /// <summary>One tile of the field: its corners (counter-clockwise), the middle of the whole hexagon it is cut from, its own middle, and how far out it lies (0 the middle of the opening, 1 a corner).</summary>
    public readonly struct HatchTile
    {
        public readonly Vector2[] Corners;
        public readonly Vector2 Hexagon, Middle;
        public readonly float Rank;

        public HatchTile(Vector2[] corners, Vector2 hexagon, float radius)
        {
            Corners = corners; Hexagon = hexagon;
            Middle = Vector2.zero;
            foreach (var c in corners) Middle += c / corners.Length;
            Rank = Middle.magnitude / radius;
        }

        public float Area => HatchTiles.AreaOf(Corners);
    }

    /// <summary>The tiles that fill a hexagonal opening: a grid of small hexagons turned like it, nine of their radii from its middle to a corner, cut by its sides, so they fill it to the edge and none lies outside.
    /// The opening lies round (0, 0) with a corner on +x.</summary>
    public static class HatchTiles
    {
        /// <summary>How many radii of a tile reach from the middle to a corner.</summary>
        public const int Across = 9;
        static readonly float Root3 = Mathf.Sqrt(3f);

        public static List<HatchTile> Fill(float radius)
        {
            var hole = Hexagon(Vector2.zero, radius);
            var size = radius / Across;
            var tiles = new List<HatchTile>();
            for (var q = -Across; q <= Across; q++)
                for (var s = -Across; s <= Across; s++)
                {
                    var at = new Vector2(1.5f * q, Root3 * (s + q / 2f)) * size;
                    var cut = Cut(Hexagon(at, size), hole, size * 1e-3f);
                    if (cut.Count > 2 && AreaOf(cut) > size * size * 1e-3f) tiles.Add(new HatchTile(cut.ToArray(), at, radius));
                }
            return tiles;
        }

        public static Vector2[] Hexagon(Vector2 middle, float radius)
        {
            var corners = new Vector2[6];
            for (var k = 0; k < 6; k++) corners[k] = middle + new Vector2(Mathf.Cos(Mathf.PI / 3f * k), Mathf.Sin(Mathf.PI / 3f * k)) * radius;
            return corners;
        }

        public static float AreaOf(IReadOnlyList<Vector2> p)
        {
            var twice = 0f;
            for (var i = 0; i < p.Count; i++) { var a = p[i]; var b = p[(i + 1) % p.Count]; twice += a.x * b.y - a.y * b.x; }
            return twice / 2f;
        }

        /// <summary>What lies of <paramref name="p"/> inside the convex <paramref name="q"/> (both counter-clockwise); corners closer than <paramref name="same"/> are one.</summary>
        static List<Vector2> Cut(IReadOnlyList<Vector2> p, Vector2[] q, float same)
        {
            var left = new List<Vector2>(p);
            for (var k = 0; k < q.Length && left.Count > 0; k++)
            {
                Vector2 from = q[k], along = (q[(k + 1) % q.Length] - from).normalized;
                float In(Vector2 v) => along.x * (v.y - from.y) - along.y * (v.x - from.x);
                var next = new List<Vector2>();
                for (var i = 0; i < left.Count; i++)
                {
                    Vector2 a = left[(i + left.Count - 1) % left.Count], b = left[i];
                    float ia = In(a), ib = In(b);
                    if (ia >= 0f != ib >= 0f) next.Add(Vector2.Lerp(a, b, ia / (ia - ib)));
                    if (ib >= 0f) next.Add(b);
                }
                left = next;
            }
            var clean = new List<Vector2>();
            foreach (var v in left) if (clean.Count == 0 || (v - clean[clean.Count - 1]).magnitude > same) clean.Add(v);
            while (clean.Count > 1 && (clean[0] - clean[clean.Count - 1]).magnitude <= same) clean.RemoveAt(clean.Count - 1);
            return clean;
        }
    }

    /// <summary>The ripple (the user's pick of 2027-01-01): the field opens from its middle outward and closes from its edge inward.</summary>
    public static class HatchRipple
    {
        /// <summary>The share of the time by which the last tile starts after the first; the rest is what one tile takes.</summary>
        const float OpenSpread = .58f, CloseSpread = .64f;

        /// <summary>How far a tile is open, 0 to 1, when the field is so far through its opening and its closing (each 0 to 1).</summary>
        public static float At(float rank, float opening, float closing) =>
            Smooth((opening - OpenSpread * rank) / (1f - OpenSpread)) - Smooth((closing - CloseSpread * (1f - rank)) / (1f - CloseSpread));

        internal static float Smooth(float x) { x = Mathf.Clamp01(x); return x * x * (3f - 2f * x); }
    }
}
