using UnityEngine;

namespace GD.Features.Jump.View.Looks
{
    /// <summary>Black hole look 4, HORIZON: the edges of the screen go dark first and the dark closes in, a thin bright ring and two jets of glare stand over the middle, then the ring shrinks to one point, everything falls into it and it blooms into white light.</summary>
    public sealed class HorizonFx : JumpFx
    {
        static readonly Color32 Void = new Color32(2, 1, 6, 255);

        public HorizonFx(uint seed) : base(seed) { }

        public override string Name => "horizon";

        protected override void Paint(JumpBuffer b, float p, float arrive, float strength, Tint t)
        {
            float cx = b.W / 2f, cy = b.H / 2f, reach = Mathf.Sqrt(cx * cx + cy * cy);
            var close = Smooth(p / 0.62f);   // the dark closes in from the edges
            var edge = 1f - 1.05f * close;
            for (var y = 0; y < b.H; y++)
                for (var x = 0; x < b.W; x++)
                {
                    float dx = x + 0.5f - cx, dy = y + 0.5f - cy;
                    var r = Mathf.Sqrt(dx * dx + dy * dy) / reach;
                    var a = 0.97f * Smooth((r - edge) / 0.55f) + 0.3f * Smooth(p / 0.2f);
                    if (a > 0f) b.Over(x, y, Void, Mathf.Min(0.98f, a));
                }
            var shown = Smooth((p - 0.1f) / 0.3f);
            var fall = Smooth((p - 0.55f) / 0.27f);   // the ring shrinks to a point
            var ring = Lerp(reach * 0.3f, 1.5f, fall * fall);
            var gleam = shown * (1f - Smooth((p - 0.8f) / 0.1f));
            var open = 1f - fall;
            var beam = reach * 0.9f * Smooth((p - 0.12f) / 0.4f) * open;   // the glare along the edge-on disc, wide and thin
            b.Line(cx - beam, cy, cx + beam, cy, 1, t.Main, t.Main, 0f, 0.8f * gleam);
            b.Line(cx, cy, cx + beam, cy, 1, t.Hot, t.Main, 0.9f * gleam, 0f);
            b.Line(cx, cy, cx - beam, cy, 1, t.Hot, t.Main, 0.9f * gleam, 0f);
            var jet = reach * 0.8f * Smooth((p - 0.2f) / 0.35f) * open;   // the jets up and down: wide at the hole, thin far away
            for (var y = 0; y < b.H; y++)
            {
                float dy = y + 0.5f - cy, f = (Mathf.Abs(dy) - ring) / Mathf.Max(1f, jet);
                if (f < 0f || f > 1f) continue;
                var w = Lerp(3f, 0.6f, f);
                var a = 0.9f * gleam * Mathf.Pow(1f - f, 1.3f);
                for (var x = Mathf.Max(0, (int)(cx - w - 1f)); x <= Mathf.Min(b.W - 1, (int)(cx + w + 1f)); x++)
                    b.Over(x, y, Color32.Lerp(t.Hot, t.Main, f), a * Mathf.Clamp01(1f - Mathf.Abs(x + 0.5f - cx) / w));
            }
            b.Disc(cx, cy, ring, 1.5f, Void, 0.95f * gleam);   // the shadow inside the ring
            var pad = ring + 7f;
            int x0 = Mathf.Max(0, (int)(cx - pad)), x1 = Mathf.Min(b.W - 1, (int)(cx + pad)), y0 = Mathf.Max(0, (int)(cy - pad)), y1 = Mathf.Min(b.H - 1, (int)(cy + pad));
            for (var y = y0; y <= y1; y++)   // the thin ring with a soft light round it
                for (var x = x0; x <= x1; x++)
                {
                    float dx = x + 0.5f - cx, dy = y + 0.5f - cy;
                    var d = Mathf.Sqrt(dx * dx + dy * dy) - ring;
                    var k = Mathf.Exp(-d * d / 1.3f) + 0.4f * Mathf.Exp(-Mathf.Abs(d) / 4f);
                    var lit = 0.55f + 0.45f * Mathf.Cos(Mathf.Atan2(dy, dx) - 0.7f);
                    if (k > 0.03f) b.Over(x, y, Color32.Lerp(t.Accent, t.Hot, Mathf.Exp(-d * d / 1.3f)), Mathf.Min(1f, k * lit) * gleam);
                }
            var bloom = Smooth((p - 0.8f) / 0.2f);
            b.Glow(cx, cy, 3f + reach * 1.8f * bloom, t.Cover, bloom);
            b.Veil(t.Cover, Smooth((p - 0.92f) / 0.08f));
        }
    }
}
