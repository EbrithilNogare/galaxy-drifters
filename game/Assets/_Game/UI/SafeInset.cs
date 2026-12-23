using UnityEngine;

namespace GD.UI
{
    /// <summary>How far the GUI keeps in from each edge of the screen, in real pixels, so no key, bar or text sits under a rounded corner, a notch or the gesture bar
    /// (docs/design/07-ui-controls.md → Landscape only). Only a phone build or a phone's web page has any: <see cref="Now"/> is
    /// the one place that says so. The default value is <see cref="None"/>.</summary>
    public readonly struct SafeInset : System.IEquatable<SafeInset>
    {
        public readonly int Left, Top, Right, Bottom;
        /// <summary>A cut-out reaches into the top left corner (a square as high as <see cref="CornerShare"/> of the screen).</summary>
        public readonly bool CornerCut;
        /// <summary>The HUD's status block and its money strip are about this share of the screen's height high.</summary>
        public const float CornerShare = .3f;

        SafeInset(int left, int top, int right, int bottom, bool cornerCut) { Left = left; Top = top; Right = right; Bottom = bottom; CornerCut = cornerCut; }

        public static SafeInset None => default;
        public bool Equals(SafeInset o) => Left == o.Left && Top == o.Top && Right == o.Right && Bottom == o.Bottom && CornerCut == o.CornerCut;
        public override bool Equals(object o) => o is SafeInset s && Equals(s);
        public override int GetHashCode() => ((Left * 31 + Top) * 31 + Right) * 31 + Bottom;
        public bool IsNone => Left == 0 && Top == 0 && Right == 0 && Bottom == 0;

        /// <summary>The inset for a screen of <paramref name="screenW"/> × <paramref name="screenH"/> whose safe part is <paramref name="safe"/> (<c>Screen.safeArea</c>: real pixels, origin at the bottom left).
        /// A safe area that is empty, or leaves less than half of the screen, is not believed: no inset. <paramref name="cuts"/>: the cut-outs (<c>Screen.cutouts</c>, the same pixels).</summary>
        public static SafeInset Of(int screenW, int screenH, Rect safe, Rect[] cuts = null)
        {
            if (screenW <= 0 || screenH <= 0 || safe.width <= 0f || safe.height <= 0f) return None;
            var left = Mathf.Clamp(Mathf.CeilToInt(safe.xMin), 0, screenW);
            var bottom = Mathf.Clamp(Mathf.CeilToInt(safe.yMin), 0, screenH);
            var right = Mathf.Clamp(screenW - Mathf.FloorToInt(safe.xMax), 0, screenW);
            var top = Mathf.Clamp(screenH - Mathf.FloorToInt(safe.yMax), 0, screenH);
            if (screenW - left - right < screenW / 2 || screenH - top - bottom < screenH / 2) return None;
            var corner = false;
            if (cuts != null) foreach (var c in cuts) corner |= c.width > 0f && c.xMin < screenW / 2f && c.yMax > screenH * (1f - CornerShare);
            return new SafeInset(left, top, right, bottom, corner);
        }

        /// <summary>The inset of the screen now. Desktop and the editor have none; a build for Android or iOS reads <c>Screen.safeArea</c>; the web page reports the browser's own (Plugins/WebGL/SafeArea.jslib).</summary>
        public static SafeInset Now(int screenW, int screenH)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            return Of(screenW, screenH, new Rect(GD_SafeArea(0), GD_SafeArea(3), screenW - GD_SafeArea(0) - GD_SafeArea(2), screenH - GD_SafeArea(1) - GD_SafeArea(3)));
#elif UNITY_ANDROID || UNITY_IOS
            if (Application.isMobilePlatform) return Of(screenW, screenH, Screen.safeArea, Screen.cutouts);
            return None;
#else
            return None;
#endif
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")] static extern int GD_SafeArea(int edge);
#endif
    }
}
