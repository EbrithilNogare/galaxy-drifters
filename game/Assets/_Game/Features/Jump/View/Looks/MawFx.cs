using UnityEngine;

namespace GD.Features.Jump.View.Looks
{
    /// <summary>Black hole look 3, MAW: the world turns into a funnel of spiral rings that run inward and get closer together toward a pit that grows from the middle until it is the whole screen: the ship falls in.</summary>
    public sealed class MawFx : JumpFx
    {
        static readonly Color32 Void = new Color32(2, 1, 6, 255);

        public MawFx(uint seed) : base(seed) { }

        public override string Name => "maw";

        protected override void Paint(JumpBuffer b, float p, float arrive, float strength, Tint t)
        {
            float cx = b.W / 2f, cy = b.H / 2f, reach = Mathf.Sqrt(cx * cx + cy * cy);
            var vis = Smooth(p / 0.3f);
            var bite = Mathf.Pow(Smooth(p / 0.95f), 1.7f);   // the pit's size, 0 to 1 of the screen
            var spin = 12f * p + 6f * p * p;
            for (var y = 0; y < b.H; y++)
                for (var x = 0; x < b.W; x++)
                {
                    float dx = x + 0.5f - cx, dy = y + 0.5f - cy;
                    var r = Mathf.Sqrt(dx * dx + dy * dy) / reach;
                    var depth = 1f / (r * 0.9f + 0.22f);   // the funnel: rings crowd together toward the middle
                    var s = depth * 3.2f - spin + 2.5f * Mathf.Atan2(dy, dx) / Mathf.PI;   // three arms of a spiral
                    var tri = 1f - Mathf.Abs(Frac(s) * 2f - 1f);
                    var line = tri * tri * tri * tri;
                    var inner = 1f - Smooth(r / (0.06f + 1.25f * bite));   // the pit: 1 in its middle, 0 at its edge
                    var shade = Mathf.Clamp01(0.42f * vis + inner * (0.4f + 0.6f * bite));
                    b.Over(x, y, t.Dark, shade);
                    var glow = line * vis * (1f - inner * 0.85f) * (0.35f + 0.65f * Smooth(1f - r)) * (1f - 0.7f * Smooth((p - 0.7f) / 0.3f));
                    if (glow > 0.03f) b.Over(x, y, Color32.Lerp(t.Main, t.Hot, Mathf.Clamp01(1.3f - r * 1.4f)), Mathf.Min(1f, glow * 1.4f));
                }
            var rim = Smooth(p / 0.5f) * (1f - Smooth((p - 0.7f) / 0.2f));
            b.Glow(cx, cy, reach * (0.1f + 0.7f * bite), t.Accent, 0.22f * rim);
            b.Disc(cx, cy, Mathf.Max(1f, reach * 1.3f * bite * bite), 4f + 12f * bite, Void, 0.97f * Smooth(p / 0.25f));
            b.Veil(Void, Smooth((p - 0.88f) / 0.12f));
        }
    }
}
