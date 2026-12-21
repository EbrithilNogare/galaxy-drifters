using UnityEngine;
using UnityEngine.UI;

namespace GD.UI
{
    /// <summary>A list that scrolls (wheel, drag) and keeps its content on whole units while it moves.
    /// Make it with <see cref="Make"/>; put the rows in <see cref="Content"/>, positioned from its top-left corner, and set <see cref="SetContentHeight"/> (or <see cref="FitContent"/>).</summary>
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

        public void SetContentHeight(int h) => Content.sizeDelta = new Vector2(Content.sizeDelta.x, h);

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
        }
    }
}
