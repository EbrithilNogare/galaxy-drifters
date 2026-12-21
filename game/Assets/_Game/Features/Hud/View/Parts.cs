using GD.UI;
using UnityEngine;
using UnityEngine.UI;

namespace GD.Features.Hud.View
{
    /// <summary>Small helpers the HUD's panels share.</summary>
    static class Parts
    {
        /// <summary>An invisible rect that catches presses, so a tap on that part of the GUI never reaches the world (the ship does not fly there).</summary>
        public static Image Catcher(Transform parent, int x, int y, int w, int h)
        {
            var img = Kit.Rect("Catcher", parent, x, y, w, h).gameObject.AddComponent<Image>();
            img.color = Color.clear;
            img.canvasRenderer.cullTransparentMesh = false;
            return img;
        }

        public static void Clear(Transform parent)
        {
            for (var i = parent.childCount - 1; i >= 0; i--)
            {
                var child = parent.GetChild(i).gameObject;
                if (Application.isPlaying) Object.Destroy(child); else Object.DestroyImmediate(child);
            }
        }
    }
}
