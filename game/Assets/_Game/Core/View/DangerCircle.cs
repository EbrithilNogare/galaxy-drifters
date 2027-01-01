using UnityEngine;
using UnityEngine.Rendering;

namespace GD.Core.View
{
    /// <summary>A red circle on the plane where something will burst: its hard edge is where the burst ends, a second line closes in from it as the fuse runs out (shader GD/DangerCircle). One look for every such danger
    /// (an armed mine, a circle of the Tesk). Made once and shown again and again.</summary>
    public sealed class DangerCircle
    {
        static readonly int LeftId = Shader.PropertyToID("_Left"), LitId = Shader.PropertyToID("_Lit"), ColorId = Shader.PropertyToID("_Color");
        /// <summary>The sheet reaches a little beyond the edge, for its soft side.</summary>
        const float Beyond = 1.12f;
        static Mesh square;

        readonly GameObject go;
        readonly Material look;

        public bool Shown => go && go.activeSelf;

        /// <param name="shaderName">Another look for the same circle, a shader of a Resources folder that reads _Color, _Left and _Lit.</param>
        public DangerCircle(string name, Transform parent, Color color, string shaderName = "DangerCircle")
        {
            var shader = Resources.Load<Shader>(shaderName);
            if (!shader) Debug.LogError($"DangerCircle: the shader {shaderName} is missing");
            look = new Material(shader ? shader : Shader.Find("Hidden/InternalErrorShader")) { name = name };
            look.SetColor(ColorId, color);
            go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = square ? square : square = Square();
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = look;
            r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
            r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            go.SetActive(false);
        }

        /// <summary>Shows it there this frame; <paramref name="left"/> is what is left of the fuse (1 to 0), <paramref name="lit"/> how bright its middle flares, 0 to 1.</summary>
        public void Draw(Vector3 at, float radius, float left, float lit)
        {
            if (!go.activeSelf) go.SetActive(true);
            go.transform.position = at;
            go.transform.localScale = Vector3.one * radius;
            look.SetFloat(LeftId, left); look.SetFloat(LitId, lit);
        }

        public void Hide() { if (go && go.activeSelf) go.SetActive(false); }

        public void Destroy() { ModelTint.Remove(go); ModelTint.Remove(look); }

        static Mesh Square()
        {
            const float b = Beyond;
            var mesh = new Mesh { name = "Danger circle", hideFlags = HideFlags.HideAndDontSave };
            mesh.vertices = new[] { new Vector3(-b, 0f, -b), new Vector3(-b, 0f, b), new Vector3(b, 0f, b), new Vector3(b, 0f, -b) };
            mesh.uv = new[] { new Vector2(-b, -b), new Vector2(-b, b), new Vector2(b, b), new Vector2(b, -b) };
            mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
