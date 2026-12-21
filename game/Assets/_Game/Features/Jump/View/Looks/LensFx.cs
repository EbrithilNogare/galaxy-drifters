using UnityEngine;

namespace GD.Features.Jump.View.Looks
{
    /// <summary>Black hole look 2, LENS: a dark disc grows in the middle with a thin bright ring round its edge; the stars behind it are bent round it into arcs (each shows twice, outside the ring and a faint mirror inside it), then the ring flares and fills the screen.</summary>
    public sealed class LensFx : JumpFx
    {
        const int Count = 260;
        static readonly Color32 Void = new Color32(2, 1, 6, 255);
        readonly float[] angle = new float[Count], dist = new float[Count], bright = new float[Count];

        public LensFx(uint seed) : base(seed)
        {
            var s = Seed;
            for (var i = 0; i < Count; i++)
            {
                angle[i] = Next(ref s) * Mathf.PI * 2f; dist[i] = 0.04f + 1.1f * Mathf.Pow(Next(ref s), 0.8f); bright[i] = 0.4f + 0.6f * Next(ref s);
            }
        }

        public override string Name => "lens";

        protected override void Paint(JumpBuffer b, float p, float arrive, float strength, Tint t)
        {
            float cx = b.W / 2f, cy = b.H / 2f, reach = Mathf.Sqrt(cx * cx + cy * cy);
            var vis = Smooth(p / 0.12f);
            var grow = Smooth(p / 0.8f);
            var disc = 2f + reach * 0.3f * grow;   // the shadow
            var ring = disc * 1.14f;              // the photon ring, also the stars' Einstein radius
            var flare = Smooth((p - 0.78f) / 0.22f);
            b.Veil(t.Dark, 0.4f * vis);
            for (var i = 0; i < Count; i++)   // every star shows where the hole bends it to
            {
                var r = dist[i] * reach * (1f + 0.35f * p);   // the sky drifts out a little as the hole pulls it
                var root = Mathf.Sqrt(r * r + 4f * ring * ring);
                float r1 = (r + root) * 0.5f, r2 = (root - r) * 0.5f;
                var a = vis * bright[i];
                var arc = Mathf.Clamp(ring * ring / Mathf.Max(8f, r1 * r1) * 5.5f, 0f, 20f) * grow;   // the nearer the ring, the longer the smear along it
                Arc(b, cx, cy, r1, angle[i], arc / Mathf.Max(8f, r1), i % 6 == 0 ? t.Accent : t.Hot, a);
                if (r2 > disc) Arc(b, cx, cy, r2, angle[i] + Mathf.PI, arc / Mathf.Max(8f, r2), t.Main, a * 0.5f);
            }
            b.Glow(cx, cy, ring * 2.4f, t.Main, 0.35f * vis * grow);
            b.Disc(cx, cy, disc, 1.5f, Void, 0.98f * vis);
            Photon(b, cx, cy, ring, disc, p, vis, t);
            b.Glow(cx, cy, Lerp(ring, reach * 1.5f, flare), t.Hot, 0.9f * flare);
            b.Veil(t.Cover, Smooth((p - 0.9f) / 0.1f));
        }

        /// <summary>A star as a short arc along the circle of radius <paramref name="r"/>, half a span on each side of its angle.</summary>
        static void Arc(JumpBuffer b, float cx, float cy, float r, float ang, float span, Color32 c, float a)
        {
            var n = Mathf.Max(1, Mathf.CeilToInt(span * r));
            for (var k = 0; k <= n; k++)
            {
                var an = ang + (n == 1 ? 0f : (k / (float)n - 0.5f) * span);
                b.Over(Mathf.RoundToInt(cx + Mathf.Cos(an) * r), Mathf.RoundToInt(cy + Mathf.Sin(an) * r), c, a * (1f - 0.5f * Mathf.Abs(k / (float)n - 0.5f) * 2f));
            }
        }

        /// <summary>The thin bright ring: hotter on one side, with a violet halo outside.</summary>
        static void Photon(JumpBuffer b, float cx, float cy, float ring, float disc, float p, float vis, Tint t)
        {
            var pad = ring + 6f;
            int x0 = Mathf.Max(0, (int)(cx - pad)), x1 = Mathf.Min(b.W - 1, (int)(cx + pad)), y0 = Mathf.Max(0, (int)(cy - pad)), y1 = Mathf.Min(b.H - 1, (int)(cy + pad));
            for (var y = y0; y <= y1; y++)
                for (var x = x0; x <= x1; x++)
                {
                    float dx = x + 0.5f - cx, dy = y + 0.5f - cy;
                    var d = Mathf.Sqrt(dx * dx + dy * dy);
                    var off = d - (disc + ring) * 0.5f;
                    var core = Mathf.Clamp01(1f - Mathf.Abs(off) / 1.3f);
                    var halo = d > disc ? Mathf.Exp(-(d - disc) / 3.5f) * 0.55f : 0f;
                    var side = 0.55f + 0.45f * Mathf.Cos(Mathf.Atan2(dy, dx) - 0.5f - p * 6f);
                    var k = Mathf.Min(1f, (core + halo * 0.6f) * side) * vis;
                    if (k > 0.02f) b.Over(x, y, Color32.Lerp(t.Accent, t.Hot, core), k);
                }
        }
    }
}
