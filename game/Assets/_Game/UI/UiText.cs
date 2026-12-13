using TMPro;
using UnityEngine;

namespace GD.UI
{
    /// <summary>A line of text in TextMesh Pro with the GUI's font (<see cref="UiFont"/>): capitals, any size, any colour, and a look (plain, a soft rim over the world, a glow).
    /// Make it with <see cref="Kit.Text"/>. <see cref="MoveTo"/> takes the point it is aligned to (align 0 left, .5 middle, 1 right) and the top of its capitals; the line is
    /// <see cref="UiFont.Cap"/> × size high, so the same layouts that counted 7 × size still hold.</summary>
    public sealed class UiText : MonoBehaviour
    {
        string text = "";
        float size = 1, align, width;
        TextMeshProUGUI ink;
        Color32 tint = Palette.Text;

        public float Size => size;
        /// <summary>The line's width in units.</summary>
        public float Width => width;
        public string Text { get => text; set { value = UiFont.Normalize(value); if (value == text) return; text = value; ink.text = text; Fit(); } }
        public Color32 Color { get => tint; set { tint = value; if (ink) ink.color = value; } }
        public TextMeshProUGUI Ink => ink;

        public void Setup(string s, float size, float align, TextLook look, float x, float y, Color32 color)
        {
            this.size = size; this.align = align; text = UiFont.Normalize(s); tint = color;
            ink = gameObject.AddComponent<TextMeshProUGUI>();
            ink.font = UiFont.Asset();
            ink.fontSharedMaterial = UiFont.Material(look);
            ink.fontSize = UiFont.FontSize(size);
            ink.enableAutoSizing = false;
            ink.textWrappingMode = TextWrappingModes.NoWrap;
            ink.overflowMode = TextOverflowModes.Overflow;
            ink.alignment = align >= .75f ? TextAlignmentOptions.BaselineRight : align >= .25f ? TextAlignmentOptions.Baseline : TextAlignmentOptions.BaselineLeft;
            ink.margin = Vector4.zero;
            ink.richText = false; ink.parseCtrlCharacters = false; ink.extraPadding = false;
            ink.characterSpacing = UiFont.Tracking; ink.lineSpacing = 0; ink.raycastTarget = false;
            ink.fontFeatures.Clear();   // no kerning: UiFont.Width is then exact
            ink.color = color;
            ink.text = text;
            MoveTo(x, y);
        }

        /// <summary>x = the point the text is aligned to, y = the top of its capitals, in units from the parent's top-left corner.</summary>
        public void MoveTo(float x, float y)
        {
            var rt = (RectTransform)transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0, 1);
            rt.pivot = new Vector2(align, .5f);
            rt.anchoredPosition = new Vector2(x, -(y + UiFont.Cap * size));   // TextMesh Pro puts the baseline on the middle of a rect with Baseline alignment
            Fit();
        }

        /// <summary>The rect as wide as the words (and a little more), twice the capitals high, its middle on the baseline.</summary>
        void Fit()
        {
            width = UiFont.Width(text, size);   // measured once a change, not every frame
            ((RectTransform)transform).sizeDelta = new Vector2(Mathf.Ceil(width) + 2, 2 * UiFont.Cap * size);
        }
    }
}
