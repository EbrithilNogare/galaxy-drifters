using System.Collections.Generic;
using GD.Core.Sim;
using UnityEngine;

namespace GD.Core.View
{
    /// <summary>What <see cref="Dust"/> puts into its kind's mesh: low-poly rocks (jittered icosahedra and octahedra, flat faces) and specks (a square that the speck shader turns to the camera).
    /// Everything is written in world space, so the pieces stand still and only the camera's flight moves them on screen. Buffers are kept and reused: a rebuild allocates nothing once they are big enough.</summary>
    public sealed class DustShapes
    {
        /// <summary>How many rock shapes there are to pick from; after them as many simple ones for the deep pieces (<see cref="DustField.SimpleFrom"/>).</summary>
        public const int RockShapes = 4;

        readonly Vector3[][] rockPoints = new Vector3[RockShapes * 2][];
        readonly Vector3[][] rockNormals = new Vector3[RockShapes * 2][];

        public readonly List<Vector3> Vertices = new List<Vector3>();
        public readonly List<Vector3> Normals = new List<Vector3>();
        public readonly List<Vector4> Corners = new List<Vector4>();
        public readonly List<Color32> Colors = new List<Color32>();
        public readonly List<int> Indices = new List<int>();

        public DustShapes(int seed)
        {
            var h = (uint)seed;
            var t = (1f + Mathf.Sqrt(5f)) / 2f;
            var ico = new[]
            {
                new Vector3(-1, t, 0), new Vector3(1, t, 0), new Vector3(-1, -t, 0), new Vector3(1, -t, 0),
                new Vector3(0, -1, t), new Vector3(0, 1, t), new Vector3(0, -1, -t), new Vector3(0, 1, -t),
                new Vector3(t, 0, -1), new Vector3(t, 0, 1), new Vector3(-t, 0, -1), new Vector3(-t, 0, 1),
            };
            var octa = new[] { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };
            for (int s = 0; s < RockShapes; s++) MakeRock(s, ico, Ico, ref h);
            for (int s = 0; s < RockShapes; s++) MakeRock(RockShapes + s, octa, Octa, ref h);
        }

        public void Clear() { Vertices.Clear(); Normals.Clear(); Corners.Clear(); Colors.Clear(); Indices.Clear(); }

        /// <summary>A rock of shape <paramref name="shape"/> (0 to <see cref="RockShapes"/> - 1), <paramref name="size"/> cells across, turned by <paramref name="turn"/>, its middle at <paramref name="at"/>.</summary>
        public void Rock(int shape, bool simple, Vector3 at, float size, Quaternion turn, Color32 color)
        {
            if (simple) shape += RockShapes;
            var points = rockPoints[shape]; var normals = rockNormals[shape];
            var start = Vertices.Count;
            for (int i = 0; i < points.Length; i++)
            {
                Vertices.Add(at + turn * (points[i] * (size * 0.5f)));
                Normals.Add(turn * normals[i]);
                Corners.Add(Vector4.zero);
                Colors.Add(color);
                Indices.Add(start + i);
            }
        }

        /// <summary>A speck at <paramref name="at"/>, <paramref name="size"/> cells wide (at least <paramref name="minPixels"/> real pixels on the screen).</summary>
        public void Speck(Vector3 at, float size, float minPixels, Color32 color)
        {
            var start = Vertices.Count;
            for (int k = 0; k < 4; k++)
            {
                Vertices.Add(at);
                Normals.Add(Vector3.up);
                Corners.Add(new Vector4(k % 2 - 0.5f, k < 2 ? -0.5f : 0.5f, size, minPixels));
                Colors.Add(color);
            }
            Indices.Add(start); Indices.Add(start + 2); Indices.Add(start + 1);
            Indices.Add(start + 1); Indices.Add(start + 2); Indices.Add(start + 3);
        }

        /// <summary>Puts what was written into <paramref name="mesh"/> (32-bit indices: a wide screen zoomed out can pass 65 535 vertices).</summary>
        public void Into(Mesh mesh, Bounds bounds)
        {
            mesh.Clear(true);
            mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(Vertices);
            mesh.SetNormals(Normals);
            mesh.SetUVs(0, Corners);
            mesh.SetColors(Colors);
            mesh.SetTriangles(Indices, 0, false);
            mesh.bounds = bounds;
        }

        // ---- the rock shapes: an icosahedron (an octahedron for the simple ones) whose corners are pushed in and out, one normal per face (flat, like the game's rocks)

        static readonly int[] Ico =
        {
            0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11, 1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8,
            3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9, 4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1,
        };
        static readonly int[] Octa = { 0, 2, 4, 4, 2, 1, 1, 2, 5, 5, 2, 0, 0, 4, 3, 4, 1, 3, 1, 5, 3, 5, 0, 3 };

        void MakeRock(int s, Vector3[] shape, int[] faces, ref uint h)
        {
            var corners = new Vector3[shape.Length];
            var squash = new Vector3(1f, 0.6f + 0.3f * DustField.Next(ref h), 0.8f + 0.3f * DustField.Next(ref h));   // never a ball: a flat, long chunk
            for (int i = 0; i < corners.Length; i++) corners[i] = Vector3.Scale(shape[i].normalized * (0.7f + 0.45f * DustField.Next(ref h)), squash);
            var points = new Vector3[faces.Length];
            var normals = new Vector3[faces.Length];
            for (int f = 0; f < faces.Length / 3; f++)
            {
                Vector3 a = corners[faces[f * 3]], b = corners[faces[f * 3 + 1]], c = corners[faces[f * 3 + 2]];
                var n = Vector3.Cross(b - a, c - a).normalized;
                if (Vector3.Dot(n, a + b + c) < 0f) { (b, c) = (c, b); n = -n; }   // wound outward
                points[f * 3] = a; points[f * 3 + 1] = b; points[f * 3 + 2] = c;
                normals[f * 3] = normals[f * 3 + 1] = normals[f * 3 + 2] = n;
            }
            rockPoints[s] = points; rockNormals[s] = normals;
        }
    }
}
