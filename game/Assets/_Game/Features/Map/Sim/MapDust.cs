using System;
using System.Collections.Generic;

namespace GD.Features.Map.Sim
{
    /// <summary>The dust that draws a galaxy's shape behind its systems (the "spiral projection" the user chose): specks of light spread along the jump links and round every system, thick round the black hole, with the
    /// two open ends of an arm (spiral and barred galaxies) trailing off past the last system, and a thin haze over the whole. Made from the galaxy's own systems, so the arms pass through them; the same galaxy and count always
    /// give the same specks (a small generator of its own: the Sim's seeded one belongs to the world).</summary>
    public sealed partial class MapPlan
    {
        /// <param name="count">How many specks in all (data/maptuning.json dust).</param>
        public Speck[] Dust(string galaxy, int count)
        {
            var shape = Galaxies[GalaxyIndex(galaxy)].Shape;
            var systems = SystemsOf(galaxy);
            var sources = new List<(float x, float y, float sigma, float weight)>();
            var seed = 2166136261u;
            foreach (var c in galaxy) seed = (seed ^ c) * 16777619u;
            var rng = new Rng(seed);
            float cx = 0f, cy = 0f;
            foreach (var s in systems) { var (x, y) = Position(s); cx += x; cy += y; sources.Add((x, y, 0.55f, 1f)); }
            cx /= systems.Length; cy /= systems.Length;
            foreach (var l in Links(galaxy))
            {
                var (ax, ay) = Position(l.A); var (bx, by) = Position(l.B);
                for (var k = 1; k < 4; k++) sources.Add((ax + (bx - ax) * k / 4f, ay + (by - ay) * k / 4f, 0.42f, 0.8f));
            }
            var hole = HoleOf(galaxy);
            if (hole >= 0) { var (hx, hy) = Position(hole); sources.Add((hx, hy, 0.5f, 3.5f)); sources.Add((hx, hy, 1.1f, 2f)); }
            if (shape == "spiral" || shape == "barred")
                foreach (var s in systems)
                {
                    var n = Neighbours(s);
                    var count1 = 0; var last = -1;
                    foreach (var m in n) if (m >= 0) { count1++; last = m; }
                    if (count1 != 1 || Systems[s].IsHole) continue;   // an arm's open end
                    var (x, y) = Position(s); var (px, py) = Position(last);
                    float dx = x - px, dy = y - py, len = (float)Math.Sqrt(dx * dx + dy * dy);
                    for (var k = 1; k <= 4; k++) sources.Add((x + dx / len * k * 0.55f, y + dy / len * k * 0.55f, 0.4f + 0.12f * k, 1.2f - 0.25f * k));
                }
            float total = 0f;
            foreach (var s in sources) total += s.weight;
            var haze = count / 9;
            var specks = new Speck[count];
            for (var i = 0; i < count; i++)
            {
                if (i < haze)   // the thin haze over the whole galaxy
                {
                    var r = 1.9f + 0.3f * systems.Length / 9f;
                    specks[i] = new Speck(cx + rng.Gauss() * r * 0.6f, cy + rng.Gauss() * r * 0.5f, 0.12f + 0.2f * rng.Next());
                    continue;
                }
                var pick = rng.Next() * total;
                var src = sources[sources.Count - 1];
                foreach (var s in sources) { pick -= s.weight; if (pick <= 0f) { src = s; break; } }
                float ox = rng.Gauss() * src.sigma, oy = rng.Gauss() * src.sigma * 0.9f, d = (float)Math.Sqrt(ox * ox + oy * oy) / src.sigma;
                specks[i] = new Speck(src.x + ox, src.y + oy, Math.Min(1f, Math.Max(0.1f, (1.15f - d * 0.45f) * (0.35f + 0.65f * rng.Next()))));
            }
            return specks;
        }

        /// <summary>xorshift: the same numbers on every machine.</summary>
        sealed class Rng
        {
            uint s;
            public Rng(uint seed) { s = seed == 0 ? 1u : seed; }
            uint Step() { s ^= s << 13; s ^= s >> 17; s ^= s << 5; return s; }
            /// <summary>0 to 1.</summary>
            public float Next() => (Step() & 0xFFFFFF) / 16777216f;
            /// <summary>Roughly normal, mean 0, spread 1 (twelve uniforms added).</summary>
            public float Gauss() { var v = 0f; for (var i = 0; i < 6; i++) v += Next(); return (v - 3f) * 1.414f; }
        }
    }
}
