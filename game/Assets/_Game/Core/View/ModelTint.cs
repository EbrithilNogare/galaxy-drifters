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

        static readonly Dictionary<(Material source, Color light), Material> Lit = new Dictionary<(Material, Color), Material>();

        /// <summary>Makes a model stand out from a sky of its own shade: every material a little brighter and a light along the edges, both by <paramref name="light"/> (0: as it was built) in <paramref name="edge"/>'s colour; a material called <paramref name="not"/> stays (it is somebody's glow). Call it when the model's finished materials are on it. The materials are made once and shared by every ship of that kind.</summary>
        public static void Lift(GameObject model, float light, Color edge, string not = null)
        {
            if (light <= 0f) return;
            var key = new Color(edge.r, edge.g, edge.b, light);
            foreach (var r in model.GetComponentsInChildren<MeshRenderer>(true))
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (!mats[i] || mats[i].name == not || !mats[i].HasProperty("_Edge")) continue;
                    if (!Lit.TryGetValue((mats[i], key), out var made) || !made)
                    {
                        made = new Material(mats[i]) { name = mats[i].name, hideFlags = HideFlags.HideAndDontSave };
                        made.SetVector("_Rest", new Vector4(1f + light * 0.35f, 1f, 0f, 0f));
                        made.SetVector("_Edge", edge.linear * (light * 0.5f));
                        Lit[(mats[i], key)] = made;
                    }
                    mats[i] = made;
                }
                r.sharedMaterials = mats;
            }
        }

        /// <summary>Destroys an object, also in edit mode (the editmode tests and the pictures made by the editor run no play loop).</summary>
        public static void Remove(Object o)
        {
            if (!o) return;
            Scrap.Kill(o);
        }

        /// <summary>The ore's colour in the veins of a rock's model, as a rock in space glows; <paramref name="made"/> gets the materials, for the caller to throw away.</summary>
        public static void Veins(GameObject rock, Color ore, List<Object> made)
        {
            foreach (var pair in Own(rock, "vein", "vein_hot", "vein_dark"))
            {
                var dark = pair.Key == "vein_dark";
                Glow(pair.Value, dark ? ore * .35f : ore);
                Surface(pair.Value, ore * (dark ? .1f : .06f));
                made.Add(pair.Value);
            }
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
