using System.Collections.Generic;
using GD.Features.Map.Sim;
using UnityEngine;
using UnityEngine.UI;

namespace GD.Proposals
{
    /// <summary>The ten ways of drawing a galaxy's stars for <see cref="StarsR4"/>. Sizes are in real pixels (<c>px</c> = pixels per GUI unit), so a "1-pixel star" is one pixel on the screen.</summary>
    static class StarsLooks
    {
        static Vector2 Snap(Vector2 v, float px) => new Vector2((Mathf.Floor(v.x * px) + .5f) / px, (Mathf.Floor(v.y * px) + .5f) / px);
        static Color32 Blue(float b, float a)
        {
            var hot = b * b;
            return new Color(.26f + .62f * hot + .12f, .52f + .42f * hot + .06f, 1f - .05f * hot, a);
        }
        static float Gauss(System.Random r) => (float)(System.Math.Sqrt(-2.0 * System.Math.Log(1.0 - r.NextDouble())) * System.Math.Cos(6.2831853 * r.NextDouble()));

        public static void SharpBake(R4Stars g, RawImage dust, Speck[] specks, System.Func<float, float, Vector2> at, float px, System.Random rng)
        {
            var rt = dust.rectTransform;
            int w = Mathf.RoundToInt(rt.sizeDelta.x * px), h = Mathf.RoundToInt(rt.sizeDelta.y * px);
            var acc = new float[w * h * 3];
            void Splat(float cx, float cy, float r, float s, float hot)
            {
                int ix0 = Mathf.Max(0, Mathf.FloorToInt(cx - r)), ix1 = Mathf.Min(w - 1, Mathf.CeilToInt(cx + r)), iy0 = Mathf.Max(0, Mathf.FloorToInt(cy - r)), iy1 = Mathf.Min(h - 1, Mathf.CeilToInt(cy + r));
                for (var y = iy0; y <= iy1; y++)
                    for (var x = ix0; x <= ix1; x++)
                    {
                        var d = Mathf.Sqrt((x + .5f - cx) * (x + .5f - cx) + (y + .5f - cy) * (y + .5f - cy)) / r;
                        if (d >= 1f) continue;
                        var a = (1f - d) * (1f - d) * s; var k = (y * w + x) * 3;
                        acc[k] += a * (.26f + .62f * hot); acc[k + 1] += a * (.52f + .42f * hot); acc[k + 2] += a * (1f - .05f * hot);
                    }
            }
            foreach (var s in specks)
            {
                var p = at(s.X, s.Y) * px;
                Splat(p.x, p.y, 1.1f + 1.2f * s.Bright, .5f + .6f * s.Bright, s.Bright * s.Bright);
                if (s.Bright > .5f) Splat(p.x, p.y, 10f + 14f * s.Bright, .01f * s.Bright, s.Bright * s.Bright);
            }
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, name = "R4 sharp dust" };
            var outPx = new Color32[w * h];
            for (var j = 0; j < h; j++)
                for (var i = 0; i < w; i++)
                {
                    var k = (j * w + i) * 3;
                    float r = 1f - Mathf.Exp(-1.7f * acc[k]), gg = 1f - Mathf.Exp(-1.7f * acc[k + 1]), b = 1f - Mathf.Exp(-1.7f * acc[k + 2]);
                    var al = Mathf.Max(r, Mathf.Max(gg, b));
                    outPx[(h - 1 - j) * w + i] = al <= .002f ? default : new Color32((byte)(r / al * 255f), (byte)(gg / al * 255f), (byte)(b / al * 255f), (byte)(al * 255f));
                }
            tex.SetPixels32(outPx); tex.Apply();
            dust.texture = tex;
        }

        public static void Points(R4Stars g, RawImage dust, Speck[] specks, System.Func<float, float, Vector2> at, float px, System.Random rng)
        {
            dust.color = new Color(1f, 1f, 1f, .22f);
            foreach (var s in specks)
            {
                var size = s.Bright > .8f ? 2f : 1f;
                g.Add(Snap(at(s.X, s.Y), px), size / px, Blue(s.Bright, .45f + .55f * s.Bright));
            }
        }

