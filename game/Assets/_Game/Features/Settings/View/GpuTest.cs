#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace GD.Features.Settings.View
{
    /// <summary>The quick test of the graphics card (the user's pick, 2026-12-30): how many milliseconds a million pixels of a fixed drawing take (TemplateData/gpu-test.js; the page ran it behind the loader).
    /// Only the web build can tell; elsewhere a device starts with the preset of its kind.</summary>
    static class GpuTest
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        public static bool Can => true;

        /// <summary>The result, or -1; <paramref name="again"/>: test now instead of taking the number the browser kept.</summary>
        public static float Run(bool again) => GD_GpuTest(again ? 1 : 0);

        [DllImport("__Internal")] static extern float GD_GpuTest(int again);
#else
        public static bool Can => false;
        public static float Run(bool again) => -1f;
#endif
    }
}
