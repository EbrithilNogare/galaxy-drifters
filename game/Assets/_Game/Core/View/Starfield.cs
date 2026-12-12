using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace GD.Core.View
{
    /// <summary>A cheap star background, shared by the game and the model viewer: points on a sphere, generated once from a seed,
    /// drawn as one mesh by Starfield.shader (whole art pixels at infinity). It has no Update and no per-frame work.
    /// A star is one art pixel (user's pick, 2026-12-12); one in <see cref="GlintEvery"/> more is a glint, a plus three pixels across
    /// that is the only bright thing in the sky.</summary>
    public sealed class Starfield : MonoBehaviour
    {
        /// <summary>The game camera sees about 6% of the sphere, so this is about 330 one-pixel stars on a Full HD screen.</summary>
        const int DefaultCount = 5500;
        /// <summary>One glint for this many stars: about 14 on a screen.</summary>
        public const int GlintEvery = 24;

        static readonly Color Dim = new Color(0.56f, 0.64f, 0.76f), Light = new Color(0.79f, 0.82f, 0.89f), Warm = new Color(1f, 0.88f, 0.6f); // #8fa3c2 #c9d2e2 #ffe09a

        /// <summary>Makes a starfield (one object, one mesh, one draw call). The same seed gives the same sky.</summary>
        public static Starfield Create(Transform parent = null, int seed = 7, int count = DefaultCount)
        {
            var shader = Resources.Load<Shader>("Starfield");
            if (!shader) Debug.LogError("Starfield: shader missing");
            var go = new GameObject("Starfield");
            go.transform.SetParent(parent, false);
            var field = go.AddComponent<Starfield>();
            go.AddComponent<MeshFilter>().sharedMesh = field.Build(seed, count);
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = new Material(shader) { name = "Starfield" };
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.lightProbeUsage = LightProbeUsage.Off;
            r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return field;
        }

        /// <summary>How many rectangles (4 corners each) the mesh of that many stars has: a star is one, a glint is three.</summary>
        public static int QuadCount(int count) => count + 3 * (count / GlintEvery);

        Mesh Build(int seed, int count)
        {
            var rnd = new System.Random(seed);
            var quads = QuadCount(count);
            var dirs = new Vector3[quads * 4];
            var rects = new List<Vector4>(quads * 4);
            var offs = new Vector2[quads * 4];
            var colors = new Color32[quads * 4];
            var tris = new int[quads * 6];
            var q = 0;
            void Quad(Vector3 dir, Vector2 at, Vector2 size, Color color)
            {
                for (var k = 0; k < 4; k++)
                {
                    var v = q * 4 + k;
                    dirs[v] = dir;
                    rects.Add(new Vector4(k % 2, k < 2 ? 0 : 1, size.x, size.y));
                    offs[v] = at;
                    colors[v] = color;
                }
                var t = q * 6;
                tris[t] = q * 4; tris[t + 1] = q * 4 + 2; tris[t + 2] = q * 4 + 1;
                tris[t + 3] = q * 4 + 1; tris[t + 4] = q * 4 + 2; tris[t + 5] = q * 4 + 3;
                q++;
            }
            Vector3 Sky()
            {
                var z = (float)(rnd.NextDouble() * 2 - 1);
                var a = (float)(rnd.NextDouble() * Mathf.PI * 2);
                var ring = Mathf.Sqrt(1 - z * z);
                return new Vector3(ring * Mathf.Cos(a), z, ring * Mathf.Sin(a));
            }
            for (var s = 0; s < count; s++)
            {
                // mostly dim blue-grey, a third brighter, one in ten bright, one in fifty warm (the palette of design/hud.js)
                var u = rnd.NextDouble();
                var r = (float)rnd.NextDouble();
                var c = u < 0.6 ? Dim * (0.4f + 0.14f * r)
                      : u < 0.9 ? (rnd.NextDouble() < 0.5 ? Dim : Light) * (0.68f + 0.2f * r)
                      : u < 0.98 ? Light * (0.85f + 0.15f * r)
                      : Warm * 0.8f;
                Quad(Sky(), Vector2.zero, Vector2.one, c);
            }
            for (var g = 0; g < count / GlintEvery; g++)
            {
                var dir = Sky();
                var warm = rnd.NextDouble() < 0.15;
                var arm = (warm ? Warm : Dim) * 0.4f;
                Quad(dir, new Vector2(-1, 0), new Vector2(3, 1), arm);
                Quad(dir, new Vector2(0, -1), new Vector2(1, 3), arm);
                Quad(dir, Vector2.zero, Vector2.one, warm ? Warm : Light); // the middle pixel last, so it covers the arms
            }
            var mesh = new Mesh { name = "Starfield" }; // 16-bit indices: up to 16 000 quads
            mesh.SetVertices(dirs);
            mesh.SetUVs(0, rects);
            mesh.SetUVs(1, offs);
            mesh.SetColors(colors);
            mesh.SetTriangles(tris, 0);
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 1e7f); // never culled: the stars sit at infinity
            mesh.UploadMeshData(true);
            return mesh;
        }
    }
}
