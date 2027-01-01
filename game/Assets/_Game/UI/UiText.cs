using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GD.UI
{
    /// <summary>A line of text in TextMesh Pro with the GUI's font (<see cref="UiFont"/>): capitals, any size, any colour, and a look (plain, a soft rim over the world, a glow).
    /// Make it with <see cref="Kit.Text"/>. <see cref="MoveTo"/> takes the point it is aligned to (align 0 left, .5 middle, 1 right) and the top of its capitals; the line is
    /// <see cref="UiFont.Cap"/> × size high, so the same layouts that counted 7 × size still hold. A money mark (<see cref="UiWords.LD"/>) is drawn as the currency's icon.</summary>
    public sealed class UiText : MonoBehaviour
    {
        string text = "";
        float size = 1, align, width;
        TextMeshProUGUI ink;
        Color32 tint = Palette.Text;
        List<Image> icons;

        public float Size => size;
        /// <summary>The line's width in units.</summary>
        public float Width => width;
        /// <summary>The words as they were written, with small letters: a player's name (the user, 2027-01-01). Set it before the words.</summary>
        public bool Written { get; set; }
        public string Text { get => text; set { value = UiFont.Normalize(value, Written); if (value == text) return; text = value; Write(); Fit(); } }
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
            ink.richText = false; ink.parseCtrlCharacters = false; ink.extraPadding = false;
            ink.characterSpacing = UiFont.Tracking; ink.lineSpacing = 0; ink.raycastTarget = false;
            ink.fontFeatures.Clear();   // no kerning: UiFont.Width is then exact
            ink.color = color;
            Write();
            MoveTo(x, y);
        }

        /// <summary>The words for TextMesh Pro: a money mark is a gap as wide as its icon.</summary>
        void Write()
        {
            var shown = text;
            var money = false;
            foreach (var c in text) money |= UiFont.IsMoney(c);
            if (money)
            {
                var gap = "<space=" + UiFont.IconSide(size).ToString("0.##", CultureInfo.InvariantCulture) + ">";
                shown = text.Replace(UiWords.LodeMark.ToString(), gap).Replace(UiWords.AmMark.ToString(), gap);
            }
            ink.richText = money;
            ink.text = shown;
        }

        TextAlignmentOptions Aligned => align >= .75f ? TextAlignmentOptions.BaselineRight : align >= .25f ? TextAlignmentOptions.Baseline : TextAlignmentOptions.BaselineLeft;

        /// <summary>The icons over the gaps of the money marks, in a line that starts <paramref name="start"/> units into the rect.</summary>
        void DrawMoney(float start)
        {
            var used = 0;
            var side = UiFont.IconSide(size);
            for (var i = 0; i < text.Length; i++)
            {
                if (!UiFont.IsMoney(text[i])) continue;
                var id = text[i] == UiWords.LodeMark ? "Lode" : "Antimatter";
                var at = start + (i == 0 ? 0f : UiFont.Width(text.Substring(0, i), size, Written)) + side / 2f;
                icons ??= new List<Image>();
                if (used == icons.Count) icons.Add(Kit.Icon(transform, id, 0, 0));
                var icon = icons[used++];
                icon.sprite = Icons.Sprite(id);
                icon.gameObject.SetActive(true);
                var r = icon.rectTransform;
                r.sizeDelta = new Vector2(side, side);
                r.anchoredPosition = new Vector2(at - side / 2f, -(UiFont.Cap * size * .5f - side / 2f));   // its middle on the middle of the capitals
            }
            for (var k = used; icons != null && k < icons.Count; k++) icons[k].gameObject.SetActive(false);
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
            width = UiFont.Width(text, size, Written);   // measured once a change, not every frame
            var wide = Mathf.Ceil(width) + 2;
            ((RectTransform)transform).sizeDelta = new Vector2(wide, 2 * UiFont.Cap * size);
            // TextMesh Pro leaves a gap at the end of a line out of a right or centred line, so a line with money is set from its left, where it starts anyway.
            var start = align * (wide - width);
            if (ink.richText) { ink.alignment = TextAlignmentOptions.BaselineLeft; ink.margin = new Vector4(start, 0, 0, 0); }
            else { ink.alignment = Aligned; ink.margin = Vector4.zero; }
            DrawMoney(start);
        }
    }
}
