using UnityEngine;
using UnityEngine.Rendering;

namespace GD.Core.View
{
    /// <summary>Sound made visible on the play plane (Resources/SoundWaves.shader): waves that run out from a point to where they are still heard. Combat draws how far the Umbra hear your ship, Missions a voice to follow.</summary>
    public sealed class SoundWaves
    {
        static readonly int ColorId = Shader.PropertyToID("_Color"), RadiusId = Shader.PropertyToID("_Radius"), HollowId = Shader.PropertyToID("_Hollow"), ClockId = Shader.PropertyToID("_Clock"), SpeedId = Shader.PropertyToID("_Speed"), EdgeId = Shader.PropertyToID("_Edge");
        /// <summary>The cold white light of the Umbra.</summary>
        public static readonly Color Pale = new Color(.72f, .78f, 1f, 1f);
        static Mesh quad;

        readonly GameObject go;
        readonly Material look;

        public bool Shown => go && go.activeSelf;
        /// <summary>How far the sound drawn now reaches, cells.</summary>
        public float Radius { get; private set; }

        public SoundWaves(string name, Transform parent)
        {
            go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = quad ? quad : quad = Quad();
            var r = go.AddComponent<MeshRenderer>();
            var shader = Resources.Load<Shader>("SoundWaves");
            if (!shader) Debug.LogError("SoundWaves: the shader is missing");
            r.sharedMaterial = look = new Material(shader ? shader : Shader.Find("Hidden/InternalErrorShader")) { name = "Sound waves", hideFlags = HideFlags.HideAndDontSave };
            r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
            go.SetActive(false);
        }

        /// <summary>Draws them this frame. <paramref name="clock"/>: the Sim's seconds; <paramref name="speed"/>: cells a second, below 0 they run inward.</summary>
        public void Draw(Vector3 at, float radius, Color color, float clock, float hollow = 3f, float speed = 9f, float edge = .6f)
        {
            Radius = radius;
            go.SetActive(true);
            go.transform.position = at;
            go.transform.localScale = new Vector3(radius * 2f, 1f, radius * 2f);
            look.SetColor(ColorId, color); look.SetFloat(RadiusId, radius); look.SetFloat(HollowId, hollow);
            look.SetFloat(ClockId, clock); look.SetFloat(SpeedId, speed); look.SetFloat(EdgeId, edge);
        }

        public void Destroy() { ModelTint.Remove(go); ModelTint.Remove(look); }

        public void Hide() { if (go) go.SetActive(false); }

        static Mesh Quad()
        {
            var mesh = new Mesh { name = "Sound waves", hideFlags = HideFlags.HideAndDontSave };
            mesh.SetVertices(new[] { new Vector3(-.5f, 0f, -.5f), new Vector3(.5f, 0f, -.5f), new Vector3(.5f, 0f, .5f), new Vector3(-.5f, 0f, .5f) });
            mesh.SetUVs(0, new[] { new Vector2(-1f, -1f), new Vector2(1f, -1f), new Vector2(1f, 1f), new Vector2(-1f, 1f) });
            mesh.SetTriangles(new[] { 0, 2, 1, 0, 3, 2 }, 0);
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
