using UnityEngine;

namespace GD.Features.Jump.View.Looks
{
    /// <summary>A small picture the looks of a jump are drawn into, texel by texel (<see cref="Rows"/> rows, as wide as the screen): shown over the whole screen with point filtering, so every texel is a block of the GUI's pixel grid.
    /// Straight alpha; row 0 is the bottom. Made once per screen shape and drawn again each frame without allocating.</summary>
    public sealed class JumpBuffer
    {
        public const int Rows = 135;
        public readonly int W, H;
        public readonly Color32[] Px;
        public readonly Texture2D Texture;

        public JumpBuffer(int width)
        {
            W = Mathf.Max(8, width); H = Rows;
            Px = new Color32[W * H];
            Texture = new Texture2D(W, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "Jump look" };
        }

        /// <summary>The width that fits a screen of this shape.</summary>
        public static int WidthFor(int screenW, int screenH) => Mathf.Clamp(Mathf.RoundToInt(Rows * (float)screenW / Mathf.Max(1, screenH)), 64, 480);

        public void Clear() => System.Array.Clear(Px, 0, Px.Length);

        public void Upload()
        {
            Texture.SetPixels32(Px);
            Texture.Apply(false);
        }

        /// <summary>True when every texel is fully opaque (the screen is covered).</summary>
        public bool Opaque()
        {
            for (var i = 0; i < Px.Length; i++) if (Px[i].a != 255) return false;
            return true;
        }

        /// <summary>The most opaque texel, 0 to 255 (0: nothing is drawn).</summary>
        public int MostAlpha()
        {
            var most = 0;
            for (var i = 0; i < Px.Length; i++) if (Px[i].a > most) most = Px[i].a;
            return most;
        }

        /// <summary>One texel laid over what is there (alpha 0 to 1).</summary>
        public void Over(int x, int y, Color32 c, float alpha)
        {
            if ((uint)x >= (uint)W || (uint)y >= (uint)H) return;
            var sa = (int)(alpha * 255f + 0.5f);
            if (sa <= 0) return;
            ref var d = ref Px[y * W + x];
            if (sa >= 255 || d.a == 0) { d = new Color32(c.r, c.g, c.b, (byte)Mathf.Min(sa, 255)); return; }
            var w1 = sa * 255; var w2 = d.a * (255 - sa); var tot = w1 + w2;
            d = new Color32((byte)((c.r * w1 + d.r * w2) / tot), (byte)((c.g * w1 + d.g * w2) / tot), (byte)((c.b * w1 + d.b * w2) / tot), (byte)(sa + d.a * (255 - sa) / 255));
        }

        /// <summary>The whole picture laid over with one colour.</summary>
        public void Veil(Color32 c, float alpha)
        {
            if (alpha <= 0f) return;
            for (var i = 0; i < Px.Length; i++) Over(i % W, i / W, c, alpha);
        }

        /// <summary>A block of texels, both corners included.</summary>
        public void Rect(int x0, int y0, int x1, int y1, Color32 c, float alpha)
        {
            x0 = Mathf.Max(x0, 0); y0 = Mathf.Max(y0, 0); x1 = Mathf.Min(x1, W - 1); y1 = Mathf.Min(y1, H - 1);
            for (var y = y0; y <= y1; y++)
                for (var x = x0; x <= x1; x++) Over(x, y, c, alpha);
        }

        /// <summary>A soft round light: brightest in the middle, nothing at the radius.</summary>
        public void Glow(float cx, float cy, float radius, Color32 c, float alpha)
        {
            if (alpha <= 0f || radius < 1f) return;
            int x0 = Mathf.Max(0, (int)(cx - radius)), x1 = Mathf.Min(W - 1, (int)(cx + radius)), y0 = Mathf.Max(0, (int)(cy - radius)), y1 = Mathf.Min(H - 1, (int)(cy + radius));
            var r2 = radius * radius;
            for (var y = y0; y <= y1; y++)
                for (var x = x0; x <= x1; x++)
                {
                    float dx = x + 0.5f - cx, dy = y + 0.5f - cy, t = 1f - (dx * dx + dy * dy) / r2;
                    if (t > 0f) Over(x, y, c, alpha * t * t);
                }
        }

        /// <summary>A round disc with a hard edge (softened over <paramref name="edge"/> texels).</summary>
        public void Disc(float cx, float cy, float radius, float edge, Color32 c, float alpha)
        {
            if (alpha <= 0f || radius <= 0f) return;
            int x0 = Mathf.Max(0, (int)(cx - radius - 1f)), x1 = Mathf.Min(W - 1, (int)(cx + radius + 1f)), y0 = Mathf.Max(0, (int)(cy - radius - 1f)), y1 = Mathf.Min(H - 1, (int)(cy + radius + 1f));
            for (var y = y0; y <= y1; y++)
                for (var x = x0; x <= x1; x++)
                {
                    float dx = x + 0.5f - cx, dy = y + 0.5f - cy;
                    var k = Mathf.Clamp01((radius - Mathf.Sqrt(dx * dx + dy * dy)) / Mathf.Max(0.01f, edge));
                    if (k > 0f) Over(x, y, c, alpha * k);
                }
        }

        /// <summary>A line of square dots from one end to the other, colour and alpha running from the first end to the second.</summary>
        public void Line(float x0, float y0, float x1, float y1, int thick, Color32 c0, Color32 c1, float a0, float a1)
        {
            if ((x0 < 0 && x1 < 0) || (x0 >= W && x1 >= W) || (y0 < 0 && y1 < 0) || (y0 >= H && y1 >= H)) return;
            float dx = x1 - x0, dy = y1 - y0;
            var n = Mathf.Max(1, (int)Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dy)));
            var half = thick / 2;
            for (var i = 0; i <= n; i++)
            {
                var t = i / (float)n;
                int ix = (int)(x0 + dx * t), iy = (int)(y0 + dy * t);
                if (ix < -thick || iy < -thick || ix > W + thick || iy > H + thick) continue;
                var c = Color32.Lerp(c0, c1, t);
                var a = a0 + (a1 - a0) * t;
                if (a <= 0f) continue;
                for (var oy = 0; oy < thick; oy++)
                    for (var ox = 0; ox < thick; ox++) Over(ix + ox - half, iy + oy - half, c, a);
            }
        }

        /// <summary>Every texel's alpha times <paramref name="k"/> (0 to 1).</summary>
        public void Fade(float k)
        {
            if (k >= 1f) return;
            for (var i = 0; i < Px.Length; i++) Px[i].a = (byte)(Px[i].a * k);
        }

        /// <summary>The texels within <paramref name="radius"/> of a point let through more and more, so what lies under them (the ship) stays crisp.</summary>
        public void Hole(float cx, float cy, float radius)
        {
            int x0 = Mathf.Max(0, (int)(cx - radius)), x1 = Mathf.Min(W - 1, (int)(cx + radius)), y0 = Mathf.Max(0, (int)(cy - radius)), y1 = Mathf.Min(H - 1, (int)(cy + radius));
            var r2 = radius * radius;
            for (var y = y0; y <= y1; y++)
                for (var x = x0; x <= x1; x++)
                {
                    float dx = x + 0.5f - cx, dy = y + 0.5f - cy, t = (dx * dx + dy * dy) / r2;
                    if (t < 1f) Px[y * W + x].a = (byte)(Px[y * W + x].a * (t * t * (3f - 2f * t)));
                }
        }
    }
}
