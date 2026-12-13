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

        /// <summary>Makes the content as high as what is in it reaches down (at least the viewport): a list built without counting its height scrolls when it is longer.</summary>
        public void FitContent()
        {
            var low = 0f;
            foreach (RectTransform child in Content)
            {
                if (!child.gameObject.activeSelf) continue;
                child.GetWorldCorners(Corners);
                low = Mathf.Min(low, Content.InverseTransformPoint(Corners[0]).y);
            }
            SetContentHeight(Mathf.Max((int)Viewport.rect.height, Mathf.CeilToInt(-low) + 4));
        }

        void LateUpdate()
        {
            var p = Content.anchoredPosition;
            var r = new Vector2(Mathf.Round(p.x), Mathf.Round(p.y));
            if (r != p) Content.anchoredPosition = r;
        }
    }
}
