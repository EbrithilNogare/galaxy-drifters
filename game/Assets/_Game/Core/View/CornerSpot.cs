using GD.UI;
using UnityEngine;

namespace GD.Core.View
{
    /// <summary>Where a module's hexagon key stands at the bottom right of the flight screen: above the corner the web page's fullscreen key covers, left of the keys that came before it
    /// (<see cref="HudSlots.Corner"/>).</summary>
    public static class CornerSpot
    {
        static int Page(bool big) => big ? 72 : 44;

        /// <summary>The left end of what stands at the bottom right now (the keys there, else the web page's own): a row at the bottom ends before it.</summary>
        public static int Left(HudSlots hud, UiRoot root)
        {
            var n = hud.CornerPlace(null);   // nobody's place: all of them
            return n == 0 ? root.Width - Page(root.Big) : Size(hud, root, n - 1).X;
        }

        static (int X, int Y, int W, int H) Size(HudSlots hud, UiRoot root, int place)
        {
            var big = root.Big;
            int h = big ? hud.TapMin + 12 : 52, w = Mathf.CeilToInt(Frames.HexWidth(h));
            return (root.Width - (big ? 14 : 12) - w - place * (w + (big ? 10 : 6)), root.Height - Page(big) - h, w, h);
        }

        /// <summary>Takes the place of the key called <paramref name="id"/>: its left, top, width and height in GUI units.</summary>
        public static (float X, float Y, int W, int H) Take(HudSlots hud, UiRoot root, string id)
        {
            var spot = Size(hud, root, hud.CornerPlace(id));
            hud.Corner(id, root.Height - spot.Y);
            return spot;
        }
    }
}
