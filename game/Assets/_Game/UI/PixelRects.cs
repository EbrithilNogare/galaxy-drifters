using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace GD.UI
{
    /// <summary>Solid rectangles at whole art pixels, measured from the top-left corner of its rect (hud.js fillRect): one mesh, one draw call.
    /// The bar's cells are drawn with it. Colours are used as given, the Graphic's own colour does not tint them.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class PixelRects : MaskableGraphic
    {
        readonly List<(int x, int y, int w, int h, Color32 c)> rects = new();

        public int Count => rects.Count;
        public System.Collections.Generic.IReadOnlyList<(int x, int y, int w, int h, Color32 c)> Rects => rects;

        public void Clear() { rects.Clear(); SetVerticesDirty(); }

        public void Add(int x, int y, int w, int h, Color32 c)
        {
            if (w <= 0 || h <= 0) return;
            rects.Add((x, y, w, h, c));
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var r = rectTransform.rect;
            foreach (var (rx, ry, w, h, c) in rects)
            {
                float x = r.xMin + rx, y = r.yMax - ry;
                var n = vh.currentVertCount;
                vh.AddVert(new Vector3(x, y - h), c, Vector2.zero);
                vh.AddVert(new Vector3(x, y), c, Vector2.zero);
                vh.AddVert(new Vector3(x + w, y), c, Vector2.zero);
                vh.AddVert(new Vector3(x + w, y - h), c, Vector2.zero);
                vh.AddTriangle(n, n + 1, n + 2); vh.AddTriangle(n + 2, n + 3, n);
            }
        }
    }
}
