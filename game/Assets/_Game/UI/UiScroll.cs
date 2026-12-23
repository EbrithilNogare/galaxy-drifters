using UnityEngine;
using UnityEngine.UI;

namespace GD.UI
{
    /// <summary>A list that scrolls (wheel, drag) and keeps its content on whole units while it moves.
    /// Make it with <see cref="Make"/>; put the rows in <see cref="Content"/>, positioned from its top-left corner, and set <see cref="SetContentHeight"/> (or <see cref="FitContent"/>).
    /// A list longer than its viewport shows a thin scroll bar just right of the viewport, in the parent's padding, so it covers nothing (docs/design/07-ui-controls.md).</summary>
    [DefaultExecutionOrder(1000)]   // after the ScrollRect has moved the content this frame
    public sealed class UiScroll : MonoBehaviour
    {
        public RectTransform Viewport { get; private set; }
        public RectTransform Content { get; private set; }

        public static UiScroll Make(Transform parent, int x, int y, int w, int h)
        {
            var viewport = Kit.Rect("Viewport", parent, x, y, w, h);
            viewport.gameObject.AddComponent<RectMask2D>();
            viewport.gameObject.AddComponent<Image>().color = Color.clear;   // lets a drag on the gaps scroll
            var content = Kit.Rect("Content", viewport, 0, 0, w, 0);
            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport; scroll.content = content;
            scroll.horizontal = false; scroll.scrollSensitivity = 16; scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.inertia = false;   // a sliding list would stop between two art pixels
            var ui = viewport.gameObject.AddComponent<UiScroll>();
            ui.Viewport = viewport; ui.Content = content;
            return ui;
        }

        public void SetContentHeight(int h)
        {
            Content.sizeDelta = new Vector2(Content.sizeDelta.x, h);
            Draw();
        }

        const int BarGap = 1, BarWide = 2, ShortestThumb = 12;   // 3 units in all: the narrowest padding a list has round it (the level window) is 4, the last one its border
        RectTransform track, thumb;

        /// <summary>The scroll bar's track and thumb, or null while the list has never been longer than its viewport.</summary>
        public RectTransform Track => track;
        public RectTransform Thumb => thumb;

        /// <summary>Shows the bar where the list is now (<see cref="LateUpdate"/> calls it; pictures and tests of edit mode, where no LateUpdate runs, call it after they move the content).</summary>
        public void Draw()
        {
            float view = Viewport.rect.height, whole = Content.sizeDelta.y;
            var shows = view > 0 && whole > view + .5f;
            if (!shows) { if (track) track.gameObject.SetActive(false); return; }
            if (!track) MakeBar();
            track.gameObject.SetActive(true);
            float len = Mathf.Min(view, Mathf.Max(ShortestThumb, Mathf.Round(view * view / whole)));
            var at = Mathf.Round(Mathf.Clamp01(Content.anchoredPosition.y / (whole - view)) * (view - len));
            Set(track, new Vector2(BarWide, view), track.anchoredPosition);
            Set(thumb, new Vector2(BarWide, len), new Vector2(0, -at));
        }

        static void Set(RectTransform r, Vector2 size, Vector2 at)
        {
            if (r.sizeDelta != size) r.sizeDelta = size;
            if (r.anchoredPosition != at) r.anchoredPosition = at;
        }

        void MakeBar()
        {
            track = Part("Scroll bar", Viewport, -(BarGap + BarWide), .16f, Corner.TopRight);
            thumb = Part("Grip", track, 0, .75f, Corner.TopLeft);
        }

        static RectTransform Part(string name, Transform parent, float x, float alpha, Corner corner)
        {
            var image = Kit.Rect(name, parent, x, 0, BarWide, 0, corner).gameObject.AddComponent<Image>();
            image.color = Palette.A(Palette.Holo, alpha); image.raycastTarget = false;
            image.maskable = false;   // it stands outside the viewport, whose mask would cut it away
            image.RecalculateClipping();   // it joined the mask when it was added
            return image.rectTransform;
        }

        static readonly Vector3[] Corners = new Vector3[4];

        /// <summary>Makes the content as high as what is in it reaches down (at least the viewport): a list built without counting its height scrolls when it is longer, and only then (with a little room under
        /// its end). A line of text counts down to its letters, not to its rect, which reaches a whole capital below the baseline: a page whose last line sits on its bottom edge does not scroll.</summary>
        public void FitContent() => FitContent(Reach(Content));

        /// <summary><see cref="FitContent()"/> for a content that reaches <paramref name="need"/> down (<see cref="Reach"/>).</summary>
        public void FitContent(int need)
        {
            var view = (int)Viewport.rect.height;
            SetContentHeight(need > view ? need + 4 : view);
        }

        /// <summary>How far down from its top what is in a rect (with a top-left pivot) reaches, in whole units.</summary>
        public static int Reach(RectTransform rect)
        {
            var low = 0f;
            for (var i = 0; i < rect.childCount; i++)   // no foreach: this runs every frame and must not allocate
            {
                if (!(rect.GetChild(i) is RectTransform child) || !child.gameObject.activeSelf) continue;
                child.GetWorldCorners(Corners);
                float bottom = rect.InverseTransformPoint(Corners[0]).y, top = rect.InverseTransformPoint(Corners[1]).y;
                if (child.TryGetComponent<UiText>(out _)) bottom = (top + bottom) / 2f - (top - bottom) * .15f;   // the baseline is the rect's middle; a descender reaches 0.3 capital under it
                low = Mathf.Min(low, bottom);
            }
            return Mathf.CeilToInt(-low - .01f);
        }

        /// <summary>True when the list is longer than its viewport (it scrolls).</summary>
        public bool Scrolls => Content.sizeDelta.y > Viewport.rect.height + .5f;

        void LateUpdate()
        {
            var p = Content.anchoredPosition;
            var r = new Vector2(Mathf.Round(p.x), Mathf.Round(p.y));
            if (r != p) Content.anchoredPosition = r;
            Draw();
        }
    }
}
