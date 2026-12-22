using GD.UI;
using UnityEngine;

namespace GD.Core.View
{
    /// <summary>Where a module's hexagon key stands at the bottom right of the flight screen: above the corner the web page's fullscreen key covers, left of the keys that came before it
    /// (<see cref="HudSlots.Corner"/>).</summary>
    public static class CornerSpot
    {
        /// <summary>Takes the place of the key called <paramref name="id"/>: its left, top, width and height in GUI units.</summary>
        public static (float X, float Y, int W, int H) Take(HudSlots hud, UiRoot root, string id)
        {
            var big = root.Big;
            int h = big ? hud.TapMin + 12 : 52, page = big ? 72 : 44, pad = big ? 14 : 12, gap = big ? 10 : 6;
            var w = Mathf.CeilToInt(Frames.HexWidth(h));
            hud.Corner(id, page + h);
            return (root.Width - pad - w - hud.CornerPlace(id) * (w + gap), root.Height - page - h, w, h);
        }
    }
}
