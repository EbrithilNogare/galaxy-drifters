using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace GD.Features.Map.View
{
    /// <summary>Straight lines in GUI units from the top-left corner of its rect, any angle, one mesh: the jump links of the galaxies and the way of an order. <see cref="Dashed"/> is how a route that cannot be taken yet is drawn.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class MapLines : MaskableGraphic
    {
        readonly List<(Vector2 a, Vector2 b, float w, Color32 c)> lines = new List<(Vector2, Vector2, float, Color32)>();

        public int Count => lines.Count;

        /// <summary>The ends of every line (tests: no line runs from one galaxy to another).</summary>
        public IEnumerable<(Vector2 a, Vector2 b)> Ends { get { foreach (var l in lines) yield return (l.a, l.b); } }

        public void Clear() { lines.Clear(); SetVerticesDirty(); }

        public void Add(Vector2 a, Vector2 b, float width, Color32 colour)
        {
            lines.Add((a, b, width, colour));
            SetVerticesDirty();
        }

        /// <summary>A line cut into dashes <paramref name="dash"/> long with <paramref name="gap"/> between them; <paramref name="phase"/> moves them along.</summary>
        public void Dashed(Vector2 a, Vector2 b, float width, Color32 colour, float dash, float gap, float phase = 0f)
        {
            var length = Vector2.Distance(a, b);
            if (length < 0.01f) return;
            var dir = (b - a) / length;
            for (var t = -phase % (dash + gap); t < length; t += dash + gap)
            {
                float from = Mathf.Max(0f, t), to = Mathf.Min(length, t + dash);
                if (to > from) Add(a + dir * from, a + dir * to, width, colour);
            }
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var r = rectTransform.rect;
            foreach (var (a, b, w, c) in lines)
            {
                var d = b - a;
                if (d.sqrMagnitude < 1e-6f) continue;
                var n = new Vector2(-d.y, d.x).normalized * (w / 2f);
                Vector2 p0 = P(r, a) + Flip(n), p1 = P(r, a) - Flip(n), p2 = P(r, b) - Flip(n), p3 = P(r, b) + Flip(n);
                var i = vh.currentVertCount;
                vh.AddVert(p0, c, Vector2.zero); vh.AddVert(p1, c, Vector2.zero); vh.AddVert(p2, c, Vector2.zero); vh.AddVert(p3, c, Vector2.zero);
                vh.AddTriangle(i, i + 1, i + 2); vh.AddTriangle(i + 2, i + 3, i);
            }
        }

        static Vector2 P(Rect r, Vector2 p) => new Vector2(r.xMin + p.x, r.yMax - p.y);

        static Vector2 Flip(Vector2 v) => new Vector2(v.x, -v.y);
    }
}
