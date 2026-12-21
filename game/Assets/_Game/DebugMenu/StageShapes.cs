using System.Collections.Generic;
using UnityEngine;

namespace GD.DebugMenu
{
    /// <summary>The plain shapes of the material stage, made in code (no primitive and no physics module needed): a cube with flat faces, a smooth sphere, a smooth torus. Each is centred on the origin and has no colours,
    /// so the baked shade reads white as on any mesh without it.</summary>
    public static class StageShapes
    {
        public static Mesh Cube(float size)
        {
            var h = size * 0.5f;
            var axes = new[] { Vector3.right, Vector3.up, Vector3.forward };
            var m = new Builder();
            for (var k = 0; k < 3; k++)
                foreach (var sign in new[] { 1f, -1f })
                {
                    var n = axes[k] * sign;
                    var u = axes[(k + (sign > 0 ? 1 : 2)) % 3];
                    var w = axes[(k + (sign > 0 ? 2 : 1)) % 3];        // cross(u, w) = n: the quad looks outward
                    var a = m.Add(n * h - (u + w) * h, n); var b = m.Add(n * h + (u - w) * h, n);
                    var c = m.Add(n * h + (u + w) * h, n); var d = m.Add(n * h + (w - u) * h, n);
                    m.Tri(a, b, c); m.Tri(a, c, d);
                }
            return m.Make("Stage cube");
        }

        public static Mesh Sphere(float radius, int segments = 40, int rings = 24)
        {
            var m = new Builder();
            for (var r = 0; r <= rings; r++)
                for (var s = 0; s <= segments; s++)
                {
                    float t = Mathf.PI * r / rings, p = 2f * Mathf.PI * s / segments;
                    var n = new Vector3(Mathf.Sin(t) * Mathf.Cos(p), Mathf.Cos(t), Mathf.Sin(t) * Mathf.Sin(p));
                    m.Add(n * radius, n);
                }
            m.Grid(rings, segments);
            return m.Make("Stage sphere");
        }

        /// <summary>A ring lying flat: <paramref name="major"/> from the middle to the tube's centre, <paramref name="minor"/> the tube's radius.</summary>
        public static Mesh Torus(float major, float minor, int segments = 56, int sides = 24)
        {
            var m = new Builder();
            for (var r = 0; r <= segments; r++)
                for (var s = 0; s <= sides; s++)
                {
                    float u = 2f * Mathf.PI * r / segments, v = 2f * Mathf.PI * s / sides;
                    var n = new Vector3(Mathf.Cos(v) * Mathf.Cos(u), Mathf.Sin(v), Mathf.Cos(v) * Mathf.Sin(u));
                    m.Add(new Vector3(Mathf.Cos(u), 0f, Mathf.Sin(u)) * major + n * minor, n);
                }
            m.Grid(segments, sides);
            return m.Make("Stage torus");
        }

        sealed class Builder
        {
            readonly List<Vector3> v = new(), n = new();
            readonly List<int> t = new();

            public int Add(Vector3 position, Vector3 normal) { v.Add(position); n.Add(normal); return v.Count - 1; }

            /// <summary>A triangle that faces the way the vertex normals do (Unity's front face is clockwise seen from the front); one with no area (at a pole) is left out.</summary>
            public void Tri(int a, int b, int c)
            {
                var cross = Vector3.Cross(v[b] - v[a], v[c] - v[a]);
                if (cross.sqrMagnitude < 1e-14f) return;
                if (Vector3.Dot(cross, n[a] + n[b] + n[c]) < 0f) (b, c) = (c, b);
                t.Add(a); t.Add(b); t.Add(c);
            }

            /// <summary>Quads of a (rows + 1) x (columns + 1) grid of vertices made row by row.</summary>
            public void Grid(int rows, int columns)
            {
                var w = columns + 1;
                for (var r = 0; r < rows; r++)
                    for (var c = 0; c < columns; c++)
                    {
                        int a = r * w + c, b = a + 1, d = a + w, e = d + 1;
                        Tri(a, b, d); Tri(b, e, d);
                    }
            }

            public Mesh Make(string name)
            {
                var mesh = new Mesh { name = name };
                mesh.SetVertices(v); mesh.SetNormals(n); mesh.SetTriangles(t, 0);
                mesh.RecalculateBounds();
                return mesh;
            }
        }
    }
}
