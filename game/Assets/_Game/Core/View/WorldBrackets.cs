using GD.UI;
using UnityEngine;

namespace GD.Core.View
{
    /// <summary>Four corner brackets round a thing in the world (a ship, an ore rock), drawn in the 3D scene: a world-space canvas that the feature puts on the thing every frame (<see cref="ShipLabels.Front"/>, <see cref="ShipLabels.Unit"/>),
    /// turned to the camera and scaled to one size on the screen. The engine moves it with the camera like any model, so it never snaps to pixels and never flickers against what it marks.
    /// Drawn on a grid four times finer than the GUI unit, so a thing that comes nearer grows without jumping. The one class for every bracket: Combat's on a ship (its colour), Mining's on a rock.</summary>
    public sealed class WorldBrackets
    {
        /// <summary>Sub-units in a GUI unit: the brackets' rects are whole numbers of these.</summary>
        public const int Grid = 4;

        readonly GameObject go;
        readonly RectTransform root;
        readonly UiRects corners;
        int shownSize = -1, shownArm = -1, shownLine = -1;
        Color32 shownColor;

        public bool Shown => go.activeSelf;
        public Color32 Color => shownColor;
        public Vector3 Position => go.transform.position;
        public Transform Transform => go.transform;
        /// <summary>The brackets' width in GUI units as drawn now (the tests read it).</summary>
        public float Units => shownSize / (float)Grid;

        public WorldBrackets(Transform parent, string name = "Brackets")
        {
            go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            root = (RectTransform)go.transform;
            corners = Kit.Rect("Corners", root, 0, 0, 0, 0).gameObject.AddComponent<UiRects>();
            corners.raycastTarget = false;
            go.SetActive(false);
        }

        /// <summary>The brackets round a square of <paramref name="units"/> GUI units, at <paramref name="at"/>, one GUI unit being <paramref name="unit"/> world cells; each corner's arm and line are <paramref name="arm"/> and <paramref name="line"/> GUI units.</summary>
        public void Show(Vector3 at, Quaternion facing, float unit, float units, Color32 color, float arm, float line)
        {
            if (!go.activeSelf) go.SetActive(true);
            int s = Mathf.Max(Mathf.RoundToInt(units * Grid), 1), a = Mathf.Clamp(Mathf.RoundToInt(arm * Grid), 1, s / 2), t = Mathf.Max(1, Mathf.RoundToInt(line * Grid));
            if (s != shownSize || a != shownArm || t != shownLine || !color.Equals(shownColor))
            {
                shownSize = s; shownArm = a; shownLine = t; shownColor = color;
                root.sizeDelta = corners.rectTransform.sizeDelta = new Vector2(s, s);
                corners.rectTransform.anchoredPosition = Vector2.zero;
                corners.Clear();
                corners.Add(0, 0, a, t, color); corners.Add(0, 0, t, a, color);
                corners.Add(s - a, 0, a, t, color); corners.Add(s - t, 0, t, a, color);
                corners.Add(0, s - t, a, t, color); corners.Add(0, s - a, t, a, color);
                corners.Add(s - a, s - t, a, t, color); corners.Add(s - t, s - a, t, a, color);
            }
            go.transform.SetPositionAndRotation(at, facing);
            go.transform.localScale = Vector3.one * (unit / Grid);
        }

        public void Hide() { if (go.activeSelf) go.SetActive(false); }

        public void Destroy() { if (Application.isPlaying) Object.Destroy(go); else Object.DestroyImmediate(go); }
    }
}
