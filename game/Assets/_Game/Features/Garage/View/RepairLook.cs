using GD.UI;
using UnityEngine;
using UnityEngine.UI;

namespace GD.Features.Garage.View
{
    /// <summary>What a ship being repaired looks like on the Garage's large picture (a plain stand-in for the repair robots of task place-models): the picture under it is dark, and a scan line passes over the model from its top to its bottom,
    /// leaving the whole picture behind it; welding sparks flicker along the line. No number, no countdown. Made over the dark picture's own rect (<see cref="Of"/>); <see cref="Set"/> moves it to a moment (a share 0 to 1 and the time in
    /// seconds, for the flicker) and allocates nothing: every part exists already. The screen gives the same texture to <see cref="Whole"/> as to the dark picture.</summary>
    sealed class RepairLook
    {
        const int Sparks = 10;

        readonly RectTransform mask, line, glow;
        readonly Image[] sparks = new Image[Sparks];
        readonly float x, y, w, h, zf, bandX, band;   // band: the scan line is as wide as the ship, not as its picture

        /// <summary>The picture that shows whole above the scan line (its own copy of the model's picture).</summary>
        public RawImage Whole { get; }

        RepairLook(RawImage dark, float zf, float shipWidth)
        {
            this.zf = zf;
            var rect = dark.rectTransform;
            var parent = rect.parent;
            x = rect.anchoredPosition.x; y = -rect.anchoredPosition.y; w = rect.sizeDelta.x; h = rect.sizeDelta.y;
            band = Mathf.Min(w, shipWidth + 8 * zf); bandX = x + (w - band) / 2f;
            mask = Kit.Rect("Repaired", parent, x, y, w, 0);
            mask.gameObject.AddComponent<RectMask2D>();
            Whole = Kit.Rect("Whole", mask, 0, 0, w, h).gameObject.AddComponent<RawImage>();
            Whole.raycastTarget = false;
            glow = Flat("Scan glow", parent, band, 12 * zf, Palette.A(Palette.Holo, .16f));
            line = Flat("Scan line", parent, band, Mathf.Max(1f, Mathf.Round(1.5f * zf)), Palette.A(Palette.Ink, .95f));
            for (int i = 0; i < Sparks; i++) sparks[i] = Flat("Weld spark", parent, Mathf.Max(3f, Mathf.Round(3f * zf)), Mathf.Max(3f, Mathf.Round(3f * zf)), Palette.AmberInk).GetComponent<Image>();
        }

        /// <summary>The look over <paramref name="dark"/>, the model's picture, on which the ship is <paramref name="shipWidth"/> units wide (the sibling rects it makes are drawn above it).</summary>
        public static RepairLook Of(RawImage dark, float zf, float shipWidth) => new RepairLook(dark, zf, shipWidth);

        static RectTransform Flat(string name, Transform parent, float w, float h, Color32 color)
        {
            var rt = Kit.Rect(name, parent, 0, 0, w, h);
            var image = rt.gameObject.AddComponent<Image>();
            image.color = color; image.raycastTarget = false;
            return rt;
        }

        /// <summary>The scan is <paramref name="share"/> of the way down; <paramref name="seconds"/> flickers the sparks (they jump about ten times a second).</summary>
        public void Set(float share, float seconds)
        {
            var edge = share * h;
            mask.sizeDelta = new Vector2(w, edge);
            line.anchoredPosition = new Vector2(bandX, -(y + edge));
            glow.anchoredPosition = new Vector2(bandX, -(y + edge - 6 * zf));
            var step = Mathf.FloorToInt(seconds * 10f);
            for (int i = 0; i < Sparks; i++)
            {
                var k = Hash(i, step);
                var on = (k & 3) != 0 && share < 1f;
                sparks[i].enabled = on;
                if (!on) continue;
                var rx = ((k >> 3) & 1023) / 1023f;
                var up = (((k >> 13) & 1023) / 1023f) * 9f * zf;
                sparks[i].rectTransform.anchoredPosition = new Vector2(bandX + rx * band, -(y + edge - up));
                sparks[i].color = ((k >> 24) & 1) == 0 ? (Color)Palette.AmberInk : (Color)Palette.White;
            }
        }

        static uint Hash(int a, int b)
        {
            unchecked
            {
                var k = (uint)(a * 7919 + b * 104729 + 13) * 2654435761u;
                k ^= k >> 15; k *= 2246822519u; k ^= k >> 13;
                return k;
            }
        }

        /// <summary>The scan is done: everything of the look goes (the whole picture alone shows).</summary>
        public void Hide()
        {
            if (mask) mask.gameObject.SetActive(false);
            if (line) line.gameObject.SetActive(false);
            if (glow) glow.gameObject.SetActive(false);
            for (int i = 0; i < Sparks; i++) if (sparks[i]) sparks[i].gameObject.SetActive(false);
        }
    }
}
