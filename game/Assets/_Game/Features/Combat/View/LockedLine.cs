using GD.Core.View;
using GD.UI;

namespace GD.Features.Combat.View
{
    /// <summary>The line at the top for a few seconds after a press on Fire was refused: "Weapons locked: station safe zone" (docs/design/07-ui-controls.md → Fighting), the GUI's own <see cref="Kit.Banner"/> on a canvas of its own
    /// (<see cref="TopLine"/> places it: its own row, or a menu screen's header). The mark over an Alert enemy ("!") is on its label (<see cref="GD.Core.View.ShipLabel"/>).</summary>
    public sealed class LockedLine
    {
        public const string Text = "Weapons locked: station safe zone";
        const int Top = 64;   // under the rim's warning (top 40), which never shows at a station
        const int Rank = 2;

        readonly TopLine line;

        LockedLine(TopLine line) { this.line = line; }

        /// <summary>Whether the line shows now (the tests read it).</summary>
        public bool Shown => line.Shown;
        /// <summary>What it says now, or null.</summary>
        public string Words { get; private set; }

        public static LockedLine Create(HudSlots hud)
        {
            var root = UiRoot.Create("Alert HUD", 9);
            return new LockedLine(new TopLine(hud, root, "Weapons locked", Top, Rank));
        }

        /// <summary>Shows other words in the same row this frame (a pack that was called).</summary>
        public void Say(string words, UnityEngine.Color32 ink) { Words = words; line.Show(words, ink); }

        /// <param name="on">Whether the line shows this frame.</param>
        public void End(bool on)
        {
            if (on) Say(Text, Palette.Amber); else { Words = null; line.Hide(); }
        }
    }
}
