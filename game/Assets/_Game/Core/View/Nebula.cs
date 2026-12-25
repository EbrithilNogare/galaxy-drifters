using GD.Core.Sim;
using GD.Data;
using UnityEngine;
using UnityEngine.Rendering;

namespace GD.Core.View
{
    /// <summary>The painted nebula behind the stars (data/skies.json, Resources/Nebula.shader), one for each system: painted once into a small picture when a system loads (<see cref="Show"/>) and shared by flight, the film and
    /// the model viewer, then one big triangle behind everything: a frame costs one read of the picture.</summary>
    public sealed class Nebula : MonoBehaviour
    {
        const int Width = 1024, Height = 576;   // the clouds are soft: a bigger picture shows nothing more

        static RenderTexture picture;
        static Material material;
        static Mesh cover;
        static NebulaTuning tuning;

        public static Nebula Create(Transform parent, DataSet data)
        {
            if (!material) material = new Material(Resources.Load<Shader>("Nebula")) { name = "Nebula", hideFlags = HideFlags.HideAndDontSave };
            if (!cover)
            {
                cover = new Mesh { name = "Nebula", hideFlags = HideFlags.HideAndDontSave, vertices = new[] { new Vector3(-1f, -1f), new Vector3(-1f, 3f), new Vector3(3f, -1f) }, triangles = new[] { 0, 1, 2 } };
                cover.bounds = new Bounds(Vector3.zero, Vector3.one * 1e7f);   // never culled
            }
            if (tuning == null) tuning = NebulaTuning.Of(data, NebulaTuning.Default);
            Paint(false);
            var go = new GameObject("Nebula");
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = cover;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.lightProbeUsage = LightProbeUsage.Off;
            r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return go.AddComponent<Nebula>();
        }

        /// <summary>The sky from now on. Painted afresh only when it is another one.</summary>
        public static void Show(NebulaTuning t)
        {
            if (tuning == t) return;
            tuning = t;
            if (material) Paint(true);
        }

        /// <summary>A phone may take the picture away while the app sleeps.</summary>
        void OnApplicationPause(bool paused)
        {
            if (!paused) Paint(false);
        }

        static void Paint(bool afresh)
        {
            if (!afresh && picture && picture.IsCreated()) return;
            if (!picture)
            {
                var deep = SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.ARGBHalf);   // 8 bits show steps in a sky this dark
                picture = new RenderTexture(Width, Height, 0, deep ? RenderTextureFormat.ARGBHalf : RenderTextureFormat.ARGB32) { name = "Nebula", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.HideAndDontSave };
            }
            if (!picture.IsCreated()) picture.Create();
            material.SetVector("_Space", Linear(tuning.Space));
            material.SetFloat("_Dust", tuning.Dust);
            material.SetFloat("_Seed", tuning.Seed); material.SetFloat("_Grain", tuning.Grain);
            material.SetFloat("_Aspect", (float)Width / Height);
            for (var i = 0; i < NebulaTuning.Most; i++)
            {
                var c = i < tuning.Clouds.Length ? tuning.Clouds[i] : null;
                material.SetVector("_Colour" + i, c == null ? Vector4.zero : Linear(c.Colour));
                material.SetVector("_Cloud" + i, c == null ? new Vector4(0f, 0f, 1f, 0f) : new Vector4(c.X, c.Y, c.Size, c.Strength));
                material.SetVector("_Form" + i, c == null ? new Vector4(1f, 0f, 0f, 0f) : new Vector4(c.Stretch, c.Turn * Mathf.Deg2Rad, c.Shell, c.Threads));
            }
            material.mainTexture = null;
            var before = RenderTexture.active;
            Graphics.Blit(null, picture, material, material.FindPass("Paint"));
            RenderTexture.active = before;
            material.mainTexture = picture;
        }

        static Vector4 Linear(string hex) => ColorUtility.TryParseHtmlString(hex, out var c) ? (Vector4)c.linear : Vector4.zero;
    }
}
