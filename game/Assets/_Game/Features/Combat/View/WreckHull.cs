using System.Collections.Generic;
using GD.Core.View;
using UnityEngine;
using UnityEngine.Rendering;

namespace GD.Features.Combat.View
{
    /// <summary>A copy of the ship that was destroyed (its class, paint and guns) as the user picked its wreck (#365): it glows through the explosion as a burnt husk, cools to black in a few seconds, then crumbles to ash and is gone.
    /// All of it is GD/WreckHull on the ship's own meshes; the caller gives the time.</summary>
    public sealed class WreckHull
    {
        /// <summary>Seconds after the end: cold by, the ash begins, nothing is left.</summary>
        public const float Cold = 9f, AshFrom = 8f, Gone = 20f;
        const float Char = 0.85f, Holes = 0.62f, Cracks = 0.95f, Dent = 0.08f;
        static readonly int RestId = Shader.PropertyToID("_Rest"), BackId = Shader.PropertyToID("_Back"), HeatId = Shader.PropertyToID("_Heat"), AshId = Shader.PropertyToID("_Ash"), BaseId = Shader.PropertyToID("baseColorFactor");

        readonly Transform root;
        readonly List<Material> materials = new List<Material>();
        readonly Dictionary<Material, Material> burnt = new Dictionary<Material, Material>();
        float heatShown = -1f, ashShown = -1f;

        public Transform Root => root;
        /// <summary>Cells from end to end.</summary>
        public float Size { get; }

        /// <param name="model">The ship as it is drawn now; it is copied, not kept.</param>
        /// <param name="parent">The copy lies in its middle, turned as the ship was.</param>
        public WreckHull(Transform model, Transform parent, int seed)
        {
            root = new GameObject("Hull").transform;
            root.SetParent(parent, false);
            var copy = ShipBreakup.Still(model, root);
            var turned = copy.rotation;
            copy.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            var box = ModelParts.BoundsOf(copy.gameObject);
            Size = Mathf.Max(0.01f, Mathf.Max(box.size.x, box.size.z));
            var toShip = Matrix4x4.Scale(Vector3.one / Size) * Matrix4x4.Translate(-box.center);   // the ship one unit long, its middle at 0
            var shader = Resources.Load<Shader>("WreckHull");
            foreach (var r in copy.GetComponentsInChildren<Renderer>())
            {
                if (!r.enabled || r is not MeshRenderer) { r.enabled = false; continue; }
                var own = r.sharedMaterials;
                for (int k = 0; k < own.Length; k++) own[k] = Burn(own[k], shader, seed);
                r.sharedMaterials = own;
                r.shadowCastingMode = ShadowCastingMode.Off;
                var rest = toShip * r.localToWorldMatrix;
                var block = new MaterialPropertyBlock();
                block.SetMatrix(RestId, rest); block.SetMatrix(BackId, rest.inverse);
                r.SetPropertyBlock(block);
            }
            copy.localPosition = -box.center;
            copy.localRotation = Quaternion.identity;
            root.localRotation = turned;
            Pose(0f);
        }

        Material Burn(Material from, Shader shader, int seed)
        {
            if (!from) return null;
            if (burnt.TryGetValue(from, out var made)) return made;
            made = new Material(shader) { name = "Wreck " + from.name };
            if (from.HasProperty(BaseId)) made.SetColor(BaseId, from.GetColor(BaseId));
            foreach (var name in new[] { "metallicFactor", "roughnessFactor", "aoPower" }) if (from.HasProperty(name)) made.SetFloat(name, from.GetFloat(name));
            made.SetFloat("_Char", Char); made.SetFloat("_Holes", Holes); made.SetFloat("_Cracks", Cracks); made.SetFloat("_Dent", Dent); made.SetFloat("_Seed", seed % 97 * 1.7f);
            burnt[from] = made;
            materials.Add(made);
            return made;
        }

        /// <summary>The wreck <paramref name="age"/> seconds after the ship was destroyed: its glow, then its ash.</summary>
        public void Pose(float age)
        {
            var heat = Mathf.Clamp01(1.15f - age / Cold);
            var ash = Mathf.Clamp01((age - AshFrom) / (Gone - AshFrom));
            if (heat == heatShown && ash == ashShown) return;
            heatShown = heat; ashShown = ash;
            root.gameObject.SetActive(ash < 1f);
            foreach (var m in materials) { m.SetFloat(HeatId, heat); m.SetFloat(AshId, ash); }
        }

        public void Destroy() { foreach (var m in materials) ModelTint.Remove(m); materials.Clear(); }
    }
}
