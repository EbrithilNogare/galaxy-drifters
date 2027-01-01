using System;

namespace GD.UI
{
    /// <summary>How large the GUI is drawn: the size a screen has at 100% (<see cref="Whole"/>), times the player's "UI scale" (<see cref="Percent"/>, a slider in Settings), held back where a layout would no longer fit on the
    /// screen whole (<see cref="Of"/>). The desktop's factor comes from data/graphics.json, set by the Settings feature when the game starts; until then it is 1, so a screen built without the game (tests, pictures) is drawn at the
    /// locked pixel size (<see cref="Pixel"/>). <see cref="Version"/> goes up when anything changes, so every <see cref="UiRoot"/> places itself again.</summary>
    public static class UiScale
    {
        public const int Normal = 100;
        static float desktop = 1f;
        static int percent = Normal;

        public static int Version { get; private set; }

        /// <summary>data/graphics.json desktopUi: the GUI's factor on a desktop at 100%. A phone's is 1.</summary>
        public static void Use(float desktopFactor) { desktop = desktopFactor; Version++; }

        /// <summary>The player's UI scale.</summary>
        public static int Percent
        {
            get => percent;
            set { if (value == percent) return; percent = value; Version++; }
        }

        /// <summary>The smallest stage, in units, the HUD and the windows and lines round it are laid out for: the status block, all six menu keys and the map side by side.</summary>
        public static (int w, int h) HudLeast(bool phone) => phone ? (800, 386) : (640, 360);

        /// <summary>The smallest stage a menu screen that fills the view is laid out for (Fit, Lab, Missions, Map, Trade, Garage): on a smaller one their words run into each other.</summary>
        public static (int w, int h) MenuLeast(bool phone) => phone ? (975, 450) : (800, 450);

        /// <summary>No phone gets a stage narrower than this many units: a 1440-line phone (3088 x 1440) has it anyway, so every screen is laid out for it.</summary>
        const float Narrowest = 1029f;

        /// <summary>Real pixels per unit at 100% on a screen of <paramref name="w"/> by <paramref name="h"/> real pixels: never under 1. A phone (<paramref name="big"/>) whose whole step is 1, one with a 720 or 750-line
        /// screen, takes the exact fraction instead: rounded down, its keys would be a quarter smaller than on other phones, too small for a finger.</summary>
        public static float Whole(int w, int h, bool big)
        {
            var whole = Pixel.Scale(w, h);
            var scale = Near(whole, big ? 1f : desktop);
            return big && whole == 1 ? Math.Max(scale, Math.Min(w / Narrowest, h / 540f)) : scale;
        }

        /// <summary>Real pixels per unit now: 100% times the player's percent, but never so large that the screen holds less than <paramref name="least"/> units (nothing given: the HUD's).</summary>
        public static float Of(int w, int h, bool big, (int w, int h)? least = null) => Of(w, h, big, percent, least);

        public static float Of(int w, int h, bool big, int percent, (int w, int h)? least = null)
        {
            var need = least ?? HudLeast(big);
            return Math.Max(.1f, Math.Min(Whole(w, h, big) * percent / Normal, Math.Min(w / (float)need.w, h / (float)need.h)));
        }

        /// <summary>Whole pixels times a factor, never under 1, and a whole number when it is within a tenth of one (so most screens keep crisp pixels at 100%).</summary>
        static float Near(int whole, float factor)
        {
            var scaled = Math.Max(1f, whole * factor);
            var near = (float)Math.Round(scaled);
            return Math.Abs(scaled - near) < 0.1f ? Math.Max(1f, near) : scaled;
        }

        /// <summary>The percent that draws the GUI as large as one of the four choices before the slider did on this screen (0 Auto, 1 Small, 2 Normal, 3 Large), in steps of <paramref name="step"/>. Frozen: it has its own numbers.</summary>
        public static int FromChoice(int choice, int w, int h, bool big, int step)
        {
            var factor = choice == 1 ? (big ? 1f : .55f) : choice == 2 ? 1f : choice == 3 ? 1.4f : big ? 1f : .7f;
            return Pixel.Round(Near(Pixel.Scale(w, h), factor) / Near(Pixel.Scale(w, h), big ? 1f : .66f) * Normal / step) * step;
        }

        /// <summary>The percent that draws the GUI as large as <paramref name="percent"/> did before 2027-01-01, when the 120% of a desktop became its 100%; a phone's did not change. Frozen like <see cref="FromChoice"/>.</summary>
        public static int FromBefore(int percent, bool big, int step) => big ? percent : Pixel.Round(percent / 1.2f / step) * step;
    }
}
