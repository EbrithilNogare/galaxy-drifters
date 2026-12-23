using GD.Core.View;
using GD.UI;
using UnityEngine;

namespace GD.Features.Rim.View
{
    /// <summary>What the player is told at the edge of the system (docs/design/07-ui-controls.md → The rim), on a canvas of its own under the HUD's: near the rim a pill of amber glass at the top, "Edge of the system: asteroids
    /// beyond"; outside it a red one that pulses, "Asteroid storm: head back" (<see cref="TopLine"/> places it: its own row, or a menu screen's header). The chevrons round the ship are in the world (<see cref="RimArrow"/>).</summary>
    public sealed class RimWarning
    {
        public enum Mode { None, Near, Storm }

        public const string NearText = "Edge of the system: asteroids beyond", StormText = "Asteroid storm: head back";
        const int Top = 40;
        const int Rank = 1;   // a standing state: the answer to a press comes before it in a screen's header

        readonly UiRoot root;
        readonly TopLine line;
        readonly CanvasGroup pulse;
        Mode shown = Mode.None;

        public Mode Shown => shown;

        RimWarning(UiRoot root, TopLine line, CanvasGroup pulse)
        {
            this.root = root; this.line = line; this.pulse = pulse;
        }

        public static RimWarning Create(HudSlots hud, Transform parent = null)
        {
            var root = UiRoot.Create("Rim HUD", 8, parent);
            var line = new TopLine(hud, root, "Warning", Top, Rank);
            var pulse = line.Holder.gameObject.AddComponent<CanvasGroup>();
            pulse.blocksRaycasts = false; pulse.interactable = false;
            return new RimWarning(root, line, pulse);
        }

        /// <summary>The words and colour for a mode, or null for none.</summary>
        public static (string text, Color32 colour)? Words(Mode mode) =>
            mode == Mode.Near ? (NearText, Palette.Amber) : mode == Mode.Storm ? (StormText, Palette.Bad) : ((string, Color32)?)null;

        /// <param name="mode">What to say.</param>
        /// <param name="clock">Seconds, for the pulse of the storm.</param>
        public void Show(Mode mode, float clock)
        {
            shown = mode;
            var words = Words(mode);
            if (words == null) line.Hide(); else line.Show(words.Value.text, words.Value.colour);
            pulse.alpha = mode == Mode.Storm ? 0.65f + 0.35f * Mathf.Sin(clock * 7f) : 1f;
        }

        public void Destroy() { if (root) Scrap.Kill(root.gameObject); }
    }
}
