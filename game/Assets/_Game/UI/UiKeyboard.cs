using UnityEngine;

namespace GD.UI
{
    /// <summary>A phone's on-screen keyboard: <see cref="Covered"/> says how much of the screen it hides (Plugins/Android/UiKeyboard.java, Plugins/WebGL/UiKeyboard.jslib). None on a desktop and in the editor.</summary>
    public static class UiKeyboard
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        static readonly AndroidJavaClass Java = new AndroidJavaClass("gd.UiKeyboard");
#elif UNITY_WEBGL && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")] static extern float GD_KeyboardCovered();
#endif

        /// <summary>The share of the screen's height, 0 to 1, from the bottom.</summary>
        public static float Covered()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            return Java.CallStatic<float>("covered");
#elif UNITY_WEBGL && !UNITY_EDITOR
            return GD_KeyboardCovered();
#else
            return 0f;
#endif
        }
    }
}
