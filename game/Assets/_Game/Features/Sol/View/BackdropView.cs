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

        BackdropView(Transform root, Backdrop data, float parallax, Vec2 at)
        {
            this.root = root; this.at = at; depth = data.Depth; this.parallax = parallax;
        }

        /// <summary>A planet's model at <paramref name="at"/> (the data's point, or where its orbit puts it today: <see cref="Sky"/>).</summary>
        public static BackdropView Create(Transform parent, Backdrop data, GameObject model, float parallax, Quaternion camera, Vec2 at)
        {
            model.name = data.Id;
            model.transform.SetParent(parent, false);
            var extent = Mathf.Max(0.001f, MaxSide(model));
            model.transform.localScale = Vector3.one * (data.Size / extent);
            Dull(model, data.Tint, data.Mute);
            var view = new BackdropView(model.transform, data, parallax, at);
            view.Place(Vector3.zero);
            return view;
        }

        /// <summary>A sun: its look of data/sun.json drawn by the sun shader (<see cref="SunDisc"/>), a disc <see cref="Backdrop.Size"/> cells across facing the camera (which never turns), under an empty named as the backdrop.</summary>
        public static BackdropView Sun(Transform parent, Backdrop data, SunLook look, float parallax, Quaternion camera)
        {
            var root = new GameObject(data.Id).transform;
            root.SetParent(parent, false);
            SunDisc.Create(root, look, data.Size / 2f, camera);
            var view = new BackdropView(root, data, parallax, data.At);
            view.Place(Vector3.zero);
            return view;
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
