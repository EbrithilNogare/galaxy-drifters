using UnityEngine;

namespace GD.Features.Jump.View.Looks
{
    /// <summary>Look 4, LANE: parallel star streaks run along the ship's heading, past it and away behind, longer and faster as the jump comes; the ship itself stays crisp in a hole of the effect, a wake trails it, the edges darken, then the screen whites out.</summary>
    public sealed class LaneFx : JumpFx
    {
        const int Count = 200;
        readonly float[] across = new float[Count], speed = new float[Count], phase = new float[Count], size = new float[Count], bright = new float[Count];

        public LaneFx(uint seed) : base(seed)
        {
            var s = Seed;
            for (var i = 0; i < Count; i++)
            {
                across[i] = Next(ref s) * 2f - 1f; speed[i] = 0.6f + Next(ref s); phase[i] = Next(ref s); size[i] = 0.5f + Next(ref s); bright[i] = 0.35f + 0.65f * Next(ref s);
            }
        }

        public override string Name => "lane";

        protected override void Paint(JumpBuffer b, float p, float arrive, float strength, Tint t)
        {
            float cx = b.W / 2f, cy = b.H / 2f, reach = Mathf.Sqrt(cx * cx + cy * cy);
            var vis = Smooth(p / 0.12f);
            var show = Smooth(p / 0.3f);
            for (var y = 0; y < b.H; y++)   // the dark edges
            {
                var ny = (y + 0.5f - cy) / cy;
                for (var x = 0; x < b.W; x++)
                {
                    var nx = (x + 0.5f - cx) / cx;
                    var edge = (nx * nx + ny * ny) * 0.5f;
                    b.Px[y * b.W + x] = new Color32(t.Dark.r, t.Dark.g, t.Dark.b, (byte)(255f * vis * (0.18f + 0.62f * edge)));
                }
            }
            float ux = Mathf.Cos(Heading), uy = Mathf.Sin(Heading), vx = -uy, vy = ux;
            var travel = p * p * (6f + 5f * strength) + p * 0.8f;
            var stretch = 0.04f + 0.5f * Smooth(p / 0.85f);
            var n = Mathf.RoundToInt(Lerp(120f, Count, strength) * (0.3f + 0.7f * Smooth(p / 0.6f)));
            var half = reach * 1.1f;
            for (var i = 0; i < n; i++)
            {
                var u = (Frac(phase[i] - speed[i] * travel) * 2f - 1f) * half;   // the stars slide back along the heading
                var v = across[i] * reach * 0.8f;
                var len = reach * stretch * speed[i] * size[i];
                float x0 = cx + ux * u + vx * v, y0 = cy + uy * u + vy * v;
                var thick = (strength > 0.5f ? 2 : 1) + (size[i] > 1.3f && p > 0.5f ? 1 : 0);
                b.Line(x0, y0, x0 + ux * len, y0 + uy * len, thick, t.Main, i % 6 == 0 ? t.Accent : t.Hot, show * bright[i] * 0.2f, show * bright[i]);
            }
            b.Hole(cx, cy, 20f + 4f * strength);   // the ship stays crisp
            var wake = 8f + reach * 0.5f * Smooth(p);   // its wake, trailing behind
            b.Line(cx - ux * 22f, cy - uy * 22f, cx - ux * (22f + wake), cy - uy * (22f + wake), 2 + (int)(strength * 2f), t.Hot, t.Main, 0.7f * vis, 0f);
            b.Veil(t.Cover, Smooth((p - 0.86f) / 0.14f));
        }
    }
}
