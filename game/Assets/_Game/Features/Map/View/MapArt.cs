using UnityEngine;

namespace GD.Features.Map.View
{
    /// <summary>The picture the map draws that is not a UI part: a soft round light (every star's glow), made by code once and kept. A galaxy's stars are the dot matrix of <see cref="MapStars"/>.</summary>
    static class MapArt
    {
        static Sprite soft;

        /// <summary>A white disc that is bright in the middle and fades to nothing at its edge (tint it with the Image's colour).</summary>
        public static Sprite Soft()
        {
            if (soft) return soft;
            const int n = 64;
            var px = new Color32[n * n];
            for (var j = 0; j < n; j++)
                for (var i = 0; i < n; i++)
                {
                    var d = Mathf.Sqrt((i + .5f - n / 2f) * (i + .5f - n / 2f) + (j + .5f - n / 2f) * (j + .5f - n / 2f)) / (n / 2f);
                    var a = Mathf.Clamp01(1f - d);
                    px[j * n + i] = new Color32(255, 255, 255, (byte)(a * a * 255f));
                }
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, name = "Map soft" };
            tex.SetPixels32(px); tex.Apply();
            return soft = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(.5f, .5f), n);
        }
    }
}
