using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace GD.UI
{
    /// <summary>The GUI's one font: Departure Mono by Helena Zhang (v1.500, SIL Open Font License 1.1, docs/credits.md), in TextMesh Pro.
    /// Its design grid is 11 font pixels to the em (550 units, 50 per pixel): a letter is 7 pixels wide, a capital 8 high, so at size 1 the font is
    /// drawn at 11 points and one font pixel is one art pixel. Sizes 2 and 4 are 22 and 44 points, each rasterised from the outlines at that
    /// size (not stretched), so they stay on the pixel grid. The font assets are made by code (<c>UiKitSetup</c>, in the editor): hinted raster
    /// atlases with Point filter and the Bitmap shader, no distance field, so every edge is a whole pixel. Each size has a second asset
    /// whose atlas is thickened by one pixel all round: drawn in black under the text it is the 1-pixel rim of hud.js text.
    /// Capitals only (docs/design-system.md).</summary>
    public static class PixelFont
    {
        public const int Em = 11;                 // font pixels in one em
        public const int Advance = 7, Cap = 8;    // pixels per letter, height of a capital
        public const int Rows = 10;               // rows of a hud.js letter bitmap
        public const int Below = 9;               // rows from the top of a hud.js bitmap line to the baseline (the bitmap has 10 rows: a blank one, 8 of capitals, 1 below)
        public static readonly int[] Sizes = { 1, 2, 4 };

        /// <summary>Every character the font assets hold: the space, and ! to ` (capitals, digits, signs).</summary>
        public const string Characters = " !\"#$%&'()*+,-./0123456789:;<=>?@ABCDEFGHIJKLMNOPQRSTUVWXYZ[\\]^_`";

        static readonly Dictionary<(int, bool), TMP_FontAsset> Cache = new();

        /// <summary>Text always shows as capitals; the build line's middle dot is a full stop, and a character the font has not is a question mark.</summary>
        public static string Normalize(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            var c = s.ToUpperInvariant().ToCharArray();
            for (var i = 0; i < c.Length; i++)
            {
                if (c[i] == (char)0xB7) c[i] = '.';
                else if (c[i] < ' ' || c[i] > '`') c[i] = '?';
            }
            return new string(c);
        }

        /// <summary>Width of a line in art pixels: 7 per letter and size, and no gap after the last (hud.js width).</summary>
        public static int Width(string s, int size = 1) => string.IsNullOrEmpty(s) ? 0 : s.Length * Advance * size - size;

        public static string AssetName(int size, bool rim) => $"DepartureMono-{size}{(rim ? "-rim" : "")}";

        /// <summary>The font asset of a size (1, 2 or 4), plain or the thickened one for the rim. Loaded from Resources, so it is in every build.</summary>
        public static TMP_FontAsset Asset(int size, bool rim)
        {
            if (Cache.TryGetValue((size, rim), out var cached) && cached) return cached;
            var asset = Resources.Load<TMP_FontAsset>(AssetName(size, rim));
            if (!asset) throw new System.InvalidOperationException($"font asset {AssetName(size, rim)} is missing: run node tools/unity.js run GD.EditorTools.UiKitSetup.Run");
            return Cache[(size, rim)] = asset;
        }
    }
}
