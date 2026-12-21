using UnityEngine;

namespace GD.Features.Jump.View.Looks
{
    /// <summary>Black hole look 1, SWIRL: stars and dust wind into a dark middle faster and faster, a tilted ring of amber and violet fire lights up round it and turns, the dark grows over the whole screen and the ship is gone in it.</summary>
    public sealed class SwirlFx : JumpFx
    {
        const int Count = 300, Trail = 7;
        static readonly Color32 Void = new Color32(3, 1, 8, 255);
        readonly float[] angle = new float[Count], phase = new float[Count], rate = new float[Count], bright = new float[Count];

        public SwirlFx(uint seed) : base(seed)
        {
            var s = Seed;
            for (var i = 0; i < Count; i++)
            {
                angle[i] = Next(ref s) * Mathf.PI * 2f; phase[i] = Next(ref s); rate[i] = 0.7f + 0.8f * Next(ref s); bright[i] = 0.35f + 0.65f * Next(ref s);
            }
        }

        public override string Name => "swirl";

        protected override void Paint(JumpBuffer b, float p, float arrive, float strength, Tint t)
        {
            float cx = b.W / 2f, cy = b.H / 2f, reach = Mathf.Sqrt(cx * cx + cy * cy);
            var vis = Smooth(p / 0.12f);
            var pull = Smooth(p / 0.35f);
            b.Veil(t.Dark, 0.55f * vis);
            for (var i = 0; i < Count; i++)   // the stars and dust wind in
            {
                var f0 = Frac(phase[i] + p * rate[i] * 1.6f);
                var a = pull * bright[i];
                for (var k = 0; k < Trail; k++)
                {
                    var f = Mathf.Max(0f, f0 - 0.022f * k);
                    var r = 2f + reach * 1.15f * Mathf.Pow(1f - f, 1.8f);
                    var ang = angle[i] + 9f * f * f + 2.2f * f;
                    var fade = Smooth(f * 6f) * (1f - Smooth((f - 0.88f) / 0.12f)) * (1f - k / (float)Trail);
                    b.Over(Mathf.RoundToInt(cx + Mathf.Cos(ang) * r), Mathf.RoundToInt(cy + Mathf.Sin(ang) * r * 0.9f), k == 0 ? t.Hot : (i % 5 == 0 ? t.Accent : t.Main), a * fade);
                }
            }
            var lit = Smooth((p - 0.1f) / 0.4f);
            var ring = Lerp(reach * 0.62f, reach * 0.26f, Smooth(p / 0.85f));
            var tilt = -0.28f;
            var core = Lerp(1f, ring * 0.4f, Smooth(p / 0.5f));   // the dark eats the middle, then the screen
            var swell = Smooth((p - 0.62f) / 0.3f);
            b.Glow(cx, cy, core * 2.2f, t.Accent, 0.3f * lit);
            b.Disc(cx, cy, core, 2f, Void, 0.97f * pull);
            Halo(b, cx, cy, core, lit, t);
            Ring(b, cx, cy, ring, ring * 0.17f, tilt, p, lit, t);
            b.Disc(cx, cy, swell * reach * 1.4f, 3f + 10f * swell, Void, 0.97f * swell);
            b.Veil(Void, Smooth((p - 0.9f) / 0.1f));
        }

        /// <summary>The thin bright circle round the dark: the light bent over its edge.</summary>
        static void Halo(JumpBuffer b, float cx, float cy, float core, float lit, Tint t)
        {
            var pad = core + 8f;
            int x0 = Mathf.Max(0, (int)(cx - pad)), x1 = Mathf.Min(b.W - 1, (int)(cx + pad)), y0 = Mathf.Max(0, (int)(cy - pad)), y1 = Mathf.Min(b.H - 1, (int)(cy + pad));
            for (var y = y0; y <= y1; y++)
                for (var x = x0; x <= x1; x++)
                {
                    float dx = x + 0.5f - cx, dy = y + 0.5f - cy;
                    var d = Mathf.Sqrt(dx * dx + dy * dy) - core * 1.06f;
                    var k = Mathf.Exp(-d * d / 1.6f) + 0.35f * Mathf.Exp(-Mathf.Abs(d) / 4f);
                    if (k > 0.03f && d > -2f) b.Over(x, y, Color32.Lerp(t.Accent, t.Hot, Mathf.Exp(-d * d / 1.6f)), Mathf.Min(1f, k) * lit);
                }
        }

        /// <summary>The tilted ring of fire: brightest where it comes toward us (one side), broken into turning arms.</summary>
        static void Ring(JumpBuffer b, float cx, float cy, float rx, float ry, float tilt, float p, float lit, Tint t)
        {
            float ct = Mathf.Cos(tilt), st = Mathf.Sin(tilt), pad = rx * 1.5f;
            int x0 = Mathf.Max(0, (int)(cx - pad)), x1 = Mathf.Min(b.W - 1, (int)(cx + pad)), y0 = Mathf.Max(0, (int)(cy - pad)), y1 = Mathf.Min(b.H - 1, (int)(cy + pad));
            for (var y = y0; y <= y1; y++)
                for (var x = x0; x <= x1; x++)
                {
                    float dx = x + 0.5f - cx, dy = y + 0.5f - cy;
                    float u = dx * ct + dy * st, v = -dx * st + dy * ct;
                    var d = Mathf.Sqrt(u * u / (rx * rx) + v * v / (ry * ry));
                    float gx = u / (rx * rx * d + 1e-3f), gy = v / (ry * ry * d + 1e-3f);
                    var px = (d - 1f) / Mathf.Max(1e-4f, Mathf.Sqrt(gx * gx + gy * gy));   // the distance to the ring in texels, so it is as thin at its ends as at its front
                    var band = Mathf.Clamp01(1f - Mathf.Abs(px) / (1.5f + 0.1f * rx));
                    if (band <= 0f) continue;
                    var ang = Mathf.Atan2(v / ry, u / rx);
                    var arms = 0.55f + 0.45f * Mathf.Sin(ang * 3f - p * 40f + d * 6f);
                    var doppler = 0.5f + 0.5f * Mathf.Cos(ang + 0.6f);
                    var k = band * band * arms * (0.35f + 0.65f * doppler) * lit;
                    b.Over(x, y, Color32.Lerp(t.Main, t.Hot, Mathf.Clamp01(band * band * (0.4f + doppler))), Mathf.Min(1f, k * 1.3f));
                }
        }
    }
}
