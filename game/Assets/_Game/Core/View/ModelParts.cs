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
        public static int Fill(GameObject body, GameObject library, bool decks = true)
        {
            if (!decks) StripDecks(body);
            var byName = Library(library);
            var placed = 0;
            foreach (var node in body.GetComponentsInChildren<Transform>(true))
            {
                var hash = node.name.IndexOf('#');
                if (!node.name.StartsWith("part:", System.StringComparison.Ordinal) || hash < 0) continue;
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

        /// <summary>Removes the deck layers (and their furniture nodes) of a model that is only ever drawn from outside (an NPC ship): nothing of the inside is held in memory.
        /// <see cref="HasInside"/> is false afterwards, so <see cref="Show"/> draws its hull whatever the side.</summary>
        public static void StripDecks(GameObject body)
        {
            var layers = new List<Transform>();
            foreach (Transform layer in body.transform) if (IsDeck(layer.name)) layers.Add(layer);
            foreach (var layer in layers)
            {
                layer.SetParent(null, false);
                Scrap.Kill(layer.gameObject);
            }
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

        /// <summary>The nozzle of every thruster mark (parts.glb "part:thruster", "part:thruster_m2" ...) on every engine anchor of the body, mark 1 showing.</summary>
        public static void MountThrusters(GameObject body, GameObject library)
        {
            var parts = Library(library);
            foreach (var node in body.GetComponentsInChildren<Transform>(true))
            {
                if (!IsAnchor(node.name, "engine_")) continue;
                for (var mark = 1; mark <= GD.Core.Sim.ModuleKind.TopModelMark; mark++)
                    if (parts.TryGetValue(NozzleName(mark), out var mesh)) Place(mesh, node);
                    else Debug.LogWarning($"{body.name}: no {NozzleName(mark)} in parts.glb");
                SetNozzle(node, 1);
            }
        }

        /// <summary>Shows the nozzle of a mark on an engine anchor, and no other (0: none, an empty slot).</summary>
        public static void SetNozzle(Transform anchor, int mark)
        {
            foreach (Transform t in anchor)
            {
                if (!t.name.StartsWith("part:thruster", System.StringComparison.Ordinal)) continue;
                var on = mark > 0 && t.name == NozzleName(mark);
                if (t.gameObject.activeSelf != on) t.gameObject.SetActive(on);
            }
        }

        static string NozzleName(int mark) => mark > 1 ? "part:thruster_m" + mark : "part:thruster";

        /// <summary>An anchor of a kind: "engine_" + its number (engine_0_nano), so other nodes that merely start alike never count.</summary>
        public static bool IsAnchor(string name, string kind) => name.Length > kind.Length && name.StartsWith(kind, System.StringComparison.Ordinal) && char.IsDigit(name[kind.Length]);

        static Dictionary<string, GameObject> Library(GameObject library)
        {
            var byName = new Dictionary<string, GameObject>();
            if (library)
                foreach (var t in library.GetComponentsInChildren<Transform>(true))
                    if (t.name.StartsWith("part:", System.StringComparison.Ordinal) && !t.name.Contains("#")) byName[t.name] = t.gameObject;
            return byName;
        }

        static void Place(GameObject part, Transform node)
        {
            var copy = Object.Instantiate(part, node, false);
            copy.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            copy.transform.localScale = Vector3.one;
            copy.name = part.name;
        }

        static bool IsDetail(string name) => name.EndsWith("_detail", System.StringComparison.Ordinal);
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
                else SetHull(layer, !inside);
            }
        }

        /// <summary>The deck's number of a layer named "&lt;ship&gt;_floor_&lt;n&gt;" (0 is floor 1), or -1 for any other layer.</summary>
        public static int DeckOf(string name)
        {
            var at = name.LastIndexOf("_floor_", System.StringComparison.Ordinal);
            return at >= 0 && int.TryParse(name.Substring(at + 7), out var n) ? n : -1;
        }

        /// <summary>How many decks the model has (0: a station, an alien).</summary>
        public static int Decks(GameObject body)
        {
            var most = -1;
            foreach (Transform layer in body.transform) most = Mathf.Max(most, DeckOf(layer.name));
            return most + 1;
        }

        /// <summary>Draws one deck alone (<paramref name="deck"/> 0 is floor 1) with its furniture: nothing of the outside, not the hull, its parts, the detail or what is mounted on it, and no other deck.
        /// A model without that deck shows its outside. Call <see cref="Show"/> to go back: it draws the hull's own mesh again (what was mounted on it is the caller's to switch back).</summary>
        public static void ShowDeck(GameObject body, int deck)
        {
            if (deck < 0 || deck >= Decks(body)) { Show(body, Side.Outside, true); return; }
            foreach (Transform layer in body.transform)
            {
                if (IsDeck(layer.name)) SetDrawn(layer, DeckOf(layer.name) == deck, true);
                else if (IsDetail(layer.name)) SetDrawn(layer, false, true);
                else SetHull(layer, false);
            }
        }

        /// <summary>The interior model (decisions 2026-12-13 "never the turret"): the decks alone (<paramref name="deck"/> -1: every deck, else only that one, 0 being floor 1; -2: none) and nothing else at all:
        /// every renderer outside a deck layer is off, the hull, its parts, the detail and whatever the game mounted on it (guns, thrusters, fire), whichever way a gun points. A screen that goes back to the
        /// outside switches those on again itself (Core.View's ShipPicture keeps how the live ship drew them).</summary>
        public static void ShowInterior(GameObject body, int deck = -1)
        {
            foreach (Transform layer in body.transform)
            {
                var d = DeckOf(layer.name);
                var drawn = d >= 0 && (deck == -1 || d == deck);
                if (d < 0 && deck == -2) continue;   // only the decks are switched off: the outside stays as it is
                foreach (var r in layer.GetComponentsInChildren<Renderer>(true)) r.enabled = drawn;
            }
        }

        /// <summary>The hull: its own mesh and the library parts in its "part:" nodes (antennas, plates), never what the game mounted on its anchors (guns, thrusters: their owners switch them).</summary>
        static void SetHull(Transform layer, bool on)
        {
            if (layer.TryGetComponent<Renderer>(out var own)) own.enabled = on;
            foreach (var node in layer.GetComponentsInChildren<Transform>(true))
                if (node != layer && node.name.StartsWith("part:", System.StringComparison.Ordinal))
                    foreach (var r in node.GetComponentsInChildren<Renderer>(true)) r.enabled = on;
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

        /// <summary>The meshes of the hull as it is drawn now, the hull's own first: effect meshes (our own GD/ shaders: the engine fire; not the models' GD/Model) are left out.</summary>
        public static List<MeshFilter> Hull(GameObject body)
        {
            var hull = new List<MeshFilter>();
            foreach (var f in body.GetComponentsInChildren<MeshFilter>(false))
            {
                var r = f.GetComponent<MeshRenderer>();
                if (!f.sharedMesh || !r || !r.enabled) continue;
                var shader = r.sharedMaterial ? r.sharedMaterial.shader : null;
                if (shader && shader.name.StartsWith("GD/", System.StringComparison.Ordinal) && shader.name != WorldLook.ModelShader) continue;
                hull.Add(f);
            }
            return hull;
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
