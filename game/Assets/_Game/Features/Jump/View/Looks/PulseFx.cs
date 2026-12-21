using UnityEngine;

namespace GD.Features.Jump.View.Looks
{
    /// <summary>Look 6, PULSE: a field of dots lies over the world; shockwave rings leave the ship one after the other, shoving the dots outward and lighting them as they pass, then the last wave turns to white.</summary>
    public sealed class PulseFx : JumpFx
    {
        const int Gap = 7;
        readonly float[] front = new float[5];

        public PulseFx(uint seed) : base(seed) { }

        public override string Name => "pulse";

        protected override void Paint(JumpBuffer b, float p, float arrive, float strength, Tint t)
        {
            float cx = b.W / 2f, cy = b.H / 2f, reach = Mathf.Sqrt(cx * cx + cy * cy) * 1.25f;
            var vis = Smooth(p / 0.12f);
            b.Veil(t.Dark, 0.45f * vis);
            var waves = strength > 0.5f ? 5 : 3;
            var width = 7f + 5f * strength;
            for (var k = 0; k < waves; k++) front[k] = reach * Smooth((p - 0.07f * k) / 0.88f);
            b.Disc(cx, cy, front[0], 3f, t.Cover, 0.95f * Smooth((p - 0.55f) / 0.35f));   // the first wave leaves white behind it
            for (var gy = Gap / 2; gy < b.H; gy += Gap)   // the dots, shoved by every wave
                for (var gx = Gap / 2; gx < b.W; gx += Gap)
                {
                    float dx = gx - cx, dy = gy - cy;
                    var r = Mathf.Sqrt(dx * dx + dy * dy);
                    float push = 0f, lit = 0.22f * vis;
                    for (var k = 0; k < waves; k++)
                    {
                        var d = r - front[k];
                        if (d > 0f && d < width) { var w = 1f - d / width; push += width * 0.7f * w * w; lit += 0.9f * w; }
                        else if (d <= 0f) lit += 0.5f * Mathf.Exp(d / (width * 3f)) * Mathf.Min(1f, front[k] / 6f);
                    }
                    var inv = r > 0.01f ? 1f / r : 0f;
                    int x = Mathf.RoundToInt(gx + dx * inv * push), y = Mathf.RoundToInt(gy + dy * inv * push);
                    lit = Mathf.Min(lit, 1f);
                    var c = Color32.Lerp(t.Main, t.Hot, lit);
                    var big = lit > 0.55f;
                    b.Over(x, y, c, lit);
                    if (big) { b.Over(x + 1, y, c, lit * 0.8f); b.Over(x, y + 1, c, lit * 0.8f); b.Over(x + 1, y + 1, c, lit * 0.8f); }
                }
            for (var k = 0; k < waves; k++)   // the rings themselves
            {
                var r = front[k];
                if (r < 2f) continue;
                var a = vis * (1f - 0.55f * r / reach) * (k == 0 ? 1f : 0.7f);
                var steps = Mathf.Min(900, (int)(r * Mathf.PI * 2f));
                var thick = k == 0 ? 2 : 1;
                for (var i = 0; i < steps; i++)
                {
                    var ang = i * Mathf.PI * 2f / steps;
                    var wob = 1f + 0.03f * strength * Mathf.Sin(ang * 7f + p * 25f);
                    b.Over(Mathf.RoundToInt(cx + Mathf.Cos(ang) * r * wob), Mathf.RoundToInt(cy + Mathf.Sin(ang) * r * wob), k % 2 == 0 ? t.Hot : t.Accent, a);
                    if (thick == 2) b.Over(Mathf.RoundToInt(cx + Mathf.Cos(ang) * (r * wob - 1f)), Mathf.RoundToInt(cy + Mathf.Sin(ang) * (r * wob - 1f)), t.Main, a * 0.8f);
                }
            }
            b.Veil(t.Cover, Smooth((p - 0.86f) / 0.14f));
        }
    }
}
