using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GD.UI
{
    /// <summary>A list that scrolls (wheel, drag) and keeps its content on whole units while it moves.
    /// Make it with <see cref="Make"/>; put the rows in <see cref="Content"/>, positioned from its top-left corner, and set <see cref="SetContentHeight"/> (or <see cref="FitContent"/>).
    /// <see cref="Row"/> is the same sideways, for a row of cards, with <see cref="SetContentWidth"/>.
    /// A list longer than its viewport shows a thin scroll bar just right of the viewport (a row: just under it), in the parent's padding, so it covers nothing (docs/design/07-ui-controls.md).</summary>
    [DefaultExecutionOrder(1000)]   // after the ScrollRect has moved the content this frame
    public sealed class UiScroll : MonoBehaviour, IBeginDragHandler, IEndDragHandler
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

        bool sideways;

        /// <summary>True while a finger or the mouse drags the list: who would make its screen again waits, or it stops under the finger.</summary>
        public bool Held { get; private set; }
        public void OnBeginDrag(PointerEventData e) => Held = true;
        public void OnEndDrag(PointerEventData e) => Held = false;
        void OnDisable() => Held = false;

        /// <summary>A row that slides sideways.</summary>
        public static UiScroll Row(Transform parent, int x, int y, int w, int h)
        {
            var ui = Make(parent, x, y, w, h);
            var scroll = ui.Viewport.GetComponent<ScrollRect>();
            scroll.horizontal = true; scroll.vertical = false;
            scroll.scrollSensitivity = -scroll.scrollSensitivity;   // the wheel turned down goes on to the later cards: Unity takes its up and down for a row the other way round
            ui.Content.sizeDelta = new Vector2(w, h);
            ui.sideways = true;
            return ui;
        }

        /// <summary>How far a row has slid.</summary>
        public float Slid => -Content.anchoredPosition.x;

        /// <summary>The width of a row's content, and how far it is slid (kept inside the row).</summary>
        public void SetContentWidth(int w, float slid)
        {
            Content.sizeDelta = new Vector2(w, Content.sizeDelta.y);
            Content.anchoredPosition = new Vector2(-Mathf.Round(Mathf.Clamp(slid, 0f, Mathf.Max(0f, w - Viewport.rect.width))), 0f);
            Draw();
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
            float view = sideways ? Viewport.rect.width : Viewport.rect.height, whole = sideways ? Content.sizeDelta.x : Content.sizeDelta.y;
            var shows = view > 0 && whole > view + .5f;
            if (!shows) { if (track) track.gameObject.SetActive(false); return; }
            if (!track) MakeBar();
            track.gameObject.SetActive(true);
            float len = Mathf.Min(view, Mathf.Max(ShortestThumb, Mathf.Round(view * view / whole)));
            var at = Mathf.Round(Mathf.Clamp01((sideways ? Slid : Content.anchoredPosition.y) / (whole - view)) * (view - len));
            Set(track, sideways ? new Vector2(view, BarWide) : new Vector2(BarWide, view), track.anchoredPosition);
            Set(thumb, sideways ? new Vector2(len, BarWide) : new Vector2(BarWide, len), sideways ? new Vector2(at, 0) : new Vector2(0, -at));
        }

        static void Set(RectTransform r, Vector2 size, Vector2 at)
        {
            if (r.sizeDelta != size) r.sizeDelta = size;
            if (r.anchoredPosition != at) r.anchoredPosition = at;
        }

        void MakeBar()
        {
            const int Out = -(BarGap + BarWide);
            track = Part("Scroll bar", Viewport, sideways ? 0 : Out, sideways ? Out : 0, .16f, sideways ? Corner.BottomLeft : Corner.TopRight);
            thumb = Part("Grip", track, 0, 0, .75f, Corner.TopLeft);
        }

        static RectTransform Part(string name, Transform parent, float x, float y, float alpha, Corner corner)
        {
            var image = Kit.Rect(name, parent, x, y, BarWide, 0, corner).gameObject.AddComponent<Image>();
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
        public bool Scrolls => sideways ? Content.sizeDelta.x > Viewport.rect.width + .5f : Content.sizeDelta.y > Viewport.rect.height + .5f;

        void LateUpdate()
        {
            var p = Content.anchoredPosition;
            var r = new Vector2(Mathf.Round(p.x), Mathf.Round(p.y));
            if (r != p) Content.anchoredPosition = r;
            Draw();
        }
    }
}
