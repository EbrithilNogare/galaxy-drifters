using GD.UI;
using UnityEngine;

namespace GD.Features.Jump.View.Looks
{
    /// <summary>Look 3, FOLD: the picture pinches shut between two black bars to a bright line, the line shrinks to a point, the point blooms into white. The arrival plays it backwards: white shrinks to the point, the point stretches to a line, the bars open on the new system.</summary>
    public sealed class FoldFx : JumpFx
    {
        public FoldFx(uint seed) : base(seed) { }

        public override string Name => "fold";
        protected override bool OwnArrival => true;

        protected override void Paint(JumpBuffer b, float p, float arrive, float strength, Tint t)
        {
            var q = arrive > 0f ? 1f - arrive : p;   // played backwards on arrival
            if (q <= 0f) return;
            float cx = b.W / 2f, cy = b.H / 2f, reach = Mathf.Sqrt(cx * cx + cy * cy);
            var shut = Smooth(q / 0.5f);                       // 0 open .. 1 a line
            var line = Smooth((q - 0.5f) / 0.3f);              // 1 the whole width .. 0 a point
            var bloom = Smooth((q - 0.78f) / 0.22f);
            var open = Mathf.Max(0.5f, cy * (1f - shut * shut));
            var half = Mathf.Max(1f, cx * (1f - line));
            var bar = (Color32)Palette.Space;
            var wob = 3f * strength * shut * (1f - line);
            for (var x = 0; x < b.W; x++)   // the bars, their edges rippling a little on a crossing
            {
                var o = Mathf.Max(0.5f, open + wob * Mathf.Sin(x * 0.35f + q * 40f));
                var fx = Mathf.Abs(x + 0.5f - cx);
                if (line > 0f && fx > half) o = 0f;   // beyond the shrinking line the screen is closed
                b.Rect(x, 0, x, (int)(cy - o) - 1, bar, 1f);
                b.Rect(x, (int)(cy + o), x, b.H - 1, bar, 1f);
                if (o <= 0f) b.Rect(x, 0, x, b.H - 1, bar, 1f);
                if (o > 0f)   // the lit edge of the slit
                {
                    var rim = Mathf.Clamp01(0.35f + shut) * Smooth(q / 0.12f);
                    b.Over(x, (int)(cy - o), t.Hot, rim); b.Over(x, (int)(cy + o) - 1, t.Hot, rim);
                    b.Over(x, (int)(cy - o) + 1, t.Main, 0.5f * rim); b.Over(x, (int)(cy + o) - 2, t.Main, 0.5f * rim);
                    b.Over(x, (int)(cy - o) + 2, t.Main, 0.25f * rim); b.Over(x, (int)(cy + o) - 3, t.Main, 0.25f * rim);
                }
            }
            if (shut > 0.6f)   // the line itself, bright, its ends tapering
            {
                var k = Smooth((shut - 0.6f) / 0.4f);
                for (var x = Mathf.Max(0, (int)(cx - half)); x <= Mathf.Min(b.W - 1, (int)(cx + half)); x++)
                {
                    var taper = Smooth((half - Mathf.Abs(x + 0.5f - cx)) / Mathf.Max(2f, half * 0.5f));
                    b.Over(x, (int)cy, t.Hot, k * taper); b.Over(x, (int)cy - 1, t.Hot, k * taper);
                    b.Over(x, (int)cy + 1, t.Main, 0.55f * k * taper); b.Over(x, (int)cy - 2, t.Main, 0.55f * k * taper);
                }
            }
            if (line > 0f)   // the point, with its cross of light
            {
                var spike = 3f + 22f * line * (1f - bloom);
                b.Glow(cx, cy, 6f + 10f * line, t.Main, 0.8f);
                b.Line(cx, cy - spike, cx, cy + spike, 1, t.Hot, t.Hot, 0.9f, 0.9f);
                b.Disc(cx, cy, 2.5f + 2f * line, 1.5f, t.Hot, 1f);
            }
            if (bloom > 0f)   // the bloom: a white disc with a lit rim
            {
                var r = reach * 1.25f * bloom;
                b.Disc(cx, cy, r, 1.5f, t.Main, 1f);
                b.Disc(cx, cy, Mathf.Max(0f, r - 3f), 1.5f, t.Cover, 1f);
            }
            b.Veil(t.Cover, Smooth((q - 0.94f) / 0.06f));
        }
    }
}
