using GD.Core.View;
using GD.UI;
using UnityEngine;

namespace GD.Features.Settings.View
{
    /// <summary>Settings → Graphics → Show FPS: how many pictures a second the game gets, a small number in the bottom left corner, new twice a second. It exists only while it is on.</summary>
    public sealed class FpsCounter : MonoBehaviour
    {
        const float Every = .5f;
        static FpsCounter shown;

        UiText text;
        int frames, said = -1;
        float since;

        /// <summary>What it says now (the tests); null while it is off.</summary>
        public static string Text => shown ? shown.text.Text : null;

        public static void Show(bool on)
        {
            if (on == (bool)shown) return;
            if (!on) { Scrap.Kill(shown.gameObject); shown = null; return; }
            var go = new GameObject("FPS");
            if (Application.isPlaying) DontDestroyOnLoad(go);
            shown = go.AddComponent<FpsCounter>();
            var root = UiRoot.Create("FPS HUD", 8, go.transform);
            var size = root.Big ? 2f : 1.5f;
            shown.text = Kit.Text(Kit.Rect("Corner", root.Art, 6, UiFont.Cap * size + 6, 0, 0, Corner.BottomLeft), "", 0, 0, Palette.Dim, size);
        }

        void Update() => Count(Time.unscaledDeltaTime);

        /// <summary>One frame of <paramref name="dt"/> seconds.</summary>
        public void Count(float dt)
        {
            frames++; since += dt;
            if (since < Every) return;
            var fps = Mathf.RoundToInt(frames / since);
            frames = 0; since = 0f;
            if (fps != said) text.Text = (said = fps) + " FPS";
        }
    }
}
