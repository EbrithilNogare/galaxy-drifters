using System.Collections.Generic;
using GD.Core.View;
using UnityEngine;
using UnityEngine.Rendering;

namespace GD.Features.Jump.View
{
    /// <summary>The dark of the flight between two systems (Resources/JumpDark.shader): a sheet of black over everything drawn of a system (its sky, stars, dust, sun, planets, what stands on the plane and the labels there),
    /// as thick as the flight says. The ship is drawn after it (<see cref="Lift"/>: its materials are swapped for copies that come later in the frame, and put back by <see cref="Destroy"/>), and so are the flight's own lights.</summary>
    public sealed class JumpDark
    {
        /// <summary>The queue the ship's solid parts are drawn in, after the sheet (3080) and before the flight's lights (3200); its see-through parts (the fire) come <see cref="Glass"/> later.</summary>
        const int Ship = 3100, Glass = 50;
        static readonly int DarkId = Shader.PropertyToID("_Dark");

        readonly GameObject go;
        readonly Material material;
        readonly Mesh mesh;
        readonly MeshRenderer sheet;
        readonly Dictionary<Material, Material> copies = new Dictionary<Material, Material>();
        readonly Dictionary<Renderer, Material[]> worn = new Dictionary<Renderer, Material[]>();
        readonly List<Renderer> found = new List<Renderer>();

        /// <summary>How dark it is now, 0 to 1.</summary>
        public float Dark { get; private set; }

        public JumpDark(Transform parent)
        {
            go = new GameObject("Jump dark");
            go.transform.SetParent(parent, false);
            material = new Material(Resources.Load<Shader>("JumpDark")) { name = "Jump dark" };
            mesh = new Mesh { name = "Jump dark", vertices = new[] { new Vector3(-1f, -1f), new Vector3(-1f, 3f), new Vector3(3f, -1f) }, triangles = new[] { 0, 1, 2 } };
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 1e7f);   // never culled
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            sheet = go.AddComponent<MeshRenderer>();
            sheet.sharedMaterial = material;
            sheet.shadowCastingMode = ShadowCastingMode.Off; sheet.receiveShadows = false;
            sheet.lightProbeUsage = LightProbeUsage.Off; sheet.reflectionProbeUsage = ReflectionProbeUsage.Off;
            sheet.enabled = false;
        }

        /// <summary>How much is gone of what lies under it, 0 to 1, as the eye sees it (the sheet mixes light, the eye does not take it evenly).</summary>
        public void Set(float dark)
        {
            Dark = Mathf.Clamp01(dark);
            sheet.enabled = Dark > 0f;
            material.SetFloat(DarkId, QualitySettings.activeColorSpace == ColorSpace.Linear ? 1f - Mathf.Pow(1f - Dark, 2.2f) : Dark);
        }

        /// <summary>Draws this ship over the dark from now on: every renderer under it that is not lifted yet.</summary>
        public void Lift(Transform ship)
        {
            ship.GetComponentsInChildren(true, found);
            foreach (var r in found)
            {
                if (worn.ContainsKey(r)) continue;
                var was = r.sharedMaterials;
                worn[r] = was;
                var now = new Material[was.Length];
                for (var i = 0; i < was.Length; i++) now[i] = Copy(was[i]);
                r.sharedMaterials = now;
            }
        }

        Material Copy(Material of)
        {
            if (!of) return of;
            if (!copies.TryGetValue(of, out var copy)) copies[of] = copy = new Material(of) { renderQueue = of.renderQueue >= 2500 ? Ship + Glass : Ship + of.renderQueue - 2000 };
            return copy;
        }

        public void Destroy()
        {
            foreach (var w in worn) if (w.Key) w.Key.sharedMaterials = w.Value;
            worn.Clear();
            foreach (var c in copies.Values) Scrap.Kill(c);
            copies.Clear();
            Scrap.Kill(go); Scrap.Kill(material); Scrap.Kill(mesh);
        }
    }
}
