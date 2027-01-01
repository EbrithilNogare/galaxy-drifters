using UnityEngine;

namespace GD.Core.View
{
    /// <summary>The star inside a fuel cell (model fuel_cell, material core_glow): hot plasma that slowly moves and changes its colour (Resources/CellStar.shader; the user, 2027-01-01). One material for every cell.</summary>
    public static class CellStar
    {
        const string Part = "core_glow";
        static Material star;

        /// <summary>Puts the moving star into a finished copy of the model.</summary>
        public static void Light(GameObject cell)
        {
            if (!star)
            {
                var shader = Resources.Load<Shader>("CellStar");
                if (!shader) { Debug.LogError("Resources/CellStar.shader is missing"); return; }
                star = new Material(shader) { name = "Cell star", hideFlags = HideFlags.HideAndDontSave };
            }
            foreach (var r in cell.GetComponentsInChildren<Renderer>(true))
            {
                var all = r.sharedMaterials;
                var found = false;
                for (var i = 0; i < all.Length; i++)
                    if (all[i] && all[i].name.StartsWith(Part, System.StringComparison.Ordinal)) { all[i] = star; found = true; }
                if (found) r.sharedMaterials = all;
            }
        }
    }
}
