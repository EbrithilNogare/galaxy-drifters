using GD.UI;
using UnityEngine;

namespace GD.Features.Rim.View
{
    /// <summary>What the player is told at the edge of the system (docs/design/07-ui-controls.md → The rim), on a canvas of its own under the HUD's: near the rim a pill of amber glass at the top, "Edge of the system: asteroids
    /// beyond"; outside it a red one that pulses, "Asteroid storm: head back". Made again only when the words, the colour or the screen size change. The chevrons round the ship are in the world (<see cref="RimArrow"/>).</summary>
    public sealed class RimWarning
    {
        public enum Mode { None, Near, Storm }

        public const string NearText = "Edge of the system: asteroids beyond", StormText = "Asteroid storm: head back";
        const int Top = 40;

        readonly UiRoot root;
        readonly RectTransform holder;
        readonly CanvasGroup pulse;
        Mode shown = Mode.None;
        int shownWidth = -1;
        bool shownBig;

        public Mode Shown => shown;

        RimWarning(UiRoot root, RectTransform holder, CanvasGroup pulse)
        {
            this.root = root; this.holder = holder; this.pulse = pulse;
        }

        public static RimWarning Create(Transform parent = null)
        {
            var root = UiRoot.Create("Rim HUD", 8, parent);
            var holder = Kit.Rect("Warning", root.Art, 0, 0, 0, 0);
            var pulse = holder.gameObject.AddComponent<CanvasGroup>();
            pulse.blocksRaycasts = false; pulse.interactable = false;
            return new RimWarning(root, holder, pulse);
        }

        /// <summary>The words and colour for a mode, or null for none.</summary>
        public static (string text, Color32 colour)? Words(Mode mode) =>
            mode == Mode.Near ? (NearText, Palette.Amber) : mode == Mode.Storm ? (StormText, Palette.Bad) : ((string, Color32)?)null;

        /// <param name="mode">What to say.</param>
        /// <param name="clock">Seconds, for the pulse of the storm.</param>
        public void Show(Mode mode, float clock)
        {
            if (mode != shown || root.Width != shownWidth || root.Big != shownBig) Rebuild(mode);
            pulse.alpha = mode == Mode.Storm ? 0.65f + 0.35f * Mathf.Sin(clock * 7f) : 1f;
        }

        void Rebuild(Mode mode)
        {
            shown = mode; shownWidth = root.Width; shownBig = root.Big;
            for (int i = holder.childCount - 1; i >= 0; i--) Gone.Kill(holder.GetChild(i).gameObject);
            var words = Words(mode);
            if (words == null) return;
            Kit.Banner(holder, words.Value.text, root.Width / 2f, Top, words.Value.colour, root.Big ? 2 : 1);
        }

        public void Destroy() { if (root) Gone.Kill(root.gameObject); }
    }
}
