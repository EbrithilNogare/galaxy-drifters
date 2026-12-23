using UnityEngine;
using UnityEngine.UI;

namespace GD.UI
{
    /// <summary>One stat as a row (docs/design-system.md → Parts; the user's round 3 picks: the icons of "Icons, no names", the bar of "Slanted", the numbers of "Numbers in the bar"): a coloured icon, then a thick
    /// bar leaning forward with "value/max" inside it, right-aligned so the slash stands in one column on every row of the same width; the numbers are dark over the fill and light over the track; while the fill's slanted end
    /// runs through them they are light with a dark rim (<see cref="OnEdge"/>), which reads on both.
    /// What can happen on it, each switched on by the caller (<see cref="Init"/>): a hit (a loss) flashes the bar's edge white and leaves the lost piece pale on the track, draining after the fill;
    /// a repair (a gain) runs thin chevrons through the fill with a soft light; a full bar (a full hold) turns the icon and the edge amber with dark hazard stripes running through it; a bar that cannot fill now (<see cref="Halted"/>) shows the same amber with the stripes standing still. Never a number that jumps or floats.
    /// The HUD (top left) and the Fit screen (its stats, with <see cref="Preview"/> and even ticks) share it. Make it with <see cref="Kit.StatRow"/>; call <see cref="Set"/> with the clock every frame.</summary>
    public sealed class UiStatRow : MonoBehaviour
    {
        const float LagHold = .45f, FlashSeconds = .22f, RepairFor = .4f, RepairFade = .35f, ChevronSpeed = 14f, StripeSpeed = 10f;
        static readonly Color32 Dark = Palette.Hex("#140a008c"), Stopped = Palette.Hex("#9a5a18d0"), Ink = Palette.Hex("#08141b"), InkMax = Palette.Hex("#08141bc0"), Warn = Palette.Chosen, WarnText = Palette.ChosenText;

        Color32 colour;
        Image icon, fill, glow, lag, gain, flash, bloom, edge;
        Image fullImage;
        Image[] ticks = new Image[0];
        RectTransform bar, low, high, repair, repairTiles, full, fullTiles;
        UiText lowValue, lowMax, highValue, highMax, edgeValue, edgeMax, delta;
        int bw, bh, slant;
        float slashX, size;
        bool hits, repairs, fills, showMax = true;
        bool known, isFull, shownHalted;
        float last, top, lagValue, holdUntil, flashAt = -100f, repairAt = -100f, light, lastNow = -1f;
        int shownValue = int.MinValue, shownMax = int.MinValue, shownFill = -1, shownLag = -1;

        /// <summary>The filled width of the bar now, the lag's width, the repair light and whether it says full (the tests read them).</summary>
        public int Filled => shownFill;
        public int Lagging => lag.enabled ? shownLag : 0;
        public float Light => light;
        public bool Full => isFull;
        /// <summary>Something keeps the bar from filling (a storm in which no shield recharges): set it before <see cref="Set"/>.</summary>
        public bool Halted { get; set; }
        public bool Flashing => flash.enabled;
        /// <summary>The fill's slanted end runs through the numbers now.</summary>
        public bool OnEdge { get; private set; }
        public string Value => OnEdge ? edgeValue.Text + edgeMax.Text : highValue.Text + highMax.Text;

