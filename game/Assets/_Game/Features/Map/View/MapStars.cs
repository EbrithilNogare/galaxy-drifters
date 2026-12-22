using System;
using System.Collections.Generic;
using GD.Features.Map.Sim;
using GD.UI;
using UnityEngine;

namespace GD.Features.Map.View
{
    /// <summary>A galaxy's stars as the dot-matrix hologram (decisions 2026-12-15, round 4 picks r4stars-12 and -13, "09 Dot matrix"): the specks of its dust (<see cref="MapPlan.Dust"/>, a fixed seed per galaxy) fall into
    /// the cells of a staggered grid a few real screen pixels apart, and each cell with specks in it is one dot, bigger, whiter and brighter the more specks it holds. The grid and the dots are measured in real pixels and the dots
    /// sit on whole pixels, so the picture is sharp at every screen size (it is made again for another size or zoom; nothing is baked and stretched). The dots breathe slowly, each at its own fixed phase. Numbers: data/maptuning.json.
    /// The dots lie in <see cref="Buckets"/> meshes, every few-th dot in the same one, and a breath recolours one bucket at a time, so a step rebuilds a quarter of the vertices (the eye does not see which dots waited).</summary>
    sealed class MapStars
    {
        const int PerMesh = 7000;   // a mesh holds 65 000 vertices, a dot 9
        /// <summary>How many meshes the dots are dealt into: one is recoloured each breath.</summary>
        public const int Buckets = 4;

        readonly List<MapDots>[] meshes = { new List<MapDots>(), new List<MapDots>(), new List<MapDots>(), new List<MapDots>() };
        readonly List<(Color32 colour, float phase, MapDots mesh, int index)> looks = new List<(Color32, float, MapDots, int)>();
        int turn;
        // made once and reused: making the stars again after a zoom allocates nothing new for the grid
        static readonly Dictionary<(int x, int y), float> Cells = new Dictionary<(int x, int y), float>();
        static readonly List<(int x, int y)> Keys = new List<(int x, int y)>();
        readonly float twinkle, period;

        public RectTransform Rect { get; }
        public int Count => looks.Count;

        MapStars(RectTransform rect, MapTuning t) { Rect = rect; twinkle = t.Twinkle; period = t.TwinkleSeconds; }

        /// <summary>The stars over a <paramref name="w"/> by <paramref name="h"/> rect of <paramref name="parent"/> (its top-left corner at the parent's): <paramref name="at"/> turns a speck's place (galaxy units) into GUI units
        /// of that rect, <paramref name="px"/> is how many real pixels one GUI unit is there, <paramref name="lift"/> brightens the dots (the picked galaxy).</summary>
        public static MapStars Make(Transform parent, float w, float h, Speck[] specks, Func<float, float, Vector2> at, float px, MapTuning t, string seed, float lift = 1f)
        {
            var stars = new MapStars(Kit.Rect("Stars", parent, 0, 0, w, h), t);
            px = Mathf.Max(.25f, px);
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
            keys.Sort();   // the same order every time: the phases follow the cells, not the dictionary
            var hash = 2166136261u;
            foreach (var c in seed) hash = (hash ^ c) * 16777619u;
            foreach (var key in keys)
            {
                var k = Mathf.Clamp01(cells[key] / t.DotFull);
                var size = Mathf.Round(1f + (t.DotMax - 1f) * k);   // whole pixels
                var p = new Vector2((key.x + (key.y & 1) * .5f) * pitch, key.y * pitch);
                var colour = (Color32)new Color(.37f + .6f * k * k, .88f + .1f * k, 1f, Mathf.Clamp01((.35f + .65f * k) * lift));
                var h2 = (hash ^ (uint)(key.x * 73856093) ^ (uint)(key.y * 19349663)) * 16777619u;
                stars.Add(Snap(p, size, px), size / px, colour, (h2 >> 8 & 0xFFFF) / 65536f);
            }
            return stars;
        }

        /// <summary>The middle of a dot <paramref name="size"/> pixels across that covers whole pixels: on a pixel's middle when odd, on a corner when even.</summary>
        static Vector2 Snap(Vector2 v, float size, float px)
        {
            var half = ((int)size & 1) == 1 ? .5f : 0f;
            return new Vector2((Mathf.Floor(v.x * px) + half) / px, (Mathf.Floor(v.y * px) + half) / px);
        }

        void Add(Vector2 at, float size, Color32 colour, float phase)
        {
            var bucket = meshes[looks.Count % Buckets];
            if (bucket.Count == 0 || bucket[bucket.Count - 1].Count >= PerMesh)
            {
                var made = Kit.Rect("Dots", Rect, 0, 0, Rect.sizeDelta.x, Rect.sizeDelta.y).gameObject.AddComponent<MapDots>();
                made.raycastTarget = false;
                bucket.Add(made);
            }
            var mesh = bucket[bucket.Count - 1];
            looks.Add((colour, phase, mesh, mesh.Count));
            mesh.Add(at.x, at.y, size, colour);
        }

        /// <summary>The breath of the dots at <paramref name="seconds"/> on the map's clock: of one bucket (the next in turn), or of every dot when <paramref name="all"/> (pictures: the same moment always looks the same).</summary>
        public void Breathe(float seconds, bool all)
        {
            if (twinkle <= 0f) return;
            var bucket = turn++ % Buckets;
            for (var i = all ? 0 : bucket; i < looks.Count; i += all ? 1 : Buckets)
            {
                var (c, phase, mesh, index) = looks[i];
                var dim = 1f - twinkle * (.5f + .5f * Mathf.Sin(2f * Mathf.PI * (seconds / period + phase)));
                mesh.Recolour(index, new Color32(c.r, c.g, c.b, (byte)(c.a * dim)));
            }
        }
    }
}
