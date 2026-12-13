using UnityEngine;

namespace GD.UI
{
    /// <summary>Where the top right of the screen puts its parts (docs/design-system.md → The look): the map, a hexagon standing on a point, in the corner, and the menu's hexagon keys in one row left of it,
    /// in their order left to right, the last one next to the map (decisions 2026-12-13: the HUD keeps hexagons). The HUD feature places only the keys shown. All numbers are units measured from the screen's
    /// top-left corner, whose width is the screen's width in units.</summary>
    public static class MenuRow
    {
        public const int Margin = 8, Gap = 3;

        /// <summary>The map's height (a hexagon: its width is <see cref="MapWidth"/>).</summary>
        public static int MapSize(bool big) => big ? 136 : 104;
        public static int MapWidth(bool big) => Mathf.CeilToInt(Frames.HexWidth(MapSize(big)));
        /// <summary>A key is a hexagon this high (a phone's at least data/hud.json phoneTapMin) and this wide.</summary>
        public static int KeyHeight(bool big) => big ? 70 : 48;
        public static int KeyWidth(bool big) => Mathf.CeilToInt(Frames.HexWidth(KeyHeight(big)));

        /// <summary>The map's left edge.</summary>
        public static int MapX(int artWidth, bool big) => artWidth - Margin - MapWidth(big);

        /// <summary>The top-left corner of key <paramref name="index"/> of <paramref name="count"/> shown: a row that ends one gap left of the map.</summary>
        public static (int x, int y) Slot(int index, int count, int artWidth, bool big)
        {
            var step = KeyWidth(big) + Gap;
            return (MapX(artWidth, big) - 3 * Gap - (count - index) * step + Gap, Margin);
        }
    }
}
