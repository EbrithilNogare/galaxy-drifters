using System.Collections.Generic;
using UnityEngine;

namespace GD.Core.View
{
    /// <summary>Where a press takes a ship: a convex prism of at most <see cref="Sides"/> corners seen from above, as tight round the drawn hull as that many corners allow and exactly as high as it.
    /// Made once per ship model (its first drawn mesh and how many it draws name it) and shared by every ship of that model; a test is one line against eight planes, with no physics and no colliders.</summary>
    public sealed class TapShape
    {
        public const int Sides = 6;

        static readonly Dictionary<(Mesh hull, int parts), TapShape> known = new Dictionary<(Mesh, int), TapShape>();

        /// <summary>The corners from above in the model's own frame (x, z), counterclockwise: the whole hull lies inside.</summary>
        public readonly Vector2[] Corners;
        /// <summary>The bottom and the top of the hull in the model's own frame.</summary>
        public readonly float Low, High;
        /// <summary>How wide the shape is across its narrowest side.</summary>
        public readonly float Narrow;

        TapShape(Vector2[] corners, float low, float high)
        {
            Corners = corners; Low = low; High = high;
            Narrow = float.MaxValue;
            for (int i = 0; i < corners.Length; i++)
            {
                var across = 0f;
                foreach (var c in corners) across = Mathf.Max(across, -Vector2.Dot(c - corners[i], Out(i)));
                Narrow = Mathf.Min(Narrow, across);
            }
        }

        /// <summary>The shape of this model as it is drawn, or null when it draws no hull.</summary>
        public static TapShape Of(GameObject model)
        {
            var hull = ModelParts.Hull(model);
            if (hull.Count == 0) return null;
            var name = (hull[0].sharedMesh, hull.Count);
            if (!known.TryGetValue(name, out var shape)) known[name] = shape = Make(model.transform, hull);
            return shape;
        }

        static TapShape Make(Transform model, List<MeshFilter> hull)
        {
            var points = new List<Vector2>();
            var vertices = new List<Vector3>();
            float low = float.MaxValue, high = float.MinValue;
            foreach (var part in hull)
            {
                Points(part.sharedMesh, vertices);
                var to = model.worldToLocalMatrix * part.transform.localToWorldMatrix;
                foreach (var v in vertices)
                {
                    var p = to.MultiplyPoint3x4(v);
                    points.Add(new Vector2(p.x, p.z));
                    low = Mathf.Min(low, p.y); high = Mathf.Max(high, p.y);
                }
            }
            var round = Round(points);
            return round.Count < 3 ? null : new TapShape(Fewer(round).ToArray(), low, high);
        }

        /// <summary>The mesh's vertices, or the corners of its box when the build keeps no readable copy.</summary>
        static void Points(Mesh mesh, List<Vector3> into)
        {
            if (mesh.isReadable) { mesh.GetVertices(into); return; }
            into.Clear();
            Vector3 lo = mesh.bounds.min, hi = mesh.bounds.max;
            for (int i = 0; i < 8; i++) into.Add(new Vector3((i & 1) == 0 ? lo.x : hi.x, (i & 2) == 0 ? lo.y : hi.y, (i & 4) == 0 ? lo.z : hi.z));
        }

        /// <summary>The convex outline of the points, counterclockwise.</summary>
        static List<Vector2> Round(List<Vector2> points)
        {
            points.Sort((a, b) => a.x != b.x ? a.x.CompareTo(b.x) : a.y.CompareTo(b.y));
            var line = new List<Vector2>();
            for (int side = 0; side < 2; side++)
            {
                var from = line.Count;
                for (int k = 0; k < points.Count; k++)
                {
                    var p = points[side == 0 ? k : points.Count - 1 - k];
                    while (line.Count >= from + 2 && Cross(line[line.Count - 1] - line[line.Count - 2], p - line[line.Count - 1]) <= 1e-6f) line.RemoveAt(line.Count - 1);
                    line.Add(p);
                }
                line.RemoveAt(line.Count - 1);   // the other side starts with it
            }
            return line;
        }

        /// <summary>Drops sides until <see cref="Sides"/> are left: each time the one whose neighbours, made longer until they meet, add the least area. The outline only grows, so nothing drawn falls out of it.</summary>
        static List<Vector2> Fewer(List<Vector2> line)
        {
            while (line.Count > Sides)
            {
                int n = line.Count, best = -1;
                var least = float.MaxValue;
                var corner = Vector2.zero;
                for (int i = 0; i < n; i++)
                {
                    Vector2 a = line[i], b = line[(i + 1) % n], before = a - line[(i + n - 1) % n], after = line[(i + 2) % n] - b;
                    var turn = Cross(before, after);
                    if (turn <= 1e-6f) continue;   // the neighbours never meet on this side
                    var meet = a + before * (Cross(b - a, after) / turn);
                    var area = Cross(meet - a, b - a) * .5f;
                    if (area >= least) continue;
                    least = area; best = i; corner = meet;
                }
                if (best < 0) break;
                line[best] = corner;
                line.RemoveAt((best + 1) % n);
            }
            return line;
        }

        static float Cross(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;

        /// <summary>The direction out of side <paramref name="i"/> (from corner i to the next).</summary>
        Vector2 Out(int i)
        {
            var along = Corners[(i + 1) % Corners.Length] - Corners[i];
            return new Vector2(along.y, -along.x).normalized;
        }

        /// <summary>Whether the line of sight <paramref name="ray"/> meets the shape of a ship drawn at <paramref name="model"/>, its sides moved out by <paramref name="slack"/> cells; <paramref name="far"/> is how far along the line.</summary>
        public bool Meets(Transform model, Ray ray, float slack, out float far)
        {
            var o = model.InverseTransformPoint(ray.origin);
            var d = model.InverseTransformVector(ray.direction);
            slack /= model.lossyScale.x;
            far = 0f;
            var end = float.MaxValue;
            if (!Cut(d.y, High - o.y, ref far, ref end) || !Cut(-d.y, o.y - Low, ref far, ref end)) return false;
            for (int i = 0; i < Corners.Length; i++)
            {
                var side = Out(i);
                if (!Cut(side.x * d.x + side.y * d.z, slack + Vector2.Dot(Corners[i], side) - side.x * o.x - side.y * o.z, ref far, ref end)) return false;
            }
            return true;
        }

        /// <summary>Keeps the part of the line behind one plane: it moves <paramref name="speed"/> toward the plane per step and starts <paramref name="room"/> behind it. False when nothing is left.</summary>
        static bool Cut(float speed, float room, ref float from, ref float to)
        {
            if (Mathf.Abs(speed) < 1e-7f) return room >= 0f;
            if (speed > 0f) to = Mathf.Min(to, room / speed); else from = Mathf.Max(from, room / speed);
            return from <= to;
        }
    }
}
