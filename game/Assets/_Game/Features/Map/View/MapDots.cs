using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace GD.Features.Map.View
{
    /// <summary>Many small round dots of any colour in GUI units from the top-left corner of its rect, one mesh: the stars of a galaxy (<see cref="MapStars"/>) and the rocks, ships and stations of the system chart. Each dot is a small ring of triangles, so there is one object
    /// however many dots, and a change is a new list (<see cref="Clear"/>, <see cref="Add"/>), never a resize of a hundred objects.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class MapDots : MaskableGraphic
    {
        const int Sides = 8;
        static readonly Vector2[] Round = MakeRound();   // the unit octagon, worked out once

        static Vector2[] MakeRound()
        {
            var r = new Vector2[Sides];
            for (var i = 0; i < Sides; i++) r[i] = new Vector2(Mathf.Cos(i * Mathf.PI * 2f / Sides), Mathf.Sin(i * Mathf.PI * 2f / Sides));
            return r;
        }
        readonly List<(Vector2 at, float size, Color32 c)> dots = new List<(Vector2, float, Color32)>();

        public int Count => dots.Count;

        public void Clear() { dots.Clear(); SetVerticesDirty(); }

        public void Add(float cx, float cy, float size, Color32 colour)
        {
            dots.Add((new Vector2(cx, cy), size, colour));
            SetVerticesDirty();
        }

        /// <summary>A new colour for dot <paramref name="index"/> (the stars breathing); the mesh is made again once for every change of the frame.</summary>
        public void Recolour(int index, Color32 colour)
        {
            var d = dots[index];
            dots[index] = (d.at, d.size, colour);
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var r = rectTransform.rect;
            foreach (var (at, size, c) in dots)
            {
                var centre = new Vector2(r.xMin + at.x, r.yMax - at.y);
                var n = vh.currentVertCount;
                vh.AddVert(centre, c, Vector2.zero);
                for (var i = 0; i < Sides; i++) vh.AddVert(centre + Round[i] * (size / 2f), c, Vector2.zero);
                for (var i = 0; i < Sides; i++) vh.AddTriangle(n, n + 1 + i, n + 1 + (i + 1) % Sides);
            }
        }
    }
}
