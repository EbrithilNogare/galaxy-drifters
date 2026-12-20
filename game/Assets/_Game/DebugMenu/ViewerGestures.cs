using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace GD.DebugMenu
{
    /// <summary>Turns pointer events into "turn by this many pixels" and "zoom by this factor": one pointer (mouse or one finger) drags,
    /// two fingers pinch, the wheel zooms. Goes on a transparent full-screen image behind the viewer's list. The number of fingers is
    /// read from the touchscreen, so a finger whose "up" never came cannot leave the viewer stuck in pinch mode.</summary>
    public sealed class ViewerGestures : MonoBehaviour, IDragHandler, IScrollHandler, IPointerDownHandler
    {
        public Action<Vector2> Turn;
        public Action<float> Zoom;   // 0.9 = a little closer, 1.1 = a little further
        public Action<Vector2> Pressed;   // where a press began (screen pixels): the Materials page picks the object under it

        float lastSpread;            // distance between the two fingers at the last drag event; 0 = not pinching

        public void OnPointerDown(PointerEventData e) { lastSpread = 0f; Pressed?.Invoke(e.position); }

        public void OnDrag(PointerEventData e)
        {
            var spread = FingerSpread();
            if (spread < 0f) { lastSpread = 0f; Turn?.Invoke(e.delta); return; }
            if (lastSpread > 1f && spread > 1f) Zoom?.Invoke(lastSpread / spread); // fingers apart = closer
            lastSpread = spread;
        }

        public void OnScroll(PointerEventData e) => Zoom?.Invoke(Mathf.Exp(-Mathf.Clamp(e.scrollDelta.y, -6f, 6f) * 0.03f));

        /// <summary>Pixels between the first two fingers on the screen, or -1 when fewer than two touch it.</summary>
        static float FingerSpread()
        {
            var screen = Touchscreen.current;
            if (screen == null) return -1f;
            Vector2 a = default, b = default;
            var found = 0;
            foreach (var t in screen.touches)
            {
                if (!t.isInProgress) continue;
                if (found == 0) a = t.position.ReadValue(); else b = t.position.ReadValue();
                if (++found == 2) return Vector2.Distance(a, b);
            }
            return -1f;
        }
    }
}
