using GD.Core.Sim;
using GD.Core.View;
using GD.UI;
using UnityEngine;

namespace GD.Features.Flight.View
{
    /// <summary>The line at the top that says why a move order did nothing when the ship has no engine ("No engine fitted: this ship cannot fly.", the same amber pill as the rim's and the weapons' lines), on a canvas of its own
    /// (<see cref="TopLine"/> places it: its own row, or a menu screen's header).</summary>
    public sealed class NoEngineLine
    {
        /// <summary>Above the menu screens (50: the Map, Missions, Fit show over the world, and a refused tap on them must still say why) and under the popups (60).</summary>
        public const int Order = TopLine.OverScreens;
        const int Top = 90;   // its own row: the rim's warning is at 40, the weapons-locked line at 64
        const int Rank = 4;   // the answer to a press: first in a screen's header

        readonly TopLine line;

        NoEngineLine(TopLine line) { this.line = line; }

        public bool Shown => line.Shown;

        public static NoEngineLine Create(HudSlots hud, Transform parent = null)
        {
            var root = UiRoot.Create("Flight HUD", Order, parent);
            return new NoEngineLine(new TopLine(hud, root, "No engine", Top, Rank));
        }

        public void Show(bool show)
        {
            if (show) line.Show(ShipSpeeds.NoEngine, Palette.Amber); else line.Hide();
        }
    }
}
