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
        readonly Burnt burnt;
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
            burnt = new Burnt(copy, box.center, Size, seed);
            copy.localPosition = -box.center;
            copy.localRotation = Quaternion.identity;
            root.localRotation = turned;
            Pose(0f);
        }

        /// <summary>The wreck <paramref name="age"/> seconds after the ship was destroyed: its glow, then its ash.</summary>
        public void Pose(float age)
        {
            var heat = Mathf.Clamp01(1.15f - age / Cold);
            var ash = Mathf.Clamp01((age - AshFrom) / (Gone - AshFrom));
            if (heat == heatShown && ash == ashShown) return;
            heatShown = heat; ashShown = ash;
            root.gameObject.SetActive(ash < 1f);
            burnt.Set(heat, ash);
        }

        public void Destroy() => burnt.Destroy();

        /// <summary>A still copy of a ship dressed in the wreck's shader: <see cref="Set"/> says how hot it is and how much of it is ash.</summary>
        internal sealed class Burnt
        {
            readonly List<Material> materials = new List<Material>();
            readonly Dictionary<Material, Material> made = new Dictionary<Material, Material>();

            /// <param name="middle">The middle of the copy now, and <paramref name="size"/> its cells from end to end: the burn's pattern stays on the parts however they move later.</param>
            public Burnt(Transform copy, Vector3 middle, float size, int seed)
            {
                var toShip = Matrix4x4.Scale(Vector3.one / size) * Matrix4x4.Translate(-middle);   // the ship one unit long, its middle at 0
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
            }

            Material Burn(Material from, Shader shader, int seed)
            {
                if (!from) return null;
                if (made.TryGetValue(from, out var done)) return done;
                done = new Material(shader) { name = "Wreck " + from.name };
                if (from.HasProperty(BaseId)) done.SetColor(BaseId, from.GetColor(BaseId));
                foreach (var name in new[] { "metallicFactor", "roughnessFactor", "aoPower" }) if (from.HasProperty(name)) done.SetFloat(name, from.GetFloat(name));
                done.SetFloat("_Char", Char); done.SetFloat("_Holes", Holes); done.SetFloat("_Cracks", Cracks); done.SetFloat("_Dent", Dent); done.SetFloat("_Seed", seed % 97 * 1.7f);
                made[from] = done;
                materials.Add(done);
                return done;
            }

            public void Set(float heat, float ash) { foreach (var m in materials) { m.SetFloat(HeatId, heat); m.SetFloat(AshId, ash); } }

            public void Destroy() { foreach (var m in materials) ModelTint.Remove(m); materials.Clear(); }
        }
    }
}
