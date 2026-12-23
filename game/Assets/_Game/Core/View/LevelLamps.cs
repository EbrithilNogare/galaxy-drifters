using System.Collections.Generic;
using UnityEngine;

namespace GD.Core.View
{
    /// <summary>The four level lamps of a module's model (materials <c>level_1</c>..<c>level_4</c>, art/gear.py): the first ones up to the module's mark burn, the rest are dark.
    /// A picture of a module is named by <see cref="Key"/>, because one model serves several marks.</summary>
    public static class LevelLamps
    {
        const string Prefix = "level_";
        /// <summary>A dark lamp's colour: unlit glass, still seen against the desk.</summary>
        static readonly Color Unlit = new Color(.02f, .025f, .02f);

        /// <summary>A burning lamp's material and its dark copy: one of each, shared by every model.</summary>
        static readonly Dictionary<Material, Material> Dark = new Dictionary<Material, Material>();

        public static string Key(string model, int level) => model == null ? null : model + "#" + level;

        /// <summary>The model's name in a <see cref="Key"/>.</summary>
        public static string Model(string key, out int level)
        {
            var at = key.LastIndexOf('#');
            level = int.Parse(key.Substring(at + 1));
            return key.Substring(0, at);
        }

        /// <summary>Darkens the lamps above <paramref name="level"/> on <paramref name="model"/>. Call after <see cref="WorldLook.Finish"/>, which swaps materials.</summary>
        public static void Show(GameObject model, int level)
        {
            foreach (var r in model.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                var changed = false;
                for (var i = 0; i < mats.Length; i++)
                {
                    var m = mats[i];
                    if (!m || !m.name.StartsWith(Prefix, System.StringComparison.Ordinal) || !int.TryParse(m.name.Substring(Prefix.Length), out var lamp) || lamp <= level) continue;
                    if (!Dark.TryGetValue(m, out var dark) || !dark)
                    {
                        Dark[m] = dark = new Material(m) { name = "lamp_off" };
                        ModelTint.Surface(dark, Unlit);
                        ModelTint.Glow(dark, Color.black);
                    }
                    mats[i] = dark;
                    changed = true;
                }
                if (changed) r.sharedMaterials = mats;
            }
        }
    }
}
