using System.Collections.Generic;
using UnityEngine;

namespace GD.Core.View
{
    /// <summary>Swapped colours (docs/design/11-models.md: "the game recolours by material name"): a model is built once, and the game sets the colour of the materials
    /// it names (<c>vein</c>: the mineral's glow, <c>laser_glow</c>: a side's bolt). The model asset's materials are shared by every copy, so a copy gets its own.</summary>
    public static class ModelTint
    {
        /// <summary>Gives the model instance its own copy of every material called one of <paramref name="names"/> and returns them by name.</summary>
        public static Dictionary<string, Material> Own(GameObject model, params string[] names)
        {
            var copies = new Dictionary<string, Material>();
            foreach (var r in model.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (!mats[i] || System.Array.IndexOf(names, mats[i].name) < 0) continue;
                    if (!copies.TryGetValue(mats[i].name, out var copy)) copies[mats[i].name] = copy = new Material(WorldLook.Finished(mats[i]) ?? mats[i]);   // a copy of the finished material: its glow is set once, here
                    mats[i] = copy;
                }
                r.sharedMaterials = mats;
            }
            return copies;
        }

        /// <summary>Destroys an object, also in edit mode (the editmode tests and the pictures made by the editor run no play loop).</summary>
        public static void Remove(Object o)
        {
            if (!o) return;
            if (Application.isPlaying) Object.Destroy(o);
            else Object.DestroyImmediate(o);
        }

        /// <summary>The glow colour of a glTFast material (its shader graph's <c>emissiveFactor</c>).</summary>
        public static void Glow(Material m, Color c)
        {
            if (m.HasProperty("emissiveFactor")) m.SetColor("emissiveFactor", c);
        }

        /// <summary>The surface colour (<c>baseColorFactor</c>).</summary>
        public static void Surface(Material m, Color c)
        {
            if (m.HasProperty("baseColorFactor")) m.SetColor("baseColorFactor", c);
        }
    }
}
