namespace GD.UI
{
    /// <summary>Where the top right of the screen puts its parts (docs/design-system.md → The look): the round map in the corner, and the menu's keys in one row left of it,
    /// in their order left to right, the last one next to the map. The HUD feature places only the keys shown. All numbers are units measured from the screen's
    /// top-left corner, whose width is the screen's width in units.</summary>
    public static class MenuRow
    {
        public const int Margin = 8, Gap = 6;

        public static int MapSize(bool big) => big ? 132 : 96;
        public static int KeyWidth(bool big) => big ? 64 : 46;
        public static int KeyHeight(bool big) => big ? 64 : 48;

        /// <summary>The map's left edge.</summary>
        public static int MapX(int artWidth, bool big) => artWidth - Margin - MapSize(big);

        /// <summary>The top-left corner of key <paramref name="index"/> of <paramref name="count"/> shown: a row that ends one gap left of the map.</summary>
        public static (int x, int y) Slot(int index, int count, int artWidth, bool big)
        {
            var step = KeyWidth(big) + Gap;
            return (MapX(artWidth, big) - 2 * Gap - (count - index) * step + Gap, Margin);
        }
    }
}
