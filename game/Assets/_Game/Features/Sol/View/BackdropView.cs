using System.Collections.Generic;
using GD.Core.Sim;
using GD.Core.View;
using GD.Features.Sol.Sim;
using UnityEngine;

namespace GD.Features.Sol.View
{
    /// <summary>A planet or sun far below the play plane (docs/design/06-art-style.md: dull and simple, not to scale; docs/design/11-models.md: a layer
    /// of data/layers.json). Where, how deep, how big and how fast it drifts is its <see cref="SkyPlace"/>: the data's numbers pushed far away by the layer
    /// (<see cref="SkyPlace.Pushed"/>), so it looks as written at the start zoom and hardly changes while zooming or flying. It is drawn shrunk toward the camera
    /// (<see cref="SkyPlace.Drawn"/>), just behind the dust and in front of the far plane. Scaled so its widest side is the place's size.</summary>
    public sealed class BackdropView
    {
        readonly Transform root;
        readonly SkyPlace place;
        readonly float squeeze;
        HoleLens lens;   // a black hole bends the sky behind it

        public Transform Root => root;
        public SkyPlace At => place;

        BackdropView(Transform root, SkyPlace place, float squeeze)
        {
            this.root = root; this.place = place; this.squeeze = squeeze;
        }

        /// <summary>A planet's model, drawn at <paramref name="squeeze"/> of its distance and size (<see cref="SkyPlace.Squeeze"/>). The caller then puts it in the sky with <see cref="Place"/>.</summary>
        public static BackdropView Create(Transform parent, Backdrop data, GameObject model, SkyPlace place, float squeeze)
        {
            model.name = data.Id;
            model.transform.SetParent(parent, false);
            var extent = Mathf.Max(0.001f, MaxSide(model));
            model.transform.localScale = Vector3.one * (place.Size * squeeze / extent);
            if (data.Turn != 0f || data.Tilt != 0f) model.transform.localRotation = Quaternion.Euler(0f, data.Turn, 0f) * Quaternion.Euler(0f, 0f, data.Tilt) * model.transform.localRotation;
            WorldLook.Finish(model);
            ColorUtility.TryParseHtmlString(data.Tint, out var tint);
            PlanetLook.Dress(model, data.Model, tint, data.Mute, data.Id);
            Dull(model, tint, data.Mute);
            return new BackdropView(model.transform, place, squeeze);
        }

        /// <summary>A sun: its look of data/sun.json drawn by the sun shader (<see cref="SunDisc"/>), a disc facing the camera (which never turns), under an empty named as the backdrop.</summary>
        public static BackdropView Sun(Transform parent, Backdrop data, SunLook look, SkyPlace place, float squeeze, Quaternion camera)
        {
            var root = new GameObject(data.Id).transform;
            root.SetParent(parent, false);
            SunDisc.Create(root, look, place.Size * squeeze / 2f, camera);
            return new BackdropView(root, place, squeeze);
        }

        /// <summary>A black hole (<see cref="HoleDisc"/>), flat under the plane.</summary>
        public static BackdropView Hole(Transform parent, Backdrop data, SkyPlace place, float squeeze)
        {
            var root = new GameObject(data.Id).transform;
            root.SetParent(parent, false);
            var disc = HoleDisc.Create(root, place.Size * squeeze);
            return new BackdropView(root, place, squeeze) { lens = disc ? disc.GetComponent<HoleLens>() : null };
        }

        /// <summary>Takes <paramref name="mute"/> of the colour out of every material (towards its grey), then multiplies it by <paramref name="by"/>: the planet is a dull
        /// background (docs/design/06-art-style.md → Muted background). The emission is dulled the same way.</summary>
        static void Dull(GameObject model, Color by, float mute)
        {
            var copies = new Dictionary<Material, Material>();   // the model asset's materials are shared: dull copies, one per material
            foreach (var r in model.GetComponentsInChildren<Renderer>())
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (!mats[i].HasProperty("baseColorFactor")) continue;   // a planet's ground (PlanetLook) is tinted already
                    if (!copies.TryGetValue(mats[i], out var copy))
                    {
                        copy = new Material(mats[i]);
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

        /// <summary>Every frame, once the camera has moved: <paramref name="focus"/> is what it looks at, <paramref name="eye"/> where it is.</summary>
        public void Place(Vector3 focus, Vector3 eye)
        {
            var (x, y, z) = place.Drawn(focus.x, focus.z, (eye.x, eye.y, eye.z), squeeze);
            root.position = new Vector3(x, y, z);
            if (lens) lens.Aim(eye);
        }
    }
}