        /// <param name="numbers">Units the numbers take from the bar's right end: the slash sits that far in, the max right of it.</param>
        /// <param name="deltaW">Room right of the bar for a change (the Fit screen's preview), 0 = none.</param>
        /// <param name="showMax">False: the number alone, no "/max" (the Fit screen: its bars are a share of the hull's best, which is no maximum the player fills).</param>
        public void Init(string iconId, Color32 colour, int w, int h, int barH, float size, int numbers, bool hits, bool repairs, bool fills, int deltaW = 0, bool tenths = false, bool showMax = true)
        {
            this.colour = colour; this.hits = hits; this.repairs = repairs; this.fills = fills; this.size = size; this.showMax = showMax;
            int ih = h;
            icon = Kit.Icon(transform, iconId, ih / 2f, h / 2f, ih * .8f / Icons.Size);
            icon.color = colour;
            bh = barH; slant = Mathf.Max(2, Mathf.RoundToInt(barH * .8f));
            int bx = ih + Mathf.RoundToInt(4 * size);
            bw = w - bx - deltaW;
            bar = Kit.Rect("Bar", transform, bx, (h - bh) / 2, bw, bh);
            var track = Part("Track", new FrameStyle(Palette.A(colour, .4f), Palette.Hex("#03090de0"), Palette.A(colour, .4f)), bw);
            glow = Kit.Rect("Glow", bar, -3, -3, 0, bh + 6).gameObject.AddComponent<Image>();
            glow.sprite = Frames.SlantGlow(bh, slant, 3, Palette.A(colour, .32f)); glow.type = Image.Type.Sliced; glow.raycastTarget = false;
            gain = Part("Gain", new FrameStyle(Palette.A(Palette.Good, .8f), Palette.A(Palette.Good, .55f), Palette.Good), 0);
            lag = Part("Lag", new FrameStyle(Palette.A(colour, .5f), Palette.A(Color32.Lerp(colour, Palette.White, .4f), .5f), Palette.A(colour, .5f)), 0);
            fill = Part("Fill", new FrameStyle(colour, colour, Color32.Lerp(colour, Palette.White, .45f)), 0);
            bloom = Kit.Rect("Bloom", bar, -3, -3, 0, bh + 6).gameObject.AddComponent<Image>();
            bloom.sprite = Frames.SlantGlow(bh, slant, 3, Palette.A(Color32.Lerp(colour, Palette.White, .6f), .85f)); bloom.type = Image.Type.Sliced; bloom.raycastTarget = false; bloom.enabled = false;
            repair = Mask("Repair");
            repairTiles = Tiles(repair, "chevrons", Palette.A(Palette.White, .55f));
            full = Mask("Full");
            fullTiles = Tiles(full, "stripes", Dark);
            fullImage = fullTiles.GetComponent<Image>();
            if (tenths)
            {
                ticks = new Image[9];
                for (var i = 1; i <= 9; i++)
                {
                    ticks[i - 1] = Kit.Rect("Tick", bar, (bw - slant) * i / 10f - .5f, 0, slant + 1, bh).gameObject.AddComponent<Image>();
                    ticks[i - 1].sprite = Frames.Pattern("tick", bh, slant); ticks[i - 1].raycastTarget = false;
                }
            }
            edge = Part("Edge", new FrameStyle(Warn, new Color32(0, 0, 0, 0), Warn), bw); edge.enabled = false;
            flash = Part("Flash", new FrameStyle(Palette.White, new Color32(255, 255, 255, 0), Palette.White), bw); flash.enabled = false;
            slashX = bw - slant / 2f - numbers;
            float ty = (bh - UiFont.Cap * size) / 2f;
            low = Kit.Rect("Over fill", bar, 0, 0, 0, bh); low.gameObject.AddComponent<RectMask2D>();
            high = Kit.Rect("Over track", bar, 0, 0, bw, bh); high.gameObject.AddComponent<RectMask2D>();
            lowValue = Kit.Text(low, "", slashX - 1, ty, Ink, size, 1); lowMax = Kit.Text(low, "", slashX, ty, InkMax, size);
            highValue = Kit.Text(high, "", slashX - 1, ty, Palette.White, size, 1); highMax = Kit.Text(high, "", slashX, ty, Palette.Dim, size);
            edgeValue = Kit.Text(bar, "", slashX - 1, ty, Palette.White, size, 1, TextLook.Rim); edgeMax = Kit.Text(bar, "", slashX, ty, Palette.White, size, 0, TextLook.Rim);
            if (deltaW > 0) delta = Kit.Text(transform, "", w - deltaW + 4 * size, (h - UiFont.Cap * size) / 2f, Palette.Good, size);
            Show(0, 1, 0, 0);
        }

        Image Part(string name, FrameStyle style, int width)
        {
            var img = Kit.Rect(name, bar, 0, 0, width, bh).gameObject.AddComponent<Image>();
            img.sprite = Frames.Slant(bh, slant, style); img.type = Image.Type.Sliced; img.raycastTarget = false;
            return img;
        }

