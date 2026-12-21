using GD.Core.Sim;
using GD.UI;
using UnityEngine;

namespace GD.Features.Flight.View
{
    /// <summary>The line at the top that says why a move order did nothing when the ship has no engine ("No engine fitted: this ship cannot fly.", the same amber pill as the rim's and the weapons' lines), on a canvas of its own.
    /// Made again only when the screen size changes.</summary>
    public sealed class NoEngineLine
    {
        /// <summary>Above the menu screens (50: the Map, Missions, Fit show over the world, and a refused tap on them must still say why) and under the popups (60).</summary>
        public const int Order = 55;
        const int Top = 90;   // its own row: the rim's warning is at 40, the weapons-locked line at 64

        readonly UiRoot root;
        readonly RectTransform holder;
        int builtWidth = -1;
        bool builtBig, on;

        NoEngineLine(UiRoot root, RectTransform holder) { this.root = root; this.holder = holder; }

        public bool Shown => on && holder.gameObject.activeSelf && holder.childCount > 0;

        public static NoEngineLine Create(Transform parent = null)
        {
            var root = UiRoot.Create("Flight HUD", Order, parent);
            var holder = Kit.Rect("No engine", root.Art, 0, 0, 0, 0);
            holder.gameObject.SetActive(false);
            return new NoEngineLine(root, holder);
        }

        public void Show(bool show)
        {
            if (root.Width != builtWidth || root.Big != builtBig)
            {
                builtWidth = root.Width; builtBig = root.Big;
                for (int i = holder.childCount - 1; i >= 0; i--) Kill(holder.GetChild(i).gameObject);
                Kit.Banner(holder, ShipSpeeds.NoEngine, root.Width / 2f, Top, Palette.Amber, root.Big ? 2 : 1);
            }
            on = show;
            if (holder.gameObject.activeSelf != show) holder.gameObject.SetActive(show);
        }

        static void Kill(Object o)
        {
            if (Application.isPlaying) Object.Destroy(o); else Object.DestroyImmediate(o);
        }
    }
}
