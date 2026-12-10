using System.Collections.Generic;
using UnityEngine;

namespace GD.Core.View
{
    /// <summary>Models that share parts: a ship's .glb holds empty nodes "part:name#n"; the mesh of "part:name" lives once in parts.glb
    /// (docs/design/06-art-style.md → Files for the game). One place for the game and the model viewer.</summary>
    public static class ModelParts
    {
        /// <summary>Puts a copy of the library part into every "part:name#n" node of the body; returns how many.</summary>
        public static int Fill(GameObject body, GameObject library)
        {
            var byName = new Dictionary<string, GameObject>();
            if (library)
                foreach (var t in library.GetComponentsInChildren<Transform>(true))
                    if (t.name.StartsWith("part:") && !t.name.Contains("#")) byName[t.name] = t.gameObject;

            var placed = 0;
            foreach (var node in body.GetComponentsInChildren<Transform>(true))
            {
                var hash = node.name.IndexOf('#');
                if (!node.name.StartsWith("part:") || hash < 0) continue;
                if (!byName.TryGetValue(node.name[..hash], out var part))
                {
                    Debug.LogWarning($"{body.name}: no {node.name[..hash]} in parts.glb");
                    continue;
                }
                var copy = Object.Instantiate(part, node, false);
                copy.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                copy.transform.localScale = Vector3.one;
                placed++;
            }
            return placed;
        }

        /// <summary>Box round every renderer of the body, in world space (empty when it has none).</summary>
        public static Bounds BoundsOf(GameObject body)
        {
            var bounds = new Bounds(body.transform.position, Vector3.zero);
            foreach (var r in body.GetComponentsInChildren<Renderer>()) bounds.Encapsulate(r.bounds);
            return bounds;
        }
    }
}
