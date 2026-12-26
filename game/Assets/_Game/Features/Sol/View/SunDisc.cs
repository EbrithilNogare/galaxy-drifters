using GD.Features.Sol.Sim;
using UnityEngine;

namespace GD.Features.Sol.View
{
    /// <summary>The sun drawn by the GD/Sun shader from one look of data/sun.json (<see cref="SunLook"/>): a square facing the camera, the disc and all its
    /// light in one pass: the game's sun (the user's round 3 pick, "white-hot"), placed as a backdrop of data/systems.json (<see cref="BackdropView"/>).</summary>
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
            m.SetFloat("_Steps", look.Steps); m.SetFloat("_Seed", look.Seed); m.SetFloat("_Shells", look.Shells); m.SetFloat("_Loops", look.Loops); m.SetFloat("_LoopHeight", look.LoopHeight);
            m.SetFloat("_Beams", look.Beams); m.SetFloat("_BeamSeconds", look.BeamSeconds);
            m.SetFloat("_Reach", look.Reach); m.SetFloat("_Exposure", look.Exposure);
            return m;
        }

        static Color Hex(string hex) => ColorUtility.TryParseHtmlString(hex, out var c) ? c : Color.magenta;

        internal static Mesh Square(float half)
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
