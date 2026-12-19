using GD.UI;
using UnityEngine;
using UnityEngine.UI;

namespace GD.Features.Rim.View
{
    /// <summary>What the player is told at the edge of the system (docs/design/07-ui-controls.md → The rim), on a canvas of its own under the HUD's: near the rim a pill of amber glass at the top, "Edge of the system: asteroids
    /// beyond"; outside it a red one that pulses, "Asteroid storm: head back", and two chevrons on a ring round the ship that point to the star. Made again only when the words, the colour or the screen size change.</summary>
    public sealed class RimWarning
    {
        public enum Mode { None, Near, Storm }

        public const string NearText = "Edge of the system: asteroids beyond", StormText = "Asteroid storm: head back";
        const int Top = 40;

        readonly UiRoot root;
        readonly RectTransform holder, arrow;
        readonly CanvasGroup pulse;
        readonly Image[] chevrons = new Image[2];
        Mode shown = Mode.None;
        int shownWidth = -1;
        bool shownBig;

        public Mode Shown => shown;
        public bool ArrowShown => arrow.gameObject.activeSelf;
        /// <summary>What the arrow hangs on (the tests read it: the whole screen, not the safe area).</summary>
        public Transform ArrowParent => arrow.parent;
        /// <summary>The arrow's two chevrons' rotation (degrees about the screen's z) and where they are on the art, for the tests.</summary>
        public float ArrowAngle => chevrons[0].rectTransform.localEulerAngles.z;
        public Vector2 ArrowAt => chevrons[0].rectTransform.anchoredPosition;
        /// <summary>The whole screen in art units (the arrow follows the ship over the world, so it is not kept in from the edges; the words are, they sit in the safe area).</summary>
        public int Width => root.FullWidth;
        public int Height => root.FullHeight;

        RimWarning(UiRoot root, RectTransform holder, CanvasGroup pulse, RectTransform arrow)
        {
            this.root = root; this.holder = holder; this.pulse = pulse; this.arrow = arrow;
        }

        public static RimWarning Create(Transform parent = null)
        {
            var root = UiRoot.Create("Rim HUD", 8, parent);
            var holder = Kit.Rect("Warning", root.Art, 0, 0, 0, 0);
            var pulse = holder.gameObject.AddComponent<CanvasGroup>();
            pulse.blocksRaycasts = false; pulse.interactable = false;
            var arrow = Kit.Rect("To the star", root.Full, 0, 0, 0, 0);
            var made = new RimWarning(root, holder, pulse, arrow);
            for (int i = 0; i < 2; i++)
            {
                var c = Kit.Icon(arrow, "Chevron", 0, 0, 1.4f);
                c.color = Palette.Bad; c.rectTransform.pivot = new Vector2(.5f, .5f);
                made.chevrons[i] = c;
            }
            arrow.gameObject.SetActive(false);
            return made;
        }

        /// <summary>The words and colour for a mode, or null for none.</summary>
        public static (string text, Color32 colour)? Words(Mode mode) =>
            mode == Mode.Near ? (NearText, Palette.Amber) : mode == Mode.Storm ? (StormText, Palette.Bad) : ((string, Color32)?)null;

        /// <param name="mode">What to say.</param>
        /// <param name="clock">Seconds, for the pulse of the storm.</param>
        /// <param name="ship">Where the ship is on the art (units from the top-left corner), for the ring of the arrow; <paramref name="toStar"/> the way to the star on the screen (y up).</param>
        public void Show(Mode mode, float clock, Vector2 ship, Vector2 toStar, float ring)
        {
            if (mode != shown || root.Width != shownWidth || root.Big != shownBig) Rebuild(mode);
            pulse.alpha = mode == Mode.Storm ? 0.65f + 0.35f * Mathf.Sin(clock * 7f) : 1f;
            var on = mode == Mode.Storm && toStar.sqrMagnitude > 1e-6f;
            if (arrow.gameObject.activeSelf != on) arrow.gameObject.SetActive(on);
            if (!on) return;
            var dir = toStar.normalized;
            var angle = Mathf.Atan2(dir.x, -dir.y) * Mathf.Rad2Deg;   // the chevron points down: turned this far it points along dir
            for (int i = 0; i < 2; i++)
            {
                var r = ring + i * 9f;
                chevrons[i].rectTransform.anchoredPosition = new Vector2(ship.x + dir.x * r, -(ship.y - dir.y * r));
                chevrons[i].rectTransform.localEulerAngles = new Vector3(0f, 0f, angle);
                var c = (Color)Palette.Bad; c.a = i == 0 ? 1f : 0.55f; chevrons[i].color = c;
            }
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
