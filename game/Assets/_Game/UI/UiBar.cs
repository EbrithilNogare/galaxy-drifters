using UnityEngine;

namespace GD.UI
{
    /// <summary>A bar of hexagon cells (design/hud.js bar): the frame plate under, the fill (a light top edge, a dark bottom edge, a dark notch every
    /// cell) cut to the plate's pointed ends, the label on the left and "value/max" on the right, white with a black rim.
    /// Always these colours: hp red, shield blue, cargo orange, xp purple. Make it with <see cref="Kit.Bar"/>.</summary>
    public sealed class UiBar : MonoBehaviour
    {
        PixelRects fill;
        PixelText valueText;
        BarKind kind;
        int w, h;
        bool set;
        int lastShown, lastMax, lastWidth;
        string lastText;

        public void Init(BarKind kind, int w, int h, int size, string label)
        {
            this.kind = kind; this.w = w; this.h = h;
            var fillRect = Kit.Rect("Fill", transform, 0, 0, w, h);
            fill = fillRect.gameObject.AddComponent<PixelRects>();
            fill.raycastTarget = false;
            float ty = Pixel.Round((h - 7 * size) / 2f);   // the line's top, hud.js
            if (label.Length > 0) Kit.Text(transform, label, 5 + h / 3f, ty, Palette.White, size, 0, true);
            valueText = Kit.Text(transform, "", label.Length > 0 ? w - 4 - h / 3f : w / 2f, ty, Palette.White, size, label.Length > 0 ? 1 : .5f, true);
            Set(0, 1);
        }

        /// <summary>The bar's level; the text defaults to "ceil(value)/max".</summary>
        public void Set(float value, float max, string text = null)
        {
            // a HUD calls this every frame: nothing changes (no rebuild, no string) while the shown number, the maximum, the text and the filled width stay the same
            int shown = Mathf.CeilToInt(value), top = Mathf.RoundToInt(max), width = FilledWidth(w, value, max);
            if (set && shown == lastShown && top == lastMax && width == lastWidth && text == lastText) return;
            set = true; lastShown = shown; lastMax = top; lastWidth = width; lastText = text;
            valueText.Text = text ?? $"{shown}/{top}";
            Cells(fill, kind, w, h, value, max);
        }

        /// <summary>How many pixels of the plate the bar fills (hud.js: w - 6 times the share).</summary>
        public static int FilledWidth(int w, float v, float max) => Pixel.Round((w - 6) * Mathf.Clamp01(v / (max == 0 ? 1 : max)));

        /// <summary>The coloured part, as rectangles measured from the plate's top-left corner (hud.js bar: 3 px in from the frame, rows 3 to h-4).</summary>
        public static void Cells(PixelRects into, BarKind kind, int w, int h, float v, float max)
        {
            into.Clear();
            var (lo, mid, hi) = Palette.Of(kind);
            var full = FilledWidth(w, v, max);
            var cell = Mathf.Max(8, Pixel.Round(h * .8f));
            // the colour of a row, its left end and its right end; rows with the same ends and colour become one rectangle
            int runStart = -1, runL = 0, runE = 0;
            Color32 runC = default;
            void Flush(int endRow) { if (runStart >= 0) into.Add(runL, runStart, runE - runL, endRow - runStart, runC); runStart = -1; }
            for (var j = 3; j < h - 3; j++)
            {
                int t = Shapes.Tip(j, h), l = 3 + t, e = 3 + full - t;
                var c = j == 3 ? hi : j > h - 6 ? lo : mid;
                if (e <= l) { Flush(j); continue; }
                if (runStart < 0 || l != runL || e != runE || !c.Equals(runC)) { Flush(j); runStart = j; runL = l; runE = e; runC = c; }
            }
            Flush(h - 3);
            // the notches: one dark pixel column per cell, slanted with the pointed ends (hud.js: k - t, only inside the coloured part)
            for (var k = cell + 3; k < full + 2; k += cell)
            {
                int start = -1, px = 0;
                for (var j = 3; j <= h - 3; j++)
                {
                    var on = false; int x = 0;
                    if (j < h - 3) { var t = Shapes.Tip(j, h); x = k - t; on = k > 3 + 2 * t && 3 + full - t > 3 + t; }
                    if (start >= 0 && (!on || x != px)) { into.Add(px, start, 1, j - start, lo); start = -1; }
                    if (on && start < 0) { start = j; px = x; }
                }
            }
        }
    }
}
