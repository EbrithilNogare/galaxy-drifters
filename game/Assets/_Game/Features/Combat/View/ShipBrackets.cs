using GD.Core.View;
using GD.UI;
using UnityEngine;

namespace GD.Features.Combat.View
{
    /// <summary>The four corner brackets round the focused ship, drawn in the world: a world-space canvas that <see cref="ShipMarks"/> puts on the ship every frame, turned to the camera and scaled to one size on the screen
    /// (the brackets' size is the ship's, in the colour of who it is). Drawn on a grid four times finer than the GUI unit, so a ship that comes nearer grows without jumping.</summary>
    public sealed class ShipBrackets
    {
        /// <summary>Sub-units in a GUI unit: the brackets' rects are whole numbers of these.</summary>
        public const int Grid = 4;

        readonly GameObject go;
        readonly RectTransform root;
        readonly UiRects corners;
        readonly MarkLook look;
        int shownSize = -1;
        Color32 shownColor;

        public bool Shown => go.activeSelf;
        public Color32 Color => shownColor;
        public Vector3 Position => go.transform.position;
        /// <summary>The brackets' width in GUI units as drawn now (the tests read it).</summary>
        public float Units => shownSize / (float)Grid;

        public ShipBrackets(Transform parent, MarkLook look)
        {
            this.look = look;
            go = new GameObject("Brackets", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            root = (RectTransform)go.transform;
            corners = Kit.Rect("Corners", root, 0, 0, 0, 0).gameObject.AddComponent<UiRects>();
            corners.raycastTarget = false;
            go.SetActive(false);
        }

        /// <summary>The brackets round a square of <paramref name="units"/> GUI units, at <paramref name="at"/>, one GUI unit being <paramref name="unit"/> world cells.</summary>
        public void Show(Vector3 at, Quaternion facing, float unit, float units, Color32 color)
        {
            if (!go.activeSelf) go.SetActive(true);
            int s = Mathf.Max(Mathf.RoundToInt(units * Grid), 12 * Grid);
            if (s != shownSize || !color.Equals(shownColor))
            {
                shownSize = s; shownColor = color;
                root.sizeDelta = corners.rectTransform.sizeDelta = new Vector2(s, s);
                corners.rectTransform.anchoredPosition = Vector2.zero;
                corners.Clear();
                int arm = Mathf.Min(look.Arm * Grid, s / 3), t = look.Line * Grid;
                corners.Add(0, 0, arm, t, color); corners.Add(0, 0, t, arm, color);
                corners.Add(s - arm, 0, arm, t, color); corners.Add(s - t, 0, t, arm, color);
                corners.Add(0, s - t, arm, t, color); corners.Add(0, s - arm, t, arm, color);
                corners.Add(s - arm, s - t, arm, t, color); corners.Add(s - t, s - arm, t, arm, color);
            }
            go.transform.SetPositionAndRotation(at, facing);
            go.transform.localScale = Vector3.one * (unit / Grid);
        }

        public void Hide() { if (go.activeSelf) go.SetActive(false); }

        public void Destroy() { if (Application.isPlaying) Object.Destroy(go); else Object.DestroyImmediate(go); }
    }
}
