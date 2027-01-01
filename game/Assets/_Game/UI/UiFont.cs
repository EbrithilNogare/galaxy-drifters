using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace GD.UI
{
    /// <summary>How a line of text is drawn: plain on glass, with a soft dark <see cref="Rim"/> under it when it lies over the world, or with a cyan <see cref="Glow"/> (the hologram's big numbers).</summary>
    public enum TextLook { Plain, Rim, Glow }

    /// <summary>The GUI's one typeface: Chakra Petch SemiBold by the Chakra Petch Project Authors (SIL Open Font License 1.1, docs/credits.md), in TextMesh Pro as a
    /// distance-field atlas, so it is sharp at every size and scale. Capitals only, a little spaced (docs/design-system.md → Letters). A line's size is its cap height:
    /// 7 GUI units at size 1, so a size-1 line is about 14 real pixels high on a Full HD screen. The font asset and its three materials are made by code (<c>UiKitSetup</c>, in the editor).</summary>
    public static class UiFont
    {
        public const string AssetName = "ChakraPetch-SemiBold SDF";
        /// <summary>Cap height of a size-1 line, in units: where the next line goes is measured from it (a line is 7 × size high, as the layouts count).</summary>
        public const int Cap = 7;
        /// <summary>A letter's width at size 1 in running text (with the spacing), rounded up to a whole unit: enough to guess how many letters fit a line before measuring it. Chakra Petch: 5.6 to 5.8 units
        /// for the game's messages; UiKitTests keeps it just above what the font measures.</summary>
        public const int Advance = 6;
        /// <summary>Space between letters, in hundredths of the font size (TextMesh Pro's character spacing).</summary>
        public const float Tracking = 4f;
        /// <summary>Every character the font asset holds: the printable ASCII and a few signs the game writes.</summary>
        public const string Characters = " !\"#$%&'()*+,-./0123456789:;<=>?@ABCDEFGHIJKLMNOPQRSTUVWXYZ[\\]^_`abcdefghijklmnopqrstuvwxyz{|}~·×…–—°←→↑↓ÁÍáí";

        static TMP_FontAsset asset;
        static readonly Dictionary<TextLook, Material> Looks = new();

        /// <summary>Text shows as capitals, a name somebody gave himself as he wrote it (<paramref name="written"/>); a character the font has not is a question mark.</summary>
        public static string Normalize(string s, bool written = false)
        {
            if (string.IsNullOrEmpty(s)) return "";
            var c = (written ? s : s.ToUpperInvariant()).ToCharArray();
            for (var i = 0; i < c.Length; i++)
                if (c[i] == '\u00A0') c[i] = ' ';   // it holds two words on one line (UiWords), and is drawn as a space
                else if (Characters.IndexOf(c[i]) < 0 && !IsMoney(c[i])) c[i] = '?';
            return new string(c);
        }

        public static bool IsMoney(char c) => c == UiWords.LodeMark || c == UiWords.AmMark;

        /// <summary>The side of a currency icon standing in a line of text: a quarter more than the capitals.</summary>
        public static float IconSide(float size) => Cap * size * 1.25f;

        public static TMP_FontAsset Asset()
        {
            if (asset) return asset;
            asset = Resources.Load<TMP_FontAsset>(AssetName);
            if (!asset) throw new System.InvalidOperationException($"font asset {AssetName} is missing: run node tools/unity.js run GD.EditorTools.UiKitSetup.Run");
            return asset;
        }

        /// <summary>The material of a look (the plain one is the asset's own; the others are its siblings in Resources).</summary>
        public static Material Material(TextLook look)
        {
            if (look == TextLook.Plain) return Asset().material;
            if (Looks.TryGetValue(look, out var m) && m) return m;
            foreach (var found in Resources.LoadAll<Material>(AssetName))
                if (found.name == MaterialName(look)) return Looks[look] = found;
            throw new System.InvalidOperationException($"material {MaterialName(look)} is missing: run node tools/unity.js run GD.EditorTools.UiKitSetup.Rebuild");
        }

        public static string MaterialName(TextLook look) => AssetName + " " + look;

        /// <summary>The font size (TextMesh Pro's) that makes capitals <see cref="Cap"/> × size units high.</summary>
        public static float FontSize(float size)
        {
            var face = Asset().faceInfo;
            return Cap * size * face.pointSize / face.capLine;
        }

        /// <summary>Width of a line in units at that size: the letters' advances and the spacing between them (no kerning: the text is drawn without it, so this is exact).</summary>
        public static float Width(string s, float size = 1, bool written = false)
        {
            s = Normalize(s, written);
            if (s.Length == 0) return 0;
            var a = Asset();
            float fs = FontSize(size), scale = fs / a.faceInfo.pointSize, w = 0;
            var table = a.characterLookupTable;
            foreach (var ch in s)
                if (IsMoney(ch)) w += IconSide(size);
                else if (table.TryGetValue(ch, out var c)) w += c.glyph.metrics.horizontalAdvance * scale;
            return w + (s.Length - 1) * Tracking * fs * 0.01f;
        }

        /// <summary><see cref="Width"/> rounded up to a whole unit, for layouts.</summary>
        public static int WidthUnits(string s, float size = 1) => Mathf.CeilToInt(Width(s, size));
    }
}
