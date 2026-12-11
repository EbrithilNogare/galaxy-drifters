using UnityEngine;
using UnityEngine.InputSystem;

namespace GD.Core.View
{
    /// <summary>The player's zoom (docs/design/07-ui-controls.md → GUI): the mouse wheel and two fingers pinching change <see cref="GameCamera.Zoom"/> between the limits of
    /// data/camera.json, a little smoothed. Nothing happens over the GUI (an open screen covers the whole view). While two fingers are down <see cref="Pinching"/> is true and the
    /// pointer sends the ship nowhere.</summary>
    public sealed class CameraZoom : MonoBehaviour
    {
        /// <summary>The wheel's units per notch on a mouse (Windows reports 120; the smaller steps of a trackpad count as a quarter notch at least).</summary>
        const float Notch = 120f;
        const float Smooth = 14f;

        GameCamera cam;
        float want = 1f, applied = 1f, lastSpread;

        public bool Pinching { get; private set; }

        void Awake() => cam = GetComponent<GameCamera>();

        void Update()
        {
            if (!Mathf.Approximately(cam.Zoom, applied)) want = applied = cam.Zoom;   // set from outside (a test, a screen)
            var mouse = Mouse.current;
            if (mouse != null)
            {
                var dy = mouse.scroll.ReadValue().y;
                if (dy != 0f && !GuiHits.Over(mouse.position.ReadValue()))
                    want = Mathf.Clamp(want * Mathf.Exp(-Mathf.Sign(dy) * Mathf.Clamp(Mathf.Abs(dy) / Notch, 0.25f, 3f) * cam.WheelStep), cam.ZoomMin, cam.ZoomMax);
            }
            Pinch();
            if (Mathf.Abs(cam.Zoom - want) > 1e-4f) applied = cam.SetZoom(Mathf.Lerp(cam.Zoom, want, 1f - Mathf.Exp(-Smooth * Time.unscaledDeltaTime)));
        }

        void Pinch()
        {
            var spread = FingerSpread(out var over);
            Pinching = spread >= 0f;
            if (!Pinching || over) { lastSpread = 0f; return; }
            if (lastSpread > 1f && spread > 1f) want = Mathf.Clamp(want * lastSpread / spread, cam.ZoomMin, cam.ZoomMax);   // fingers apart = closer
            lastSpread = spread;
        }

        /// <summary>Pixels between the first two fingers on the screen, or -1 when fewer than two touch it; over = one of them is on the GUI.</summary>
        static float FingerSpread(out bool over)
        {
            over = false;
            var screen = Touchscreen.current;
            if (screen == null) return -1f;
            Vector2 a = default, b = default;
            var found = 0;
            foreach (var t in screen.touches)
            {
                if (!t.isInProgress) continue;
                if (found == 0) a = t.position.ReadValue(); else b = t.position.ReadValue();
                if (++found == 2) { over = GuiHits.Over(a) || GuiHits.Over(b); return Vector2.Distance(a, b); }
            }
            return -1f;
        }
    }
}
