namespace GD.UI
{
    /// <summary>Where the top right of the screen puts its parts (design/hud.js radar): the map in the corner, and the menu's hexagon buttons beside it in two rows that fit into
    /// each other, button 0 next to the map. The HUD feature fills the first <see cref="Used"/> places. All numbers are art pixels
    /// measured from the screen's top-left corner, whose width is the screen's art width.</summary>
    public static class MenuRow
    {
        public const int Margin = 8;

        public static int MapWidth(bool big) => big ? 150 : 104;
        public static int MapHeight(bool big) => Kit.HexHeight(MapWidth(big));
        public static int ButtonWidth(bool big) => big ? 100 : 54;
        public static int ButtonHeight(bool big) => Kit.HexHeight(ButtonWidth(big));

        /// <summary>The map's left edge.</summary>
        public static int MapX(int artWidth, bool big) => artWidth - Margin - MapWidth(big);

        /// <summary>The top-left corner of button <paramref name="index"/>: left of the map, every other one a half row lower.</summary>
        public static (int x, int y) Slot(int index, int artWidth, bool big)
        {
            int bw = ButtonWidth(big), bh = ButtonHeight(big);
            float step = bw - bh / 4f + 2;
            return (Pixel.Round(MapX(artWidth, big) + MapWidth(big) * .09f - bw - index * step), Margin + index % 2 * (bh / 2 + 1));
        }
    }
}
