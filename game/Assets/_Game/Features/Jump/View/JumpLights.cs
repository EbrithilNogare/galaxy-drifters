using System.Collections.Generic;
using GD.Features.Jump.Sim;
using UnityEngine;
using UnityEngine.Rendering;

namespace GD.Features.Jump.View
{
    /// <summary>The lights of the flight between two systems (Resources/JumpLights.shader): stars, suns, the ship's trail and its glow, one mesh made once from a seed. It has no Update: <see cref="Set"/> says how far the flight is.</summary>
    public sealed class JumpLights
    {
        const int Stars = 2600, Suns = 16;
        /// <summary>The camera's distance the stars' widths are made for, and the box they fill at the play plane: along the flight and half across.</summary>
        const float Near = 62f, Along = 520f, Across = 330f;

        static readonly Color[] StarColours = Hex("#ffffff", "#ffffff", "#cfe0ff", "#cfe0ff", "#ffe9c4", "#ffc9a0", "#9fc3ff"), SunColours = Hex("#ffd9a0", "#ff9c5a", "#bcd4ff", "#fff2d8", "#ff7a5c", "#9fc3ff");
        static readonly int Centre = Shader.PropertyToID("_Centre"), Ship = Shader.PropertyToID("_Ship"), Dir = Shader.PropertyToID("_Dir"), Star = Shader.PropertyToID("_Star"), Span = Shader.PropertyToID("_Span");

        readonly GameObject go;
        readonly Material material;
        readonly Mesh mesh;

        public JumpLights(Transform parent, in JumpPath path)
        {
            go = new GameObject("Jump lights");
            go.transform.SetParent(parent, false);
            material = new Material(Resources.Load<Shader>("JumpLights")) { name = "Jump lights" };
            go.AddComponent<MeshFilter>().sharedMesh = mesh = Build(path.Length);
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
            r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off;
        }

        /// <summary>Everything where it is at <paramref name="t"/> seconds of the flight.</summary>
        /// <param name="aim">What the camera looks at, from <paramref name="distance"/> cells.</param>
        /// <param name="ship">The ship's middle.</param>
        public void Set(in JumpPath path, float t, Vector3 aim, Vector3 ship, float halfLength, Vector3 dir, float distance)
        {
            float v = path.Speed(t), up = path.Rise(t), fade = JumpPath.Smooth(Mathf.Min(t, path.Seconds - t) / .5f);   // the sky's own stars are there before and after
            material.SetVector(Centre, new Vector4(aim.x, aim.y, aim.z, path.Way(t)));
            material.SetVector(Ship, new Vector4(ship.x, ship.y, ship.z, halfLength));
            material.SetVector(Dir, new Vector4(dir.x, dir.z, v, up));
            material.SetVector(Star, new Vector4(26f * v + 34f * v * up, Mathf.Lerp(1.5f, 1.15f, up) * fade, Mathf.Lerp(1f, .6f, up), Mathf.Pow(distance / Near, .8f)));
            material.SetVector(Span, new Vector4(Along, Across, Near, 1.5f * halfLength + 30f * v + 480f * v * up));
        }

        public void Destroy()
        {
            foreach (var o in new Object[] { go, material, mesh }) { if (Application.isPlaying) Object.Destroy(o); else Object.DestroyImmediate(o); }
        }

        static Mesh Build(float way)
        {
            var rnd = new System.Random(8);
            float R() => (float)rnd.NextDouble();
            var at = new List<Vector3>(); var a = new List<Vector4>(); var wide = new List<Vector2>(); var colours = new List<Color>(); var tris = new List<int>();
            void Quad(int kind, Vector4 place, float width, Color colour)
            {
                var o = at.Count;
                for (var k = 0; k < 4; k++) { at.Add(new Vector3(k / 2, k % 2 - .5f, kind)); a.Add(place); wide.Add(new Vector2(width, 0f)); colours.Add(colour); }
                tris.Add(o); tris.Add(o + 2); tris.Add(o + 1); tris.Add(o + 1); tris.Add(o + 2); tris.Add(o + 3);
            }
            for (var i = 0; i < Stars; i++)
            {
                var w = R();
                Quad(0, new Vector4(R() * 2f - 1f, R(), -10f + 910f * R(), R()), w > .95f ? 2.8f : 1.2f + .9f * w, StarColours[rnd.Next(StarColours.Length)] * (.35f + .65f * R()));
            }
            for (var i = 0; i < Suns; i++) Quad(1, new Vector4(700f + i * (way - 1400f) / Suns + R() * 120f, (R() * 2f - 1f) * 330f, 40f + R() * 240f, 0f), 60f + R() * 90f, SunColours[i % SunColours.Length]);
            Quad(3, Vector4.zero, 0f, new Color(.55f, .85f, 1f));
            Quad(2, Vector4.zero, 0f, new Color(.81f, .93f, 1f));
            var mesh = new Mesh { name = "Jump lights" };
            mesh.SetVertices(at); mesh.SetUVs(0, a); mesh.SetUVs(1, wide); mesh.SetColors(colours); mesh.SetTriangles(tris, 0);
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 1e6f);   // placed by the shader: never culled
            mesh.UploadMeshData(true);
            return mesh;
        }

        static Color[] Hex(params string[] all) => System.Array.ConvertAll(all, h => (Color)GD.UI.Palette.Hex(h));
    }
}
