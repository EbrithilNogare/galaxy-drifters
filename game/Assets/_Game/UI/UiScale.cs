using System;

namespace GD.UI
{
    /// <summary>How much smaller or larger than the locked pixel size the GUI is drawn (<see cref="Pixel"/>): the desktop's smaller GUI and the player's "UI scale" setting (Auto, Small, Normal, Large).
    /// The numbers come from data/graphics.json, set by the Settings feature when the game starts; until then every factor is 1, so a screen built without the game (tests, pictures) is drawn at the locked size.
    /// <see cref="Version"/> goes up when anything changes, so every <see cref="UiRoot"/> places itself again.</summary>
    public static class UiScale
    {
        public enum Choice { Auto, Small, Normal, Large }

        static float desktop = 1f, small = 1f, large = 1f;
        static Choice current = Choice.Auto;

        public static int Version { get; private set; }

        /// <summary>The numbers of data/graphics.json: the GUI's factor on a desktop (Auto), and for Small and Large (Normal is 1).</summary>
        public static void Use(float desktopFactor, float smallFactor, float largeFactor)
        {
            desktop = desktopFactor; small = smallFactor; large = largeFactor;
            Version++;
        }

        public static Choice Current
        {
            get => current;
            set { if (value == current) return; current = value; Version++; }
        }

        /// <summary>The factor on the canvas scale now: Auto is the desktop factor on a desktop and 1 on a phone; Small is not smaller than 1 on a phone.</summary>
        public static float Factor(bool phone) => current switch
        {
            Choice.Small => phone ? 1f : small,   // a phone's buttons are as small as a finger allows (data/hud.json phoneTapMin): the GUI never gets smaller there
            Choice.Large => large,
            Choice.Normal => 1f,
            _ => phone ? 1f : desktop,
        };

        /// <summary>No phone gets a stage narrower than this many units: a 1440-line phone (3088 x 1440) has it anyway, so every screen is laid out for it.</summary>
        const float Narrowest = 1029f;

        /// <summary>The scale of the GUI on a screen of <paramref name="w"/> by <paramref name="h"/> real pixels. A phone (<paramref name="big"/>) whose whole step is 1, one with a 720 or 750-line screen, takes the exact
        /// fraction instead: rounded down, its keys would be a quarter smaller than on other phones, too small for a finger.</summary>
        public static float Of(int w, int h, bool big)
        {
            var whole = Pixel.Scale(w, h);
            var scale = Scale(whole, Factor(big));
            return big && whole == 1 ? Math.Max(scale, Math.Min(w / Narrowest, h / 540f) * Factor(true)) : scale;
        }

        /// <summary>The scale a canvas really has: the whole-number <see cref="Pixel.Scale"/> times <paramref name="factor"/>, never under 1 real pixel per art pixel, and a whole number when it is
        /// within a tenth of one (so most screens keep crisp pixels and only a screen that needs a fraction gets one).</summary>
        public static float Scale(int whole, float factor)
        {
            var scaled = Math.Max(1f, whole * factor);
            var near = (float)Math.Round(scaled);
            return Math.Abs(scaled - near) < 0.1f ? Math.Max(1f, near) : scaled;
        }
    }
}
