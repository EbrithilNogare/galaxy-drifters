using UnityEngine;
using UnityEngine.UI;

namespace GD.UI
{
    /// <summary>A bar (docs/design-system.md → Parts): a dark track with a thin edge, the fill in the bar's colour with a soft light round it, the name and "value/max". With room for
    /// the words outside (<c>labelW</c>, <c>valueW</c>) the name stands left of the track and the value right of it, the HUD's thin bars; without, both sit on the bar.
    /// Always these colours: hp red, shield blue, cargo orange, xp purple. Make it with <see cref="Kit.Bar"/>.</summary>
    public sealed class UiBar : MonoBehaviour
    {
        const int Reach = 3;   // how far the fill's light reaches, in units
        Image fill, glow;
        UiText valueText;
        RectTransform track;
        int trackW, trackH;
        bool set;
        int lastShown, lastMax, lastWidth;
        string lastText;

        /// <summary>The track's rect (the stat's flash covers it).</summary>
        public RectTransform Track => track;

        public void Init(BarKind kind, int w, int h, float size, string label, int labelW = 0, int valueW = 0)
        {
            var outside = labelW > 0 || valueW > 0;
            int tx = outside ? labelW : 0, th = outside ? Mathf.Min(h, 6) : h, ty = (h - th) / 2;
            trackW = w - tx - (outside ? valueW : 0); trackH = th;
            var colour = Palette.Of(kind);
            var radius = Mathf.Max(1, th / 2 - 1);
            var back = Kit.Rect("Track", transform, tx, ty, trackW, th).gameObject.AddComponent<Image>();
            back.sprite = Frames.Panel(radius, new FrameStyle(Palette.A(colour, .35f), Palette.Hex("#03090dd8"), Palette.A(colour, .35f)));
            back.type = Image.Type.Sliced; back.raycastTarget = false;
            track = back.rectTransform;
            glow = Kit.Rect("Glow", track, -Reach, -Reach, 0, th + 2 * Reach).gameObject.AddComponent<Image>();
            glow.sprite = Frames.Glow(radius, Reach, Palette.A(colour, .55f)); glow.type = Image.Type.Sliced; glow.raycastTarget = false;
            fill = Kit.Rect("Fill", track, 0, 0, 0, th).gameObject.AddComponent<Image>();
            fill.sprite = Frames.Panel(radius, new FrameStyle(colour, colour, Color32.Lerp(colour, Palette.White, .45f)));
            fill.type = Image.Type.Sliced; fill.raycastTarget = false;
            float y = (h - UiFont.Cap * size) / 2f;
            if (outside)
            {
                if (label.Length > 0) Kit.Text(transform, label, 0, y, Palette.Label, size);
                valueText = Kit.Text(transform, "", w, y, Palette.Text, size, 1f);
            }
            else
            {
                if (label.Length > 0) Kit.Text(transform, label, 4 + h / 4f, y, Palette.White, size, 0, TextLook.Rim);
                valueText = Kit.Text(transform, "", label.Length > 0 ? w - 4 - h / 4f : w / 2f, y, Palette.White, size, label.Length > 0 ? 1 : .5f, TextLook.Rim);
            }
            Set(0, 1);
        }

        /// <summary>The bar's level; the text defaults to "ceil(value)/max".</summary>
        public void Set(float value, float max, string text = null)
        {
            // a HUD calls this every frame: nothing changes (no rebuild, no string) while the shown number, the maximum, the text and the filled width stay the same
            int shown = Mathf.CeilToInt(value), top = Mathf.RoundToInt(max), width = FilledWidth(trackW, value, max);
            if (set && shown == lastShown && top == lastMax && width == lastWidth && text == lastText) return;
            set = true; lastShown = shown; lastMax = top; lastWidth = width; lastText = text;
            valueText.Text = text ?? $"{shown}/{top}";
            fill.rectTransform.sizeDelta = new Vector2(width, trackH);
            fill.enabled = width > 0;
            glow.rectTransform.sizeDelta = new Vector2(width + 2 * Reach, trackH + 2 * Reach);
            glow.enabled = width > 0;
        }

        /// <summary>How many units of the track the bar fills.</summary>
        public static int FilledWidth(int w, float v, float max) => Pixel.Round(w * Mathf.Clamp01(v / (max == 0 ? 1 : max)));

        /// <summary>The colour of the value text (a warning: the cargo bar says FULL in it).</summary>
        public Color32 ValueColor { get => valueText.Color; set => valueText.Color = value; }

        /// <summary>The filled width now (the tests read it).</summary>
        public int Filled => lastWidth;
    }
}
