using System;

namespace GD.UI
{
    /// <summary>The locked pixel size of the GUI (design/hud.js pixel, docs/design/07-ui-controls.md → GUI): a Full HD screen is 960 × 540
    /// art pixels, one art pixel is a whole number of real pixels, never a fraction. Phones keep that size and get larger parts (Big).</summary>
    public static class Pixel
    {
        /// <summary>Real pixels per art pixel: max(1, round(min(w / 960, h / 540))), rounding halves up like JavaScript.</summary>
        public static int Scale(int width, int height) => Math.Max(1, Round(Math.Min(width / 960f, height / 540f)));

        /// <summary>JavaScript's Math.round: halves go up (so -1.5 → -1, 2.5 → 3), unlike .NET's banker's rounding.</summary>
        public static int Round(float v) => (int)Math.Floor(v + 0.5f);

        /// <summary>Phones get larger parts and size-2 text. Decided by the physical size of the screen: its shorter side in CSS pixels
        /// (real pixels × 96 / dpi; the web reports 96 dpi × the device pixel ratio) is under 500: a phone held sideways is about 360-430,
        /// a tablet 600 and more. No dpi known (0): the platform's own word, <paramref name="mobile"/>.</summary>
        public static bool IsBig(int width, int height, float dpi, bool mobile) =>
            dpi > 1f ? Math.Min(width, height) * 96f / dpi < 500f : mobile;
    }
}
