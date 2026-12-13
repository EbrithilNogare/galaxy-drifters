using GD.Features.Sol.Sim;
using UnityEngine;

namespace GD.Features.Sol.View
{
    /// <summary>The sun drawn by the GD/Sun shader from one look of data/sun.json (<see cref="SunLook"/>): a square facing the camera, the disc and all its
    /// light in one pass. Not in the game yet: the round 3 proposals (Editor/SunShot.cs) draw every look over Sol; the game keeps the sun_star model with its
    /// stepped glow until the user picks one.</summary>
    public static class SunDisc
    {
        /// <summary>A sun of disc radius <paramref name="radius"/> (world units) under <paramref name="parent"/>, facing a camera turned <paramref name="camera"/>.</summary>
        public static GameObject Create(Transform parent, SunLook look, float radius, Quaternion camera)
        {
            var shader = Resources.Load<Shader>("Sun");
            if (!shader) { Debug.LogError("Sol: Sun shader missing"); return null; }
            var go = new GameObject("SunDisc " + look.Id);
            go.transform.SetParent(parent, false);
            go.transform.rotation = camera;
            var half = radius * look.Size * look.Reach;
            go.AddComponent<MeshFilter>().sharedMesh = Square(half);
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = Material(shader, look);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return go;
        }

        static Material Material(Shader shader, SunLook look)
        {
            var m = new Material(shader) { name = "Sun " + look.Id };
            m.SetColor("_Core", Hex(look.Core)); m.SetColor("_Edge", Hex(look.Edge)); m.SetColor("_Corona", Hex(look.Corona));
            m.SetFloat("_Limb", look.Limb); m.SetFloat("_Grain", look.Grain); m.SetFloat("_GrainScale", look.GrainScale);
            m.SetFloat("_Spots", look.Spots); m.SetFloat("_Facets", look.Facets);
            m.SetFloat("_CoronaSize", look.CoronaSize); m.SetFloat("_CoronaStrength", look.CoronaStrength); m.SetFloat("_Streamers", look.Streamers);
            m.SetFloat("_HaloSize", look.HaloSize); m.SetFloat("_HaloStrength", look.HaloStrength);
            m.SetFloat("_Spikes", look.Spikes); m.SetFloat("_SpikeStrength", look.SpikeStrength);
            m.SetFloat("_Ring", look.Ring); m.SetFloat("_RingRadius", look.RingRadius);
            m.SetFloat("_Steps", look.Steps); m.SetFloat("_Reach", look.Reach); m.SetFloat("_Exposure", look.Exposure);
            return m;
        }

        /// <summary>The light of that look: the key light gets <see cref="SunLook.SunShare"/> of the brightness in the sun's colour and casts no shadow;
        /// the ambient (flat) gets the rest, tinted.</summary>
        public static void Light(SunLook look, Light key)
        {
            key.color = Hex(look.Light);
            key.intensity = look.Brightness * look.SunShare;
            key.shadows = LightShadows.None;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = Hex(look.Ambient) * (look.Brightness * (1f - look.SunShare));
        }

        static Color Hex(string hex) => ColorUtility.TryParseHtmlString(hex, out var c) ? c : Color.magenta;

        static Mesh Square(float half)
        {
            var mesh = new Mesh { name = "Sun" };
            mesh.SetVertices(new[] { new Vector3(-half, -half, 0), new Vector3(half, -half, 0), new Vector3(-half, half, 0), new Vector3(half, half, 0) });
            mesh.SetUVs(0, new[] { new Vector2(-1, -1), new Vector2(1, -1), new Vector2(-1, 1), new Vector2(1, 1) });
            mesh.SetTriangles(new[] { 0, 2, 1, 1, 2, 3 }, 0);
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
