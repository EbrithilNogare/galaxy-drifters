using GD.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GD.Features.Settings.View
{
    /// <summary>A new UI scale is tried, not yet kept: the whole GUI takes it at once and a question asks whether to keep it. No answer for some seconds, or Escape, brings the old size back, so nobody is stuck with a GUI too small to
    /// press. The question itself is always drawn at 100%.</summary>
    public sealed class KeepSize : MonoBehaviour
    {
        const int Order = 70;   // over the menu screens and every pop-up
        static KeepSize open;

        UiRoot root;
        UiText left;
        int before;
        float until;

        /// <summary>The question on the screen, or null.</summary>
        public static KeepSize Open => open;
        public UiRoot Root => root;

        /// <summary>Draws the GUI at that percent and asks; the same percent as now asks nothing.</summary>
        public static void Try(int percent, float seconds)
        {
            if (percent == UiScale.Percent) return;
            var before = open ? open.before : UiScale.Percent;   // a second try before the first answer: the old size is still the one kept
            if (open) open.Gone();
            UiScale.Percent = percent;
            if (percent == before) return;
            open = new GameObject("Keep this size").AddComponent<KeepSize>();
            open.before = before; open.until = Time.unscaledTime + seconds;
            open.root = UiRoot.Create("Keep this size", Order, open.transform);
            open.root.Fixed = true;
            open.root.Resized += open.Build;
            open.Build();
        }

        void Build()
        {
            foreach (var part in new[] { root.Full, root.Art })
                for (var i = part.childCount - 1; i >= 0; i--) { var go = part.GetChild(i).gameObject; go.SetActive(false); if (Application.isPlaying) Destroy(go); else DestroyImmediate(go); }
            var big = root.Big;
            const float z = 2f;
            int R(float v) => Mathf.RoundToInt(v * z);
            int w = R(190), h = R(80), kh = R(28), kw = R(82), pad = R(9);
            Kit.Dim(root.Full, .45f).raycastTarget = true;   // nothing else takes a press until it is answered
            var card = Kit.Notch(root.Art, (root.Width - w) / 2, (root.Height - h) / 2, w, h, Frames.NotchSmall, FrameStyle.Screen);
            Kit.Text(card.transform, "Keep this size?", w / 2f, R(12), Palette.Ink, 1.2f * z, .5f);
            left = Kit.Text(card.transform, "", w / 2f, R(27), Palette.Dim, .8f * z, .5f);
            Kit.Button(card.transform, pad, h - kh - pad, kw, kh, "Go back", Back, z);
            Kit.Button(card.transform, w - pad - kw, h - kh - pad, kw, kh, "Keep", Keep, z).SetOn(true);
            Count(Time.unscaledTime);
        }

        /// <summary>The countdown at that time (<see cref="Time.unscaledTime"/>); at its end the old size is back (the tests call it).</summary>
        public void Count(float now)
        {
            if (now >= until) { Back(); return; }
            left.Text = $"Back to {before}% in {Mathf.CeilToInt(until - now)}";
        }

        void Update()
        {
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) Back();
            else Count(Time.unscaledTime);
        }

        public void Keep() { GraphicsPrefs.KeepGui(); Gone(); }

        public void Back() { Gone(); UiScale.Percent = before; }

        void Gone()
        {
            if (open == this) open = null;
            gameObject.SetActive(false);
            if (Application.isPlaying) Destroy(gameObject); else DestroyImmediate(gameObject);
        }
    }
}
