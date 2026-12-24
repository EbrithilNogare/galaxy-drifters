using System;
using System.Collections.Generic;
using GD.Features.Map.Sim;
using GD.UI;
using UnityEngine;
using UnityEngine.UI;

namespace GD.Features.Map.View
{
    /// <summary>A galaxy's stars as the dot-matrix hologram (decisions 2026-12-15, round 4 picks r4stars-12 and -13, "09 Dot matrix"): the specks of its dust (<see cref="MapPlan.Dust"/>, a fixed seed per galaxy) fall into
    /// the cells of a staggered grid a few real screen pixels apart, and each cell with specks in it is one dot, bigger, whiter and brighter the more specks it holds. Numbers: data/maptuning.json.
    /// The dots are placed once, for zoom 1, in one mesh of four corners a dot that all lie on its middle. The shader (<see cref="MapLight"/>) does the rest: it spreads the corners to the dot's size in real pixels, puts it on whole pixels
    /// at zoom 1, makes it smaller and fainter far out and a little larger near, and lets it breathe at its own fixed phase.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class MapStars : MaskableGraphic
    {
        static readonly Vector2[] Corners = { new Vector2(-1f, -1f), new Vector2(-1f, 1f), new Vector2(1f, 1f), new Vector2(1f, -1f) };
        // made once and reused: making the stars again allocates nothing new for the grid
        static readonly Dictionary<(int x, int y), float> Cells = new Dictionary<(int x, int y), float>();
        static readonly List<(int x, int y)> Keys = new List<(int x, int y)>();

        readonly List<(Vector2 at, float size, float phase, Color32 colour)> dots = new List<(Vector2, float, float, Color32)>();

        public int Count => dots.Count;

        /// <summary>The stars over a <paramref name="w"/> by <paramref name="h"/> rect at (<paramref name="x"/>, <paramref name="y"/>) of <paramref name="parent"/>: <paramref name="at"/> turns a speck's place (galaxy units) into GUI units
        /// of that rect, <paramref name="px"/> is how many real pixels one GUI unit is there.</summary>
        public static MapStars Make(Transform parent, float x, float y, float w, float h, Speck[] specks, Func<float, float, Vector2> at, float px, MapTuning t, string seed, Material look)
        {
            var stars = Kit.Rect("Galaxy " + seed, parent, x, y, w, h).gameObject.AddComponent<MapStars>();
            stars.raycastTarget = false; stars.material = look;
            var pitch = t.DotPitch / px;
            var cells = Cells;
            cells.Clear();
            foreach (var s in specks)
            {
                var p = at(s.X, s.Y);
                var row = Mathf.RoundToInt(p.y / pitch);
                var key = (Mathf.RoundToInt((p.x - (row & 1) * pitch * .5f) / pitch), row);
                cells[key] = (cells.TryGetValue(key, out var v) ? v : 0f) + .35f + s.Bright;
            }
            var keys = Keys;
            keys.Clear();
            keys.AddRange(cells.Keys);
            keys.Sort();   // the same order every time
            var hash = 2166136261u;
            foreach (var c in seed) hash = (hash ^ c) * 16777619u;
            foreach (var key in keys)
            {
                var k = Mathf.Clamp01(cells[key] / t.DotFull);
                var colour = (Color32)new Color(.37f + .6f * k * k, .88f + .1f * k, 1f, .35f + .65f * k);
                var h2 = (hash ^ (uint)(key.x * 73856093) ^ (uint)(key.y * 19349663)) * 16777619u;
                stars.dots.Add((new Vector2((key.x + (key.y & 1) * .5f) * pitch, key.y * pitch), Mathf.Round(1f + (t.DotMax - 1f) * k), (h2 >> 8 & 0xFFFF) / 65536f, colour));   // whole pixels
            }
            return stars;
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var r = rectTransform.rect;
            foreach (var (at, size, phase, colour) in dots)
            {
                var middle = new Vector2(r.xMin + at.x, r.yMax - at.y);
                var n = vh.currentVertCount;
                foreach (var c in Corners) vh.AddVert(middle, colour, new Vector4(c.x, c.y, size, phase));
                vh.AddTriangle(n, n + 1, n + 2); vh.AddTriangle(n + 2, n + 3, n);
            }
        }
    }
}
