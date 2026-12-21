using UnityEngine;

namespace GD.Features.Jump.View.Looks
{
    /// <summary>Look 2, RINGS: hexagon rings rush at the viewer like the walls of a tunnel, twisting a little, cyan far away and white close; spokes run down the tunnel, a light waits at its end, then the screen whites out.</summary>
    public sealed class RingsFx : JumpFx
    {
        public RingsFx(uint seed) : base(seed) { }

        public override string Name => "rings";

        protected override void Paint(JumpBuffer b, float p, float arrive, float strength, Tint t)
        {
            float cx = b.W / 2f, cy = b.H / 2f, reach = Mathf.Sqrt(cx * cx + cy * cy) * 1.3f;
            var vis = Smooth(p / 0.12f);
            var show = Smooth(p / 0.3f);
            b.Veil(t.Dark, 0.65f * vis);
            var turn = p * (0.7f + 0.8f * strength);
            for (var k = 0; k < 6; k++)   // the spokes
            {
                var ang = turn + k * Mathf.PI / 3f;
                b.Line(cx + Mathf.Cos(ang) * 3f, cy + Mathf.Sin(ang) * 3f, cx + Mathf.Cos(ang) * reach, cy + Mathf.Sin(ang) * reach, 1, t.Main, t.Main, 0.1f * vis, 0.4f * vis);
            }
            var rings = strength > 0.5f ? 17 : 13;
            var move = p * (2.2f + 1.4f * strength) + p * p * 3f;
            for (var i = 0; i < rings; i++)
            {
                var z = Frac(i / (float)rings + move / rings * 4f);
                var r = 2f + reach * Mathf.Pow(z, 2.4f);
                var alpha = show * Smooth(z * 5f) * (1f - Smooth((z - 0.86f) / 0.14f));
                if (alpha <= 0.01f) continue;
                var thick = 1 + (int)(z * 2.6f) + (strength > 0.5f && z > 0.5f ? 1 : 0);
                var color = Color32.Lerp(t.Main, i % 4 == 0 ? t.Accent : t.Hot, z);
                var rot = turn + z * (0.3f + 0.5f * strength);
                for (var k = 0; k < 6; k++)
                {
                    float a0 = rot + k * Mathf.PI / 3f, a1 = a0 + Mathf.PI / 3f;
                    b.Line(cx + Mathf.Cos(a0) * r, cy + Mathf.Sin(a0) * r, cx + Mathf.Cos(a1) * r, cy + Mathf.Sin(a1) * r, thick, color, color, alpha, alpha);
                }
            }
            var lit = Smooth((p - 0.3f) / 0.5f);
            b.Glow(cx, cy, Lerp(5f, reach * 0.4f, Smooth(p)), t.Hot, 0.9f * lit);
            b.Glow(cx, cy, Lerp(3f, reach * 0.14f, Smooth(p)), t.Cover, lit);
            b.Veil(t.Cover, Smooth((p - 0.86f) / 0.14f));
        }
    }
}
