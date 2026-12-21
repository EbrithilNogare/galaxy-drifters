using UnityEngine;

namespace GD.Features.Jump.View.Looks
{
    /// <summary>Look 1, STREAKS: the stars stretch into hyperspeed lines that rush out from the screen's middle, faster and longer as the jump comes, a light grows in the middle, then the screen whites out.</summary>
    public sealed class StreaksFx : JumpFx
    {
        const int Count = 240;
        readonly float[] angle = new float[Count], speed = new float[Count], phase = new float[Count], bright = new float[Count];

        public StreaksFx(uint seed) : base(seed)
        {
            var s = Seed;
            for (var i = 0; i < Count; i++)
            {
                angle[i] = Next(ref s) * Mathf.PI * 2f; speed[i] = 0.5f + Next(ref s); phase[i] = Next(ref s); bright[i] = 0.4f + 0.6f * Next(ref s);
            }
        }

        public override string Name => "streaks";

        protected override void Paint(JumpBuffer b, float p, float arrive, float strength, Tint t)
        {
            float cx = b.W / 2f, cy = b.H / 2f, reach = Mathf.Sqrt(cx * cx + cy * cy);
            var vis = Smooth(p / 0.12f);
            var show = Smooth(p / 0.3f);   // the lines come in slowly
            b.Veil(t.Dark, 0.6f * vis);
            var travel = p * p * (6f + 5f * strength) + p * 0.6f;
            var stretch = Smooth(p / 0.8f);
            var n = Mathf.RoundToInt(Lerp(130f, Count, strength) * (0.3f + 0.7f * Smooth(p / 0.6f)));
            for (var i = 0; i < n; i++)
            {
                var f = Frac(phase[i] + speed[i] * travel);
                var head = 2f + f * f * reach * 1.15f;
                var tail = Mathf.Max(1f, head * (1f - (0.12f + 0.83f * stretch)));
                float ca = Mathf.Cos(angle[i]), sa = Mathf.Sin(angle[i]);
                var a = show * bright[i] * Smooth(f * 5f);
                var thick = (head > reach * 0.55f ? 2 : 1) + (strength > 0.5f && i % 3 == 0 ? 1 : 0);
                b.Line(cx + ca * tail, cy + sa * tail, cx + ca * head, cy + sa * head, thick, i % 7 == 0 ? t.Accent : t.Main, t.Hot, 0f, a);
            }
            var lit = Smooth((p - 0.25f) / 0.55f);
            b.Glow(cx, cy, Lerp(6f, reach * 0.4f, Smooth(p)), t.Hot, 0.9f * lit);
            b.Glow(cx, cy, Lerp(3f, reach * 0.16f, Smooth(p)), t.Cover, lit);
            b.Veil(t.Cover, Smooth((p - 0.86f) / 0.14f));
        }
    }
}
