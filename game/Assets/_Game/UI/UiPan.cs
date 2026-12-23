using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace GD.UI
{
    /// <summary>A big canvas seen through a window that the player drags (docs/design-system.md → Parts): one pointer (mouse or a finger) moves it, the wheel zooms it round the pointer and two fingers round the point between them, between
    /// <see cref="MinZoom"/> and <see cref="MaxZoom"/>. What is on the canvas keeps its place on it at every screen size: only the view moves. The canvas never leaves the window: at least half of the window stays on it.
    /// A press that did not move still reaches what was pressed (a drag past the event system's threshold is no press). Make it with <see cref="Make"/>; put things in <see cref="Canvas"/>, in units from its top-left corner.</summary>
    public sealed class UiPan : MonoBehaviour, IDragHandler, IScrollHandler, IPointerDownHandler
    {
        public RectTransform Window { get; private set; }
        public RectTransform Canvas { get; private set; }
        public float MinZoom = .5f, MaxZoom = 2.5f;

        /// <summary>The view moved or zoomed: the offset of the canvas's top-left corner in the window and the zoom (the owner keeps them, to show the same view when it is made again).</summary>
        public event Action<Vector2, float> Moved;

        float lastSpread;

        public float Zoom => Canvas.localScale.x;
        public Vector2 Offset => new Vector2(Canvas.anchoredPosition.x, -Canvas.anchoredPosition.y);

        /// <summary>How many units further than usual the canvas may go, for a screen with limits of its own.</summary>
        public float Slack;

        /// <summary>A window x, y, w × h in <paramref name="parent"/> over a canvas cw × ch.</summary>
        public static UiPan Make(Transform parent, float x, float y, float w, float h, float cw, float ch)
        {
            var window = Kit.Rect("Pan", parent, x, y, w, h);
            window.gameObject.AddComponent<RectMask2D>();
            window.gameObject.AddComponent<Image>().color = Color.clear;   // a drag on the empty canvas moves it
            var canvas = Kit.Rect("Canvas", window, 0, 0, cw, ch);
            var pan = window.gameObject.AddComponent<UiPan>();
            pan.Window = window; pan.Canvas = canvas;
            return pan;
        }

        /// <summary>Puts the view: the canvas's point (cx, cy) in the middle of the window, at that zoom (kept inside the limits and the window).</summary>
        public void Center(float cx, float cy, float zoom)
        {
            zoom = Mathf.Clamp(zoom, MinZoom, MaxZoom);
            Canvas.localScale = new Vector3(zoom, zoom, 1f);
            Place(new Vector2(Window.sizeDelta.x / 2f - cx * zoom, Window.sizeDelta.y / 2f - cy * zoom));
        }

        /// <summary>Puts the canvas's top-left corner at <paramref name="offset"/> in the window, at that zoom (the view kept from before).</summary>
        public void Show(Vector2 offset, float zoom)
        {
            zoom = Mathf.Clamp(zoom, MinZoom, MaxZoom);
            Canvas.localScale = new Vector3(zoom, zoom, 1f);
            Place(offset);
        }

        public void OnPointerDown(PointerEventData e) => lastSpread = 0f;

        public void OnDrag(PointerEventData e)
        {
            var spread = FingerSpread(out var middle);
            if (spread < 0f) { lastSpread = 0f; Place(Offset + Units(e.delta)); return; }
            if (lastSpread > 1f && spread > 1f) ZoomAt(middle, spread / lastSpread);   // fingers apart = closer, round the point between them
            lastSpread = spread;
        }

        public void OnScroll(PointerEventData e) => ZoomAt(e.position, Mathf.Exp(Mathf.Clamp(e.scrollDelta.y, -6f, 6f) * 0.06f));

        /// <summary>Screen pixels as units of the window (y down).</summary>
        Vector2 Units(Vector2 pixels)
        {
            var k = Window.lossyScale.x;
            return k > 0f ? new Vector2(pixels.x / k, -pixels.y / k) : Vector2.zero;
        }

        /// <summary>Zooms by <paramref name="factor"/> keeping the canvas point under the pointer where it is.</summary>
        public void ZoomAt(Vector2 screen, float factor)
        {
            var cam = GetComponentInParent<Canvas>()?.worldCamera;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(Window, screen, cam, out var local);
            var at = new Vector2(local.x + Window.pivot.x * Window.sizeDelta.x, -(local.y - (1f - Window.pivot.y) * Window.sizeDelta.y));   // units from the window's top-left, y down
            var before = Zoom;
            var after = Mathf.Clamp(before * factor, MinZoom, MaxZoom);
            if (Mathf.Approximately(before, after)) return;
            var point = (at - Offset) / before;   // the canvas point under the pointer
            Canvas.localScale = new Vector3(after, after, 1f);
            Place(at - point * after);
        }

        /// <summary>Moves the canvas, then keeps at least half of the window on it.</summary>
        void Place(Vector2 offset)
        {
            float w = Window.sizeDelta.x, h = Window.sizeDelta.y, cw = Canvas.sizeDelta.x * Zoom, ch = Canvas.sizeDelta.y * Zoom;
            offset.x = Mathf.Clamp(offset.x, Mathf.Min(w / 2f - cw, 0f) - Slack, Mathf.Max(w / 2f, w - cw) + Slack);
            offset.y = Mathf.Clamp(offset.y, Mathf.Min(h / 2f - ch, 0f) - Slack, Mathf.Max(h / 2f, h - ch) + Slack);
            offset = new Vector2(Mathf.Round(offset.x), Mathf.Round(offset.y));   // whole units: lines and text stay sharp
            Canvas.anchoredPosition = new Vector2(offset.x, -offset.y);
            Moved?.Invoke(offset, Zoom);
        }

        /// <summary>A finger is on the screen: a pinch may go on.</summary>
        public static bool Held { get { if (Touchscreen.current is { } screen) foreach (var t in screen.touches) if (t.isInProgress) return true; return false; } }

        /// <summary>Pixels between the first two fingers on the screen and the point half way between them, or -1 when fewer than two touch it.</summary>
        static float FingerSpread(out Vector2 middle)
        {
            middle = default;
            var screen = Touchscreen.current;
            if (screen == null) return -1f;
            Vector2 a = default, b = default;
            var found = 0;
            foreach (var t in screen.touches)
            {
                if (!t.isInProgress) continue;
                if (found == 0) a = t.position.ReadValue(); else b = t.position.ReadValue();
                if (++found == 2) { middle = (a + b) / 2f; return Vector2.Distance(a, b); }
            }
            return -1f;
        }
    }
}
