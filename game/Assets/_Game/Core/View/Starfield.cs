using UnityEngine;
using UnityEngine.Rendering;

namespace GD.Core.View
{
    /// <summary>A cheap star background, shared by the game and the model viewer: points on a sphere, generated once from a seed,
    /// drawn as one mesh by Starfield.shader (square pixel stars at infinity). It has no Update and no per-frame work.</summary>
    public sealed class Starfield : MonoBehaviour
    {
        const int DefaultCount = 1400;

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

        /// <summary>Mostly dim blue-grey dots, a few bright ones, one in fifty warm (the palette of design/hud.js).</summary>
        Mesh Build(int seed, int count)
        {
            var rnd = new System.Random(seed);
            var dirs = new Vector3[count * 4];
            var corners = new Vector3[count * 4];
            var colors = new Color32[count * 4];
            var tris = new int[count * 6];
            for (var s = 0; s < count; s++)
            {
                var z = (float)(rnd.NextDouble() * 2 - 1);
                var a = (float)(rnd.NextDouble() * Mathf.PI * 2);
                var ring = Mathf.Sqrt(1 - z * z);
                var dir = new Vector3(ring * Mathf.Cos(a), z, ring * Mathf.Sin(a));
                var roll = rnd.NextDouble();
                var size = roll < 0.03 ? 2f : 1f;                                  // half size in art pixels
                var light = size > 1 ? 0.95f : 0.22f + 0.4f * (float)rnd.NextDouble();
                var tint = rnd.NextDouble() < 0.02 ? new Color(1f, 0.88f, 0.6f)    // #ffe09a
                         : roll < 0.5 ? new Color(0.56f, 0.64f, 0.76f)             // #8fa3c2
                         : new Color(0.79f, 0.82f, 0.89f);                         // #c9d2e2
                var c = (Color32)(tint * light);
                for (var k = 0; k < 4; k++)
                {
                    var v = s * 4 + k;
                    dirs[v] = dir;
                    corners[v] = new Vector3(k % 2 == 0 ? -1 : 1, k < 2 ? -1 : 1, size);
                    colors[v] = c;
                }
                var t = s * 6;
                tris[t] = s * 4; tris[t + 1] = s * 4 + 2; tris[t + 2] = s * 4 + 1;
                tris[t + 3] = s * 4 + 1; tris[t + 4] = s * 4 + 2; tris[t + 5] = s * 4 + 3;
            }
            var mesh = new Mesh { name = "Starfield" }; // 16-bit indices: up to 16 000 stars
            mesh.SetVertices(dirs);
            mesh.SetUVs(0, corners);
            mesh.SetColors(colors);
            mesh.SetTriangles(tris, 0);
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 1e7f); // never culled: the stars sit at infinity
            mesh.UploadMeshData(true);
            return mesh;
        }
    }
}
