using System.Collections.Generic;
using GD.Features.Mining.Sim;
using GD.UI;
using UnityEngine;

namespace GD.Features.Mining.View
{
    /// <summary>The mark on a rock the ship is flying to (docs/design/07-ui-controls.md → Mining): four orange L-shaped corners round the rock on the screen, nothing else. They close in with a short snap when the
    /// rock becomes the target, stay while it is, and are gone when it is picked up (<see cref="MiningView"/> asks for exactly the rocks that are in the ship's queue). A rock waiting in the queue gets dimmer corners.
    /// Screen-aligned, sized to the rock on the screen, whole art pixels, drawn by the GUI canvas (own canvas, so removing the feature removes it). Colours, sizes and timings: data/mining.json.</summary>
    public sealed class Brackets
    {
        sealed class Mark
        {
            public RectTransform Rect;
            public UiRects Rects;
            public int Id = -1;
            public float Since;
            public int Half = -1;
            public Color32 Color;
            public bool Used;
        }

        readonly UiRoot root;
        readonly MiningTuning tuning;
        readonly Color bright;
        readonly List<Mark> marks = new List<Mark>();
        int shown;

        Brackets(UiRoot root, MiningTuning tuning)
        {
            this.root = root; this.tuning = tuning;
            ColorUtility.TryParseHtmlString(tuning.Bracket, out bright);
        }

        public static Brackets Create(MiningTuning tuning) => new Brackets(UiRoot.Create("Rock marks", 9), tuning);

        /// <summary>How many rocks have corners now.</summary>
        public int Shown => shown;

        /// <summary>What the "HOLD FULL" tag hangs on, or null before it was shown (the tests read it: the whole screen, not the safe area).</summary>
        public Transform TagParent => tag ? tag.transform.parent : null;

        /// <summary>The corners now drawn for rock <paramref name="id"/>, or null.</summary>
        public RectTransform Of(int id)
        {
            foreach (var m in marks) if (m.Used && m.Id == id) return m.Rect;
            return null;
        }

        /// <summary>The marks that were asked for this frame are kept, the others are switched off: call <see cref="Begin"/>, <see cref="Show"/> for each rock, <see cref="End"/>.</summary>
        public void Begin() { foreach (var m in marks) m.Used = false; shown = 0; }

        /// <param name="queued">True for a rock that waits in the queue (dim corners); false for the one the ship flies to now.</param>
        /// <param name="screen">The rock's middle on the screen, real pixels from the bottom left (<c>Camera.WorldToScreenPoint</c>).</param>
        /// <param name="radius">Half the rock's size on the screen in real pixels.</param>
        /// <param name="screenHeight">The height of the picture the camera draws, in real pixels (the screen's, or the picture's in an editor shot).</param>
        /// <param name="now">Seconds on the clock of the animation.</param>
        /// <param name="tint">A colour instead of the orange (a refused rock's red).</param>
        public void Show(int id, Vector2 screen, float radius, int screenHeight, bool queued, float now, Color32? tint = null)
        {
            var mark = Find(id, now);
            mark.Used = true;
            shown++;
            var s = root.Scale;
            var snap = tuning.BracketSnapSeconds <= 0f ? 1f : Mathf.Clamp01((now - mark.Since) / tuning.BracketSnapSeconds);
            var ease = 1f - (1f - snap) * (1f - snap) * (1f - snap);
            var grown = Mathf.Lerp(tuning.BracketSnapFrom, 1f, ease);
            int half = Mathf.Max(4, Mathf.RoundToInt((radius / s + tuning.BracketPad) * grown));
            var k = queued ? tuning.BracketQueued : 1f;   // a dimmer corner is a darker orange, not a see-through one
            var colour = tint ?? new Color32((byte)(bright.r * 255 * k), (byte)(bright.g * 255 * k), (byte)(bright.b * 255 * k), 255);
            if (half != mark.Half || !colour.Equals(mark.Color)) Rebuild(mark, half, colour);
            var ax = Mathf.RoundToInt(screen.x / s) - half;
            var ay = Mathf.RoundToInt((screenHeight - screen.y) / s) - half;
            mark.Rect.anchoredPosition = new Vector2(ax, -ay);
            mark.Rect.gameObject.SetActive(true);
        }

        UiText tag;

        /// <summary>The small "HOLD FULL" under the ship while the hold is full (null: hidden). <paramref name="screen"/> is the ship's middle in real pixels from the bottom left.</summary>
        public void Tag(string text, Vector2 screen, float below, int screenHeight, Color32 colour)
        {
            if (text == null) { if (tag) tag.gameObject.SetActive(false); return; }
            if (!tag) tag = Kit.Text(root.Full, text, 0, 0, colour, 1, 0.5f, TextLook.Rim);
            tag.gameObject.SetActive(true);
            tag.Text = text;
            tag.Color = colour;
            var s = root.Scale;
            tag.MoveTo(Mathf.Round(screen.x / s), Mathf.Round((screenHeight - screen.y + below) / s));
        }

        /// <summary>The tag's text when it shows, else null.</summary>
        public string TagText => tag && tag.gameObject.activeSelf ? tag.Text : null;

        public void End()
        {
            foreach (var m in marks) if (!m.Used) { m.Rect.gameObject.SetActive(false); m.Id = -1; m.Half = -1; }
        }

        Mark Find(int id, float now)
        {
            foreach (var m in marks) if (m.Id == id) return m;
            foreach (var m in marks) if (m.Id < 0) { Claim(m, id, now); return m; }
            var rect = Kit.Rect("Rock marks", root.Full, 0, 0, 8, 8);   // the whole screen, not the safe area: the marks follow rocks
            var rects = rect.gameObject.AddComponent<UiRects>();
            rects.raycastTarget = false;
            var made = new Mark { Rect = rect, Rects = rects };
            marks.Add(made);
            Claim(made, id, now);
            return made;
        }

        static void Claim(Mark m, int id, float now) { m.Id = id; m.Since = now; m.Half = -1; }

        /// <summary>The four corners as eight bars in a box of 2 × <paramref name="half"/>: the arm of each is a share of the side, the bars are as thick as the data says.</summary>
        void Rebuild(Mark m, int half, Color32 c)
        {
            m.Half = half; m.Color = c;
            int side = half * 2, t = tuning.BracketThick, arm = Mathf.Clamp(Mathf.RoundToInt(side * tuning.BracketArm), t + 1, half);
            m.Rect.sizeDelta = new Vector2(side, side);
            m.Rects.Clear();
            m.Rects.Add(0, 0, arm, t, c); m.Rects.Add(0, 0, t, arm, c);                                           // top left
            m.Rects.Add(side - arm, 0, arm, t, c); m.Rects.Add(side - t, 0, t, arm, c);                           // top right
            m.Rects.Add(0, side - t, arm, t, c); m.Rects.Add(0, side - arm, t, arm, c);                           // bottom left
            m.Rects.Add(side - arm, side - t, arm, t, c); m.Rects.Add(side - t, side - arm, t, arm, c);           // bottom right
        }

        /// <summary>Draws the marks through a camera at this size (the editor's pictures: an overlay canvas is not in a camera's picture).</summary>
        public void DrawThrough(Camera camera, int width, int height, bool big)
        {
            root.DrawThrough(camera);
            root.Apply(width, height, big);
        }

        public void Destroy()
        {
            if (root) GD.Core.View.ModelTint.Remove(root.gameObject);
        }
    }
}
