using UnityEngine;

namespace GD.Features.Jump.View.Looks
{
    /// <summary>Look 5, PIXEL SWEEP: blocks of the GUI's pixel grid switch on in a sweep from the left, each stepping cyan, then dark, then white; the arrival dissolves the white blocks away in the same order.</summary>
    public sealed class PixelsFx : JumpFx
    {
        const float Spread = 0.55f, Jitter = 0.15f, Start = 0.05f, Span = 0.245f;
        public PixelsFx(uint seed) : base(seed) { }

        public override string Name => "pixels";
        protected override bool OwnArrival => true;

        protected override void Paint(JumpBuffer b, float p, float arrive, float strength, Tint t)
        {
            var size = strength > 0.5f ? 10 : 8;
            int cols = (b.W + size - 1) / size, rows = (b.H + size - 1) / size;
            for (var gy = 0; gy < rows; gy++)
                for (var gx = 0; gx < cols; gx++)
                {
                    float nx = gx / (float)Mathf.Max(1, cols - 1), ny = gy / (float)Mathf.Max(1, rows - 1);
                    var start = Start + Spread * (nx * 0.82f + (1f - ny) * 0.18f) + Jitter * Hash((uint)(gy * 512 + gx), Seed);
                    var u = (p - start) / Span;
                    if (u <= 0f) continue;
                    u = Mathf.Min(u, 1f);
                    int x0 = gx * size, y0 = gy * size;
                    if (arrive > 0f)
                    {
                        var ua = (arrive - 0.64f * (start - Start) / (Spread + Jitter)) / 0.35f;   // dissolve in the order they came
                        if (ua >= 1f) continue;
                        if (ua < 0.5f) b.Rect(x0, y0, x0 + size - 1, y0 + size - 1, t.Cover, 1f);
                        else b.Rect(x0, y0, x0 + size - 2, y0 + size - 2, t.Main, 0.45f);
                        continue;
                    }
                    var step = Mathf.Floor(u * 6f) / 6f;
                    if (step < 0.34f)   // cyan, a lit top edge
                    {
                        b.Rect(x0, y0, x0 + size - 2, y0 + size - 2, t.Main, step < 0.1f ? 0.35f : 0.85f);
                        if (step > 0.1f) b.Rect(x0, y0 + size - 2, x0 + size - 2, y0 + size - 2, t.Hot, 0.7f);
                    }
                    else if (step < 0.67f)   // dark
                    {
                        b.Rect(x0, y0, x0 + size - 1, y0 + size - 1, t.Dark, 1f);
                        b.Rect(x0, y0, x0 + size - 1, y0, t.Main, 0.55f);
                        if (strength > 0.5f && (gx + gy) % 5 == 0) b.Over(x0 + 1, y0 + size - 2, t.Accent, 1f);
                    }
                    else b.Rect(x0, y0, x0 + size - 1, y0 + size - 1, step < 0.8f ? t.Main : step < 0.9f ? t.Hot : t.Cover, 1f);
                }
        }
    }
}
