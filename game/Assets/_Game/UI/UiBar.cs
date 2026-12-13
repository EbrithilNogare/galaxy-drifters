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
        Image fill, glow, lag, bloom;
        int lagWidth = -1;
        float bloomShown = -1f;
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
            lag = Kit.Rect("Lag", track, 0, 0, 0, th).gameObject.AddComponent<Image>();   // what was lost a moment ago, pale, draining after the fill (SetLag)
            lag.sprite = Frames.Panel(radius, new FrameStyle(Palette.A(colour, .5f), Palette.A(Color32.Lerp(colour, Palette.White, .35f), .45f), Palette.A(colour, .5f)));
            lag.type = Image.Type.Sliced; lag.raycastTarget = false; lag.enabled = false;
            bloom = Kit.Rect("Bloom", track, -Reach, -Reach, 0, th + 2 * Reach).gameObject.AddComponent<Image>();   // a soft white light over the fill while it grows back (SetBloom)
            bloom.sprite = Frames.Glow(radius, Reach, Palette.A(Color32.Lerp(colour, Palette.White, .6f), .8f)); bloom.type = Image.Type.Sliced; bloom.raycastTarget = false; bloom.enabled = false;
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
            bloom.rectTransform.sizeDelta = glow.rectTransform.sizeDelta;
            lag.enabled = lagWidth > width;
        }

        /// <summary>The lag of a loss (the HUD's HP and shield, decisions 2026-12-13 "no jumping numbers"): the track stays filled in a pale colour up to <paramref name="value"/> (the number of a moment ago)
        /// behind the fill; the caller drains it. At or under the fill nothing shows.</summary>
        public void SetLag(float value, float max)
        {
            var width = FilledWidth(trackW, value, max);
            if (width == lagWidth) return;
            lagWidth = width;
            lag.rectTransform.sizeDelta = new Vector2(width, trackH);
            lag.enabled = width > lastWidth;
        }

        /// <summary>A soft light over the fill, 0 (none) to 1, while the number grows back (a repair).</summary>
        public void SetBloom(float amount)
        {
            amount = Mathf.Round(Mathf.Clamp01(amount) * 50f) / 50f;   // a few steps: nothing is touched while it holds
            if (amount == bloomShown) return;
            bloomShown = amount;
            bloom.enabled = amount > 0f && lastWidth > 0;
            bloom.canvasRenderer.SetAlpha(amount);
        }

        /// <summary>The lag's width now, and whether the light shows (the tests read them).</summary>
        public int Lagging => lag.enabled ? lagWidth : 0;
        public float Bloom => bloom.enabled ? bloomShown : 0f;

        /// <summary>How many units of the track the bar fills.</summary>
        public static int FilledWidth(int w, float v, float max) => Pixel.Round(w * Mathf.Clamp01(v / (max == 0 ? 1 : max)));

        /// <summary>The colour of the value text (a warning: the cargo bar says FULL in it).</summary>
        public Color32 ValueColor { get => valueText.Color; set => valueText.Color = value; }

        /// <summary>The filled width now (the tests read it).</summary>
        public int Filled => lastWidth;
    }
}
