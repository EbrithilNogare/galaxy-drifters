using System.Collections.Generic;
using GD.Core.View;
using UnityEngine;

namespace GD.Features.Fit.View
{
    /// <summary>The user's pick "Lights off" (card #489): the ship in Fit's picture, all that the player cannot change, is dark and nearly grey, so the grid, the engine places and the modules stand out. The copy of the ship
    /// takes darkened copies of its own materials (one for each, kept for the run); the fitted thrusters keep theirs.</summary>
    static class FitRest
    {
        static readonly int Rest = Shader.PropertyToID("_Rest");
        static readonly Dictionary<(Material source, float light, float colour), Material> Made = new Dictionary<(Material, float, float), Material>();
        static readonly List<Material> Shared = new List<Material>();

        public static void Dim(GameObject ship, float light, float colour)
        {
            foreach (var r in ship.GetComponentsInChildren<Renderer>(true))
            {
                if (IsThruster(r.transform, ship.transform)) continue;
                r.GetSharedMaterials(Shared);
                for (var i = 0; i < Shared.Count; i++) if (Shared[i]) Shared[i] = Of(Shared[i], light, colour);
                r.sharedMaterials = Shared.ToArray();
            }
        }

        static bool IsThruster(Transform t, Transform ship)
        {
            for (; t && t != ship; t = t.parent) if (t.name.StartsWith("part:thruster", System.StringComparison.Ordinal)) return true;
            return false;
        }

        static Material Of(Material source, float light, float colour)
        {
            if (!source.HasProperty(Rest)) return source;   // an effect or a see-through one
            var key = (source, light, colour);
            if (Made.TryGetValue(key, out var made) && made) return made;
            made = new Material(source) { name = source.name, hideFlags = HideFlags.HideAndDontSave };
            made.SetVector(Rest, new Vector4(light, colour));   // after the painted light (GDModel.shader): a darker surface colour would only be lifted again
            Made[key] = made;
            return made;
        }
    }
}