        RectTransform Mask(string name)
        {
            var rt = Kit.Rect(name, bar, slant / 2f, 0, 0, bh);
            rt.gameObject.AddComponent<RectMask2D>();
            rt.gameObject.SetActive(false);
            return rt;
        }

        RectTransform Tiles(RectTransform mask, string kind, Color32 tint)
        {
            var sprite = Frames.Pattern(kind, bh, slant);
            var tile = sprite.rect.width / Frames.TexelsPerUnit;
            var img = Kit.Rect("Tiles", mask, -tile, 0, bw + 3 * tile, bh).gameObject.AddComponent<Image>();
            img.sprite = sprite; img.type = Image.Type.Tiled; img.color = tint; img.raycastTarget = false;
            return img.rectTransform;
        }

        /// <summary>The width a share of the bar fills (the slanted end included): nothing at 0, the whole bar at 1.</summary>
        int Width(float share) => share <= 0f ? 0 : Mathf.RoundToInt(slant + (bw - slant) * Mathf.Clamp01(share));

        /// <summary>The stat now, on the clock <paramref name="now"/> (seconds) of the effects: a loss is a hit, a gain a repair, as switched on. The first call, or a new maximum, sets the baseline: no effect.</summary>
        public void Set(float value, float max, float now)
        {
            if (!known || max != top) { known = true; last = lagValue = value; top = max; }
            else if (value < last && hits) { lagValue = Mathf.Max(lagValue, last); holdUntil = now + LagHold; flashAt = now; }
            else if (value > last && repairs) repairAt = now;
            last = value;
            var dt = lastNow < 0f ? 0f : Mathf.Clamp(now - lastNow, 0f, .1f);
            lastNow = now;
            if (now >= holdUntil && lagValue > value) lagValue = Mathf.MoveTowards(lagValue, value, Mathf.Max(max * .5f, (lagValue - value) * 3f) * dt);
            lagValue = Mathf.Max(lagValue, value);
            light = Mathf.MoveTowards(light, now - repairAt < RepairFor ? 1f : 0f, dt / RepairFade);
            Show(value, max, lagValue, light);
            var age = now - flashAt;
            flash.enabled = age >= 0f && age < FlashSeconds;
            if (flash.enabled) flash.canvasRenderer.SetAlpha(1f - age / FlashSeconds);
            repair.gameObject.SetActive(light > .01f && shownFill > 0);
            if (repair.gameObject.activeSelf)
            {
                repairTiles.anchoredPosition = new Vector2(-Tile(repairTiles) + now * ChevronSpeed % Tile(repairTiles), 0);
                repairTiles.GetComponent<Image>().canvasRenderer.SetAlpha(light);
            }
            if (isFull || Halted)
            {
                fullTiles.anchoredPosition = new Vector2(-Tile(fullTiles) + (isFull ? now * StripeSpeed % Tile(fullTiles) : 0f), 0);   // they run on a full bar and stand still on a stopped one
                edge.canvasRenderer.SetAlpha(.6f + .4f * Mathf.Sin(now * 5f));
            }
        }

        static float Tile(RectTransform tiles) => tiles.GetComponent<Image>().sprite.rect.width / Frames.TexelsPerUnit;

        /// <summary>A still stat (the Fit screen): the fill at <paramref name="value"/>; with <paramref name="after"/> what the module in hand would make of it: a gain in green beyond the fill,
        /// a loss in red over the part that goes, the number it would become and the change beside the bar.</summary>
        public void Preview(float value, float max, float? after, bool lessIsBetter = false)
        {
            if (after == null || Mathf.Approximately(after.Value, value)) { Show(value, max, value, 0f); SetDelta(0f, false); return; }
            var a = after.Value;
            Show(Mathf.Min(value, a), max, value, 0f, a);
            SetDelta(a - value, lessIsBetter);
        }

        void SetDelta(float d, bool lessIsBetter)
        {
            if (delta == null) return;
            d = Mathf.Round(d * 10f) / 10f;
            delta.Text = d == 0f ? "" : (d > 0 ? "+" : "-") + Mathf.Abs(d).ToString("0.#", System.Globalization.CultureInfo.InvariantCulture);
            delta.Color = d > 0 != lessIsBetter ? Palette.Good : Palette.Bad;
        }

