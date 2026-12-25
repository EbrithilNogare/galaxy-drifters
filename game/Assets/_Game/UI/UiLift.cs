using System;
using UnityEngine;

namespace GD.UI
{
    /// <summary>Slides a screen's whole window up while the on-screen keyboard hides the field that is typed in (docs/design/07-ui-controls.md → The keyboard), and back when it goes. It asks for the keyboard only while a field is typed in.</summary>
    public sealed class UiLift : MonoBehaviour
    {
        const float Air = 8f, Speed = 14f;   // art pixels kept free round the field; how fast it gets there

        Func<RectTransform> typing;
        RectTransform window, below;
        Vector2 home;
        float lift;
        readonly Vector3[] corners = new Vector3[4];

        /// <summary>On <paramref name="screen"/> (the inside of a window): <paramref name="typing"/> gives the field that has the keyboard, or null; <paramref name="below"/> is what should stay in sight under it when there is room (the form's button), or null.</summary>
        public static void On(RectTransform screen, Func<RectTransform> typing, RectTransform below = null)
        {
            var self = screen.TryGetComponent<UiLift>(out var had) ? had : screen.gameObject.AddComponent<UiLift>();
            self.typing = typing; self.below = below;
        }

        /// <summary>How far up, in pixels from the bottom: until <paramref name="bottom"/> (of the last thing to see) is above the keyboard, but never so far that the top of the field leaves the screen.</summary>
        public static float Needed(float covered, float screenHigh, float fieldTop, float bottom, float air) =>
            covered <= 0f ? 0f : Mathf.Clamp(covered + air - bottom, 0f, Mathf.Max(0f, screenHigh - air - fieldTop));

        void LateUpdate()
        {
            if (!window && !Find()) return;
            var field = typing?.Invoke();
            var unit = window.parent.lossyScale.y;   // pixels in one of the window's units
            var want = 0f;
            if (field)
            {
                field.GetWorldCorners(corners);
                float top = corners[1].y - lift * unit, bottom = corners[0].y - lift * unit;   // where they are when nothing is lifted
                if (below) { below.GetWorldCorners(corners); bottom = Mathf.Min(bottom, corners[0].y - lift * unit); }
                want = Needed(UiKeyboard.Covered() * Screen.height, Screen.height, top, bottom, Air * unit) / unit;
            }
            if (want == lift) return;
            if (lift == 0f) home = window.anchoredPosition;
            lift = Mathf.Abs(want - lift) < .5f ? want : Mathf.Lerp(lift, want, 1f - Mathf.Exp(-Speed * Time.unscaledDeltaTime));
            window.anchoredPosition = home + new Vector2(0f, lift);
        }

        /// <summary>The window: what stands right on the canvas's art and holds this screen.</summary>
        bool Find()
        {
            var root = GetComponentInParent<UiRoot>();
            if (!root) return false;
            var at = transform;
            while (at.parent && at.parent != root.Art) at = at.parent;
            window = at.parent ? (RectTransform)at : null;
            return window;
        }

        void OnDisable()
        {
            if (window && lift != 0f) window.anchoredPosition = home;
            lift = 0f;
        }
    }
}
