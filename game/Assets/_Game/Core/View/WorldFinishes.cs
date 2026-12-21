using System;
using System.Collections.Generic;
using UnityEngine;

namespace GD.Core.View
{
    /// <summary>Every imported model material next to its finished copy (Art/Finishes/&lt;name&gt;.mat, data/light.json baked by Editor/LookSetup): Resources/WorldFinishes.asset.
    /// <see cref="WorldLook.Finish"/> swaps by it; an editmode test fails when a model's material is missing here.</summary>
    public sealed class WorldFinishes : ScriptableObject
    {
        public const string Resource = "WorldFinishes";

        [Serializable]
        public struct Pair
        {
            public Material imported;
            public Material finished;
        }

        public Pair[] pairs = Array.Empty<Pair>();
        Dictionary<Material, Material> map;

        /// <summary>The finished material of an imported one, or null.</summary>
        public Material Of(Material imported)
        {
            if (!imported) return null;
            if (map == null)
            {
                map = new Dictionary<Material, Material>();
                foreach (var p in pairs) if (p.imported && p.finished) map[p.imported] = p.finished;
            }
            return map.TryGetValue(imported, out var done) ? done : null;
        }

        void OnEnable() => map = null;
    }
}