        public static void CoreHalo(R4Stars g, RawImage dust, Speck[] specks, System.Func<float, float, Vector2> at, float px, System.Random rng)
        {
            dust.enabled = false;
            foreach (var s in specks)
            {
                var p = at(s.X, s.Y);
                if (s.Bright > .78f) g.Add(p, (7f + 9f * s.Bright) / px, Blue(s.Bright, .07f + .08f * s.Bright), R4Stars.Look.Soft);
            }
            foreach (var s in specks) g.Add(Snap(at(s.X, s.Y), px), 1f / px, Blue(s.Bright, .5f + .5f * s.Bright));
        }

        static readonly (float share, Color c, float size)[] Classes =
        {
            (.40f, new Color(1f, .45f, .28f), 1f), (.25f, new Color(1f, .68f, .38f), 1f), (.15f, new Color(1f, .9f, .62f), 1f), (.10f, new Color(1f, .98f, .94f), 1f),
            (.06f, new Color(.82f, .88f, 1f), 2f), (.03f, new Color(.64f, .75f, 1f), 2f), (.01f, new Color(.55f, .66f, 1f), 3f),
        };

        public static void Spectral(R4Stars g, RawImage dust, Speck[] specks, System.Func<float, float, Vector2> at, float px, System.Random rng)
        {
            dust.color = new Color(1f, 1f, 1f, .14f);
            foreach (var s in specks)
            {
                var roll = (float)rng.NextDouble() * (.4f + .6f * s.Bright);   // the bright specks lean to the hot classes
                var k = 0; var sum = 0f;
                for (; k < Classes.Length - 1; k++) { sum += Classes[k].share * .7f; if (roll < sum) break; }
                var (_, c, size) = Classes[k];
                var p = at(s.X, s.Y);
                if (size >= 3f) g.Add(p, 16f / px, new Color(c.r, c.g, c.b, .14f), R4Stars.Look.Soft);
                g.Add(Snap(p, px), size / px, new Color(c.r, c.g, c.b, .35f + .65f * s.Bright));
            }
        }

        public static void Magnitudes(R4Stars g, RawImage dust, Speck[] specks, System.Func<float, float, Vector2> at, float px, System.Random rng)
        {
            dust.enabled = false;
            var order = new List<Speck>(specks);
            order.Sort((a, b) => b.Bright.CompareTo(a.Bright));
            for (var i = 0; i < order.Count; i++)
            {
                var s = order[i]; var p = at(s.X, s.Y); var rank = i / (float)order.Count;
                if (rank < .025f) { g.Add(p, (11f + 8f * (1f - rank / .025f)) / px, Blue(1f, .9f), R4Stars.Look.Glint); g.Add(Snap(p, px), 2f / px, Color.white); }
                else if (rank < .12f) g.Add(Snap(p, px), 2f / px, Blue(s.Bright, .85f));
                else g.Add(Snap(p, px), 1f / px, Blue(s.Bright, .22f + .45f * s.Bright));
            }
        }

        public static void GasAndStars(R4Stars g, RawImage dust, Speck[] specks, System.Func<float, float, Vector2> at, float px, System.Random rng)
        {
            dust.color = new Color(.62f, .45f, 1f, .5f);   // the old bake, kept soft on purpose: it is gas now, not stars
            foreach (var s in specks) if (s.Bright > .25f) g.Add(Snap(at(s.X, s.Y), px), (s.Bright > .85f ? 2f : 1f) / px, new Color(1f, 1f, 1f, .5f + .5f * s.Bright));
        }

        public static void Depths(R4Stars g, RawImage dust, Speck[] specks, System.Func<float, float, Vector2> at, float px, System.Random rng)
        {
            dust.enabled = false;
            foreach (var s in specks)   // far: a fine dim dust of stars round every speck
                for (var k = 0; k < 2; k++) g.Add(Snap(at(s.X + Gauss(rng) * .35f, s.Y + Gauss(rng) * .35f), px), 1f / px, new Color(.45f, .6f, 1f, .28f));
            foreach (var s in specks) if (s.Bright <= .8f) g.Add(Snap(at(s.X, s.Y), px), 1f / px, Blue(s.Bright, .75f));
            foreach (var s in specks)
                if (s.Bright > .8f) { var p = at(s.X, s.Y); g.Add(p, 14f / px, Blue(1f, .2f), R4Stars.Look.Soft); g.Add(Snap(p, px), 3f / px, Color.white); }
        }

