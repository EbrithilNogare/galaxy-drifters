using System.Collections.Generic;
using UnityEngine;

namespace GD.Core.View
{
    /// <summary>Which side of a model is drawn.</summary>
    public enum Side { Outside, Inside }

    /// <summary>Models that share parts: a ship's .glb holds empty nodes "part:name#n"; the mesh of "part:name" lives once in parts.glb
    /// (docs/design/06-art-style.md → Files for the game). One place for the game and the model viewer.
    /// A ship's file has these children under its root: the hull (any name that is not one of the next two; it carries the anchors),
    /// "&lt;ship&gt;_detail" (the detail layer, with its parts) and "&lt;ship&gt;_floor_&lt;n&gt;" (one per deck, with its furniture parts).
    /// Decks lie inside the hull and touch it, so drawing both z-fights: <see cref="Show"/> draws only one side.</summary>
    public static class ModelParts
    {
        /// <summary>Puts a copy of the library part into every "part:name#n" node of the body, then shows the outside (the default,
        /// without the detail layer); returns how many parts were placed. Call <see cref="Show"/> after it to change the view.</summary>
        public static int Fill(GameObject body, GameObject library)
        {
            var byName = Library(library);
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
                Place(part, node);
                placed++;
            }
            Show(body, Side.Outside);
            return placed;
        }

        /// <summary>Puts a copy of the library part <paramref name="part"/> (e.g. "part:thruster") on every anchor of the body whose name starts
        /// with <paramref name="anchor"/> (e.g. "engine_": docs/design/06-art-style.md → slots, not parts); returns how many. The copies are
        /// gear, not hull: <see cref="Show"/> leaves them drawn on either side.</summary>
        public static int Mount(GameObject body, GameObject library, string anchor, string part)
        {
            if (!Library(library).TryGetValue(part, out var mesh))
            {
                Debug.LogWarning($"{body.name}: no {part} in parts.glb");
                return 0;
            }
            var placed = 0;
            foreach (var node in body.GetComponentsInChildren<Transform>(true))
            {
                if (!IsAnchor(node.name, anchor)) continue;
                Place(mesh, node);
                placed++;
            }
            return placed;
        }

        /// <summary>An anchor of a kind: "engine_" + its number (engine_0_nano), so other nodes that merely start alike never count.</summary>
        public static bool IsAnchor(string name, string kind) => name.Length > kind.Length && name.StartsWith(kind) && char.IsDigit(name[kind.Length]);

        static Dictionary<string, GameObject> Library(GameObject library)
        {
            var byName = new Dictionary<string, GameObject>();
            if (library)
                foreach (var t in library.GetComponentsInChildren<Transform>(true))
                    if (t.name.StartsWith("part:") && !t.name.Contains("#")) byName[t.name] = t.gameObject;
            return byName;
        }

        static void Place(GameObject part, Transform node)
        {
            var copy = Object.Instantiate(part, node, false);
            copy.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            copy.transform.localScale = Vector3.one;
        }

        static bool IsDetail(string name) => name.EndsWith("_detail");
        static bool IsDeck(string name) => name.Contains("_floor_");

        /// <summary>True when the model has decks (a ship): only then does <see cref="Side.Inside"/> differ from the outside.</summary>
        public static bool HasInside(GameObject body)
        {
            foreach (Transform layer in body.transform)
                if (IsDeck(layer.name)) return true;
            return false;
        }

        /// <summary>Draws one side of the model; the other side is not drawn at all (renderers off, so it costs nothing per frame).
        /// Outside = the hull, plus the detail layer when <paramref name="detail"/> (the player's own ship only,
        /// docs/design/06-art-style.md rule 9). Inside = the decks and their furniture, and no hull. A model with no decks
        /// (a station, an alien) always shows its hull. Anchors and "part:" nodes stay where they are. Safe to call again, in any order.</summary>
        public static void Show(GameObject body, Side side, bool detail = false)
        {
            var inside = side == Side.Inside && HasInside(body);
            foreach (Transform layer in body.transform)
            {
                if (IsDeck(layer.name)) SetDrawn(layer, inside, true);
                else if (IsDetail(layer.name)) SetDrawn(layer, !inside && detail, true);
                else SetDrawn(layer, !inside, false);
            }
        }

        /// <summary>The hull draws with its own renderer only: guns that the game puts on its anchors are not part of the hull.</summary>
        static void SetDrawn(Transform layer, bool on, bool wholeSubtree)
        {
            if (!wholeSubtree)
            {
                if (layer.TryGetComponent<Renderer>(out var own)) own.enabled = on;
                return;
            }
            foreach (var r in layer.GetComponentsInChildren<Renderer>(true)) r.enabled = on;
        }

        /// <summary>Box round every renderer of the body that is drawn, in world space (empty when it has none).</summary>
        public static Bounds BoundsOf(GameObject body)
        {
            var bounds = new Bounds(body.transform.position, Vector3.zero);
            foreach (var r in body.GetComponentsInChildren<Renderer>())
                if (r.enabled) bounds.Encapsulate(r.bounds);
            return bounds;
        }
    }
}
