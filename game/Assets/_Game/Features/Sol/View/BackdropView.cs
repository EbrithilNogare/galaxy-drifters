using System.Collections.Generic;
using GD.Core.Sim;
using GD.Core.View;
using GD.Features.Sol.Sim;
using UnityEngine;

namespace GD.Features.Sol.View
{
    /// <summary>A planet or sun far below the play plane (docs/design/06-art-style.md: dull and simple, not to scale; docs/design/11-models.md: a layer
    /// of data/layers.json). When the camera looks at the point F it sits at at + (1 − parallax) × F, so on the screen it moves only parallax × F:
    /// it hardly drifts while the ship flies. Scaled so its widest side is <see cref="Backdrop.Size"/> cells.</summary>
    public sealed class BackdropView
    {
        readonly Transform root;
        readonly Vec2 at;
        readonly float depth, parallax;

        public Transform Root => root;
        public float Parallax => parallax;

        BackdropView(Transform root, Backdrop data, float parallax)
        {
            this.root = root; at = data.At; depth = data.Depth; this.parallax = parallax;
        }

        public static BackdropView Create(Transform parent, Backdrop data, GameObject model, float parallax, Quaternion camera)
        {
            model.name = data.Id;
            model.transform.SetParent(parent, false);
            var extent = Mathf.Max(0.001f, MaxSide(model));
            model.transform.localScale = Vector3.one * (data.Size / extent);
            Dull(model, data.Tint, data.Mute);
            if (data.Glow > 0) AddGlow(model.transform, extent, data, camera);
            var view = new BackdropView(model.transform, data, parallax);
            view.Place(Vector3.zero);
            return view;
        }

        /// <summary>The glow: a square <paramref name="extent"/> × glow model units across (so size × glow cells), turned to face the camera (which never turns).</summary>
        static void AddGlow(Transform model, float extent, Backdrop data, Quaternion camera)
        {
            var shader = Resources.Load<Shader>("Glow");
            if (!shader) { Debug.LogError("Sol: Glow shader missing"); return; }
            ColorUtility.TryParseHtmlString(data.Tint, out var color);
            var go = new GameObject("Glow");
            go.transform.SetParent(model, false);
            go.transform.rotation = camera;
            go.AddComponent<MeshFilter>().sharedMesh = Square(extent * data.Glow * 0.5f);
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = new Material(shader) { name = "Glow", color = color * 0.45f };
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        static Mesh Square(float half)
        {
            var mesh = new Mesh { name = "Glow" };
            mesh.SetVertices(new[] { new Vector3(-half, -half, 0), new Vector3(half, -half, 0), new Vector3(-half, half, 0), new Vector3(half, half, 0) });
            mesh.SetUVs(0, new[] { new Vector2(-1, -1), new Vector2(1, -1), new Vector2(-1, 1), new Vector2(1, 1) });
            mesh.SetTriangles(new[] { 0, 2, 1, 1, 2, 3 }, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>Takes <paramref name="mute"/> of the colour out of every material (towards its grey), then multiplies it by <paramref name="tint"/>: the planet is a dull
        /// background (docs/design/06-art-style.md → Muted background). The emission is dulled the same way.</summary>
        static void Dull(GameObject model, string tint, float mute)
        {
            ColorUtility.TryParseHtmlString(tint, out var by);
            var copies = new Dictionary<Material, Material>();   // the model asset's materials are shared: dull copies, one per material
            foreach (var r in model.GetComponentsInChildren<Renderer>())
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (!copies.TryGetValue(mats[i], out var copy))
                    {
                        copy = new Material(mats[i]);
                        // glTFast's shader graph: baseColorFactor and emissiveFactor
                        if (copy.HasProperty("baseColorFactor")) copy.SetColor("baseColorFactor", Dulled(copy.GetColor("baseColorFactor"), by, mute));
                        if (copy.HasProperty("emissiveFactor")) copy.SetColor("emissiveFactor", Dulled(copy.GetColor("emissiveFactor"), by, mute));
                        copies[mats[i]] = copy;
                    }
                    mats[i] = copy;
                }
                r.sharedMaterials = mats;
            }
        }

        static Color Dulled(Color c, Color by, float mute)
        {
            var grey = new Color(c.grayscale, c.grayscale, c.grayscale, c.a);
            var d = Color.Lerp(c, grey, mute);
            return new Color(d.r * by.r, d.g * by.g, d.b * by.b, c.a);
        }

        /// <summary>The widest side of the model's box at scale 1 (it is made at the origin).</summary>
        static float MaxSide(GameObject model)
        {
            model.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            var size = ModelParts.BoundsOf(model).size;
            return Mathf.Max(size.x, Mathf.Max(size.y, size.z));
        }

        public void Place(Vector3 focus) =>
            root.position = new Vector3(at.X + (1f - parallax) * focus.x, -depth, at.Y + (1f - parallax) * focus.z);
    }
}
