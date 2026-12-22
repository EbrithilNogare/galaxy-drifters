using GD.Core.Sim;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GD.Core.View
{
    /// <summary>The player's zoom (docs/design/07-ui-controls.md → GUI): the mouse wheel and two fingers pinching change <see cref="GameCamera.Zoom"/> between the limits of
    /// data/camera.json: the wheel's notches glide there (<see cref="ZoomWheel"/>), the pinch follows the fingers at once. Nothing happens over the GUI (an open screen covers the whole view). While two fingers are down <see cref="Pinching"/> is true and the
    /// pointer sends the ship nowhere.</summary>
    public sealed class CameraZoom : MonoBehaviour
    {
        readonly ZoomWheel wheel = new ZoomWheel();
        GameCamera cam;
        float want = 1f, applied = 1f, lastSpread;

        public bool Pinching { get; private set; }

        void Awake() => cam = GetComponent<GameCamera>();

        void Update()
        {
            if (!Mathf.Approximately(cam.Zoom, applied)) want = applied = cam.Zoom;   // set from outside (a test, a screen)
            var tuning = cam.Tuning;
            if (tuning == null) return;
            var seconds = Time.unscaledDeltaTime;
            var mouse = Mouse.current;
            var dy = mouse == null ? 0f : mouse.scroll.ReadValue().y;
            if (dy != 0f && GuiHits.Over(mouse.position.ReadValue())) dy = 0f;
            var notches = wheel.Take(dy, seconds, tuning);   // every frame: the budget refills
            if (notches != 0f) want = ZoomWheel.Step(want, notches, cam.ZoomMin, cam.ZoomMax, tuning);
            Pinch();
            want = Mathf.Clamp(want, cam.ZoomMin, cam.ZoomMax);   // the range follows the flown ship
            if (cam.Zoom != want) applied = cam.SetZoom(ZoomWheel.Glide(cam.Zoom, want, seconds, tuning));
        }

        void Pinch()
        {
            var spread = FingerSpread(out var over);
            Pinching = spread >= 0f;
            if (!Pinching || over) { lastSpread = 0f; return; }
            if (lastSpread > 1f && spread > 1f)
                want = applied = cam.SetZoom(want * lastSpread / spread);   // fingers apart = closer, one to one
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
