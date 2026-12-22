using System.Collections.Generic;
using UnityEngine;

namespace GD.Features.Missions.View
{
    /// <summary>The flat shapes of the hologram as meshes of radius or length 1, in the xz plane unless said otherwise; the vertex alpha shapes their light (the GD/HoloTable shader).</summary>
    static class HoloShapes
    {
        const int Sides = 72;

        static Color Alpha(float a) => new Color(1f, 1f, 1f, a);

        static Vector3 Round(int k, int n) { var a = 2f * Mathf.PI * k / n; return new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)); }

        /// <summary>A band between two circles (and two heights: a cone when they differ), its alpha running from the inner edge to the outer one.</summary>
        public static Mesh Band(float inner, float outer, float innerAlpha, float outerAlpha, float innerY = 0f, float outerY = 0f, int sides = Sides)
        {
            var v = new List<Vector3>(); var c = new List<Color>(); var t = new List<int>();
            for (var k = 0; k <= sides; k++)
            {
                var d = Round(k, sides);
                v.Add(d * inner + Vector3.up * innerY); c.Add(Alpha(innerAlpha));
                v.Add(d * outer + Vector3.up * outerY); c.Add(Alpha(outerAlpha));
                if (k == 0) continue;
                var o = 2 * k;
                t.AddRange(new[] { o - 2, o - 1, o + 1, o - 2, o + 1, o });
            }
            return Make("Holo band", v, c, t);
        }

        /// <summary>Short marks standing out from a circle of radius 1, every 360 / <paramref name="count"/> degrees.</summary>
        public static Mesh Ticks(int count, float length, float width)
        {
            var v = new List<Vector3>(); var c = new List<Color>(); var t = new List<int>();
            for (var k = 0; k < count; k++)
            {
                var d = Round(k, count);
                var side = new Vector3(-d.z, 0f, d.x) * (width / 2f);
                Quad(v, c, t, d * (1f - length) + side, d + side, d - side, d * (1f - length) - side, 1f);
            }
            return Make("Holo ticks", v, c, t);
        }

        /// <summary>A square of side 1 round its middle in the xy plane (turned to the camera by the caller), UVs 0..1: a glow.</summary>
        public static Mesh Card()
        {
            var mesh = new Mesh { name = "Holo card", hideFlags = HideFlags.HideAndDontSave };
            mesh.SetVertices(new[] { new Vector3(-.5f, -.5f), new Vector3(-.5f, .5f), new Vector3(.5f, .5f), new Vector3(.5f, -.5f) });
            mesh.SetUVs(0, new[] { new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0) });
            mesh.SetColors(new[] { Color.white, Color.white, Color.white, Color.white });
            mesh.SetTriangles(new[] { 0, 1, 2, 0, 2, 3 }, 0);
            return mesh;
        }

        /// <summary>A ball of radius 1.</summary>
        public static Mesh Ball(int around = 24, int up = 14)
        {
            var v = new List<Vector3>(); var c = new List<Color>(); var t = new List<int>();
            for (var j = 0; j <= up; j++)
            {
                var lat = Mathf.PI * (j / (float)up - .5f);
                for (var k = 0; k <= around; k++) { v.Add(Round(k, around) * Mathf.Cos(lat) + Vector3.up * Mathf.Sin(lat)); c.Add(Color.white); }
            }
            var row = around + 1;
            for (var j = 0; j < up; j++)
                for (var k = 0; k < around; k++)
                {
                    var o = j * row + k;
                    t.AddRange(new[] { o, o + row, o + row + 1, o, o + row + 1, o + 1 });
                }
            return Make("Holo ball", v, c, t);
        }

        /// <summary>The faces of an eight-sided gem of radius 1 (the hidden place): each face its own brightness so it reads as a solid.</summary>
        public static Mesh Gem()
        {
            var v = new List<Vector3>(); var c = new List<Color>(); var t = new List<int>();
            for (var k = 0; k < 4; k++)
                foreach (var tip in new[] { Vector3.up, Vector3.down })
                {
                    var a = 2f * Mathf.PI * (k + .5f) / 4f; var b = 2f * Mathf.PI * (k + 1.5f) / 4f;
                    var o = v.Count;
                    v.Add(tip * 1.35f); v.Add(new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a))); v.Add(new Vector3(Mathf.Cos(b), 0f, Mathf.Sin(b)));
                    var light = Alpha(tip.y > 0 ? .5f + .13f * k : .25f + .08f * k);
                    c.Add(light); c.Add(light); c.Add(light);
                    t.Add(o); t.Add(o + 1); t.Add(o + 2);
                }
            return Make("Holo gem", v, c, t);
        }

        /// <summary>A flat arrow head of length 1 along +z, its notched back: the player's mark.</summary>
        public static Mesh Chevron()
        {
            var v = new List<Vector3> { new Vector3(0f, 0f, .6f), new Vector3(.42f, 0f, -.4f), new Vector3(0f, 0f, -.16f), new Vector3(-.42f, 0f, -.4f) };
            var c = new List<Color> { Color.white, Alpha(.8f), Color.white, Alpha(.8f) };
            return Make("Holo chevron", v, c, new List<int> { 0, 1, 2, 0, 2, 3 });
        }

        /// <summary>A ribbon along the points, <paramref name="width"/> wide, flat (its normal up); V along it counts the units walked.</summary>
        public static Mesh Ribbon(IReadOnlyList<Vector3> path, float width)
        {
            var v = new List<Vector3>(); var c = new List<Color>(); var t = new List<int>(); var uv = new List<Vector2>();
            var along = 0f;
            for (var i = 0; i < path.Count; i++)
            {
                if (i > 0) along += (path[i] - path[i - 1]).magnitude;
                var way = path[Mathf.Min(i + 1, path.Count - 1)] - path[Mathf.Max(i - 1, 0)];
                var side = Vector3.Cross(Vector3.up, way).normalized * (width / 2f);
                v.Add(path[i] - side); v.Add(path[i] + side);
                c.Add(Color.white); c.Add(Color.white);
                uv.Add(new Vector2(0f, along)); uv.Add(new Vector2(1f, along));
                if (i == 0) continue;
                var o = 2 * i;
                t.AddRange(new[] { o - 2, o, o + 1, o - 2, o + 1, o - 1 });
            }
            var mesh = Make("Holo course", v, c, t);
            mesh.SetUVs(0, uv);
            return mesh;
        }

        static void Quad(List<Vector3> v, List<Color> c, List<int> t, Vector3 a, Vector3 b, Vector3 d, Vector3 e, float alpha)
        {
            var o = v.Count;
            v.Add(a); v.Add(b); v.Add(d); v.Add(e);
            for (var i = 0; i < 4; i++) c.Add(Alpha(alpha));
            t.AddRange(new[] { o, o + 1, o + 2, o, o + 2, o + 3 });
        }

        static Mesh Make(string name, List<Vector3> v, List<Color> c, List<int> t)
        {
            var mesh = new Mesh { name = name, hideFlags = HideFlags.HideAndDontSave };
            mesh.SetVertices(v);
            mesh.SetColors(c);
            var uv = new Vector2[v.Count];
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(t, 0);
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
