using TMPro;
using UnityEngine;

namespace GD.UI
{
    /// <summary>A line of text (design/hud.js text) in TextMesh Pro with the pixel font: capitals only, sizes 1, 2 and 4, any colour, and an optional black rim
    /// for text over space (a second copy under it, from the thickened font asset). Make it with <see cref="Kit.Text"/>.
    /// It places itself like hud.js: <see cref="MoveTo"/> takes the point it is aligned to (align 0 left, .5 middle, 1 right) and the top of a
    /// line 7 × size high, and its rect follows when the words change, so the same point stays the anchor. The rect's top-left corner is where
    /// hud.js puts the top of its 10-row letter bitmap.</summary>
    public sealed class PixelText : MonoBehaviour
    {
        string text = "";
        int size = 1;
        float align, anchorX, anchorY;
        TextMeshProUGUI ink, rim;
        Color32 tint = Palette.Text;

        public int Size => size;
        public int Width => PixelFont.Width(text, size);
        public string Text { get => text; set { value = PixelFont.Normalize(value); if (value == text) return; text = value; Apply(); } }
        public Color32 Color { get => tint; set { tint = value; if (ink) ink.color = value; } }

        public void Setup(string s, int size, float align, bool withRim, float x, float y, Color32 color)
        {
            this.size = size; this.align = align; text = PixelFont.Normalize(s); tint = color;
            if (withRim) rim = Make("Rim", true, Palette.Outline);
            ink = Make("Ink", false, color);
            anchorX = x; anchorY = y;
            Apply();
        }

        /// <summary>x = the point the text is aligned to, y = the top of the line, in art pixels from the parent's top-left corner.</summary>
        public void MoveTo(float x, float y) { anchorX = x; anchorY = y; Apply(); }

        TextMeshProUGUI Make(string name, bool isRim, Color32 color)
        {
            var rt = Kit.Rect(name, transform, 0, 0, 0, 0);
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            t.font = PixelFont.Asset(size, isRim);
            t.fontSize = PixelFont.Em * size;          // as large as the atlas was drawn: one font pixel = one art pixel
            t.enableAutoSizing = false;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.overflowMode = TextOverflowModes.Overflow;
            t.alignment = TextAlignmentOptions.TopLeft;
            t.margin = Vector4.zero;
            t.richText = false; t.parseCtrlCharacters = false; t.extraPadding = false;
            t.characterSpacing = 0; t.lineSpacing = 0; t.raycastTarget = false;
            t.color = color;
            return t;
        }

        void Apply()
        {
            var rt = (RectTransform)transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0, 1);
            rt.sizeDelta = new Vector2(Width, PixelFont.Rows * size);   // 10 rows of the hud.js bitmap
            rt.anchoredPosition = new Vector2(Pixel.Round(anchorX - Width * align), -Pixel.Round(anchorY - 1.5f * size));   // hud.js: Y - 1.5 × size, rounded
            // TextMesh Pro puts the baseline 11 × size under the top of its rect; the bitmap's baseline is 9 × size under its top
            var shift = (PixelFont.Em - PixelFont.Below) * size;
            foreach (var t in new[] { rim, ink })
            {
                if (!t) continue;
                t.text = text;
                var r = t.rectTransform;
                r.anchorMin = r.anchorMax = r.pivot = new Vector2(0, 1);
                r.sizeDelta = new Vector2(Mathf.Max(Width, 1), PixelFont.Em * size);
                r.anchoredPosition = new Vector2(0, shift);
            }
        }
    }
}