        /// <summary>Draws the fill at <paramref name="value"/>, the pale lag up to <paramref name="lagTo"/>, the repair light, and a gain up to <paramref name="gainTo"/>; the number shown is the gain's when there is one.</summary>
        void Show(float value, float max, float lagTo, float bloomAmount, float gainTo = -1f)
        {
            float share = max > 0 ? value / max : 0f;
            int width = Width(share), lagW = Width(max > 0 ? lagTo / max : 0f), gainW = gainTo > value ? Width(gainTo / max) : 0;
            var number = Mathf.CeilToInt(gainTo >= 0f ? gainTo : value);
            var most = Mathf.RoundToInt(max);
            var wasFull = isFull;
            isFull = fills && max > 0 && value >= max;
            if (width != shownFill || number != shownValue || most != shownMax || isFull != wasFull || Halted != shownHalted || gainW != (int)gain.rectTransform.sizeDelta.x)
            {
                shownFill = width; shownValue = number; shownMax = most; shownHalted = Halted;
                Size(fill, width); fill.enabled = width > 0;
                glow.rectTransform.sizeDelta = new Vector2(width + 6, bh + 6); glow.enabled = width > 0;
                bloom.rectTransform.sizeDelta = glow.rectTransform.sizeDelta;
                Size(gain, gainW); gain.enabled = gainW > width;
                var split = width > 0 ? Mathf.Min(bw, width - slant / 2f) : 0f;
                low.sizeDelta = new Vector2(split, bh);
                high.anchoredPosition = new Vector2(split, 0); high.sizeDelta = new Vector2(bw - split, bh);
                string v = number.ToString(System.Globalization.CultureInfo.InvariantCulture), m = showMax ? "/" + most.ToString(System.Globalization.CultureInfo.InvariantCulture) : "";
                OnEdge = width > slashX - 1 - UiFont.Width(v, size) && width - slant < slashX + UiFont.Width(m, size) && width < bw;   // a whole fill's end is the bar's own, right of the numbers
                lowValue.Text = highValue.Text = OnEdge ? "" : v; lowMax.Text = highMax.Text = OnEdge ? "" : m;
                edgeValue.Text = OnEdge ? v : ""; edgeMax.Text = OnEdge ? m : "";
                float ty = (bh - UiFont.Cap * size) / 2f;
                highValue.MoveTo(slashX - 1 - split, ty); highMax.MoveTo(slashX - split, ty);
                highValue.Color = isFull ? WarnText : gainTo >= 0f ? (gainTo > value ? Palette.Good : Palette.Bad) : Palette.White;
                edgeValue.Color = highValue.Color;
                lowValue.Color = gainTo >= 0f && gainTo < lagTo ? Palette.Hex("#5a0d08") : Ink;
                icon.color = isFull || Halted ? Warn : colour;
                edge.enabled = isFull || Halted;
                full.gameObject.SetActive(isFull || Halted);
                fullImage.color = isFull ? Dark : Stopped;   // light ones on a stopped bar: they show over an empty track too
                full.sizeDelta = new Vector2(bw - slant, bh);
                repair.sizeDelta = new Vector2(Mathf.Max(0, width - slant), bh);
                for (var i = 0; i < ticks.Length; i++) ticks[i].color = (i + 1) / 10f <= share + 1e-4f ? Palette.A(Ink, .45f) : Palette.A(Palette.White, .16f);
            }
            if (lagW != shownLag)
            {
                shownLag = lagW;
                Size(lag, lagW);
            }
            lag.enabled = lagW > width;
            if (gainTo >= 0f && gainTo < value) { lag.color = Palette.Bad; Size(lag, Width(value / max)); lag.enabled = true; }
            else lag.color = Color.white;
            bloom.enabled = bloomAmount > .01f && width > 0;
            if (bloom.enabled) bloom.canvasRenderer.SetAlpha(bloomAmount);
        }

        void Size(Image img, int width) => img.rectTransform.sizeDelta = new Vector2(width, bh);
    }
}
