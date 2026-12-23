using System.Collections.Generic;
using UnityEngine;

namespace GD.Core.View
{
    /// <summary>Thin glowing threads in one mesh (the Wenna's silk and webs): flat ribbons that lie toward the camera above, coloured by their vertices (GD/Flame). Build one with <see cref="Add"/>, then <see cref="Mesh"/>.</summary>
    public sealed class Threads
    {
        readonly List<Vector3> points = new List<Vector3>();
        readonly List<Color32> colours = new List<Color32>();
        readonly List<int> triangles = new List<int>();

        /// <summary>A ribbon through the points; its opacity goes from <paramref name="from"/> to <paramref name="to"/> along the way.</summary>
        public void Add(IReadOnlyList<Vector3> way, float width, Color colour, float from = 1f, float to = 1f)
        {
            var ink = colour.linear; ink.a = colour.a;   // the shader takes the vertex colour as it is
            for (int i = 0; i < way.Count; i++)
            {
                var along = way[Mathf.Min(i + 1, way.Count - 1)] - way[Mathf.Max(i - 1, 0)];
                var side = Vector3.Cross(Vector3.up, along);
                side = side.sqrMagnitude < 1e-6f ? Vector3.right : side.normalized;
                var c = ink; c.a *= Mathf.Lerp(from, to, i / (float)Mathf.Max(1, way.Count - 1));
                var at = points.Count;
                points.Add(way[i] - side * width / 2f); points.Add(way[i] + side * width / 2f);
                colours.Add(c); colours.Add(c);
                if (i + 1 < way.Count) triangles.AddRange(new[] { at, at + 1, at + 2, at + 1, at + 3, at + 2 });
            }
        }

        public Mesh Mesh(string name)
        {
            var m = new Mesh { name = name };
            m.SetVertices(points); m.SetColors(colours); m.SetTriangles(triangles, 0);
            m.RecalculateBounds();
            return m;
        }

        static Material material;
        /// <summary>The one material every thread is drawn with.</summary>
        public static Material Material => material ? material : material = new Material(Resources.Load<Shader>("Flame")) { name = "Threads" };
    }
}