        public static void Pixels(R4Stars g, RawImage dust, Speck[] specks, System.Func<float, float, Vector2> at, float px, System.Random rng)
        {
            dust.enabled = false;
            Color32 dim = new Color32(0x5f, 0x7f, 0xbf, 255), mid = new Color32(0xa9, 0xc4, 0xff, 255), top = new Color32(255, 255, 255, 255);
            foreach (var s in specks)
            {
                var p = Snap(at(s.X, s.Y), px);
                if (s.Bright > .9f)
                {
                    g.Add(p, 1f / px, top);
                    foreach (var d in new[] { new Vector2(1, 0), new Vector2(-1, 0), new Vector2(0, 1), new Vector2(0, -1) }) g.Add(p + d / px, 1f / px, mid);
                }
                else g.Add(p, (s.Bright > .65f ? 2f : 1f) / px, s.Bright > .65f ? mid : dim);
            }
        }

        public static void DotMatrix(R4Stars g, RawImage dust, Speck[] specks, System.Func<float, float, Vector2> at, float px, System.Random rng)
        {
            dust.enabled = false;
            var pitch = 6f / px;
            var cells = new Dictionary<Vector2Int, float>();
            foreach (var s in specks)
            {
                var p = at(s.X, s.Y);
                var row = Mathf.RoundToInt(p.y / pitch);
                var key = new Vector2Int(Mathf.RoundToInt((p.x - (row % 2) * pitch * .5f) / pitch), row);
                cells[key] = (cells.TryGetValue(key, out var v) ? v : 0f) + .35f + s.Bright;
            }
            var holo = new Color(.37f, .88f, 1f);
            foreach (var kv in cells)
            {
                var k = Mathf.Clamp01(kv.Value / 3f);
                var p = new Vector2((kv.Key.x + (kv.Key.y % 2) * .5f) * pitch, kv.Key.y * pitch);
                g.Add(Snap(p, px), Mathf.Round(1f + 3f * k) / px, new Color(holo.r + .6f * k * k, holo.g + .1f * k, 1f, .35f + .65f * k));
            }
        }

        public static void Contours(R4Stars g, RawImage dust, Speck[] specks, System.Func<float, float, Vector2> at, float px, System.Random rng)
        {
            dust.enabled = false;
            var rt = dust.rectTransform;
            var cell = 7f / px;
            int nx = Mathf.CeilToInt(rt.sizeDelta.x / cell) + 1, ny = Mathf.CeilToInt(rt.sizeDelta.y / cell) + 1;
            var f = new float[nx * ny];
            foreach (var s in specks)
            {
                var p = at(s.X, s.Y) / cell;
                for (var y = Mathf.Max(0, (int)p.y - 4); y < Mathf.Min(ny, (int)p.y + 5); y++)
                    for (var x = Mathf.Max(0, (int)p.x - 4); x < Mathf.Min(nx, (int)p.x + 5); x++)
                    {
                        var d2 = (x - p.x) * (x - p.x) + (y - p.y) * (y - p.y);
                        f[y * nx + x] += (.3f + s.Bright) * Mathf.Exp(-d2 / 5f);
                    }
            }
            var levels = new[] { (2.2f, .3f), (5.5f, .55f), (11f, .9f) };
            var holo = new Color(.37f, .88f, 1f);
            foreach (var (iso, a) in levels)
                for (var y = 0; y < ny - 1; y++)
                    for (var x = 0; x < nx - 1; x++)
                    {
                        float v0 = f[y * nx + x], v1 = f[y * nx + x + 1], v2 = f[(y + 1) * nx + x + 1], v3 = f[(y + 1) * nx + x];
                        var pts = new List<Vector2>(4);
                        void Edge(float va, float vb, Vector2 pa, Vector2 pb) { if ((va >= iso) != (vb >= iso)) pts.Add(Vector2.Lerp(pa, pb, (iso - va) / (vb - va)) * cell); }
                        Edge(v0, v1, new Vector2(x, y), new Vector2(x + 1, y)); Edge(v1, v2, new Vector2(x + 1, y), new Vector2(x + 1, y + 1));
                        Edge(v2, v3, new Vector2(x + 1, y + 1), new Vector2(x, y + 1)); Edge(v3, v0, new Vector2(x, y + 1), new Vector2(x, y));
                        for (var i = 0; i + 1 < pts.Count; i += 2) g.Line(pts[i], pts[i + 1], 1.2f / px, new Color(holo.r, holo.g, holo.b, a));
                    }
            foreach (var s in specks) if (s.Bright > .55f) g.Add(Snap(at(s.X, s.Y), px), 1f / px, new Color(1f, 1f, 1f, .9f));
        }
    }
}
