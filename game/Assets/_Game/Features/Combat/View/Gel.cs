using System.Collections.Generic;
using GD.Core.View;
using UnityEngine;
using UnityEngine.Rendering;

namespace GD.Features.Combat.View
{
    /// <summary>The gel round an Oolm ship (docs/design/04-combat-death.md → Gel): a jelly that wobbles over the hull, always seen, unlike a shield. Hits open holes in it, and they close again while you watch
    /// (Resources/Gel.shader draws the holes from how much gel is left).</summary>
    public sealed class Gel
    {
        /// <summary>The colour of a torn piece, and of its bar on the name label.</summary>
        public static readonly Color Torn = new Color(.74f, .92f, .42f);
        public static readonly Color32 Bar = new Color32(200, 212, 122, 255);

        const int Steps = 16;   // a piece flies off for every sixteenth lost
        static Mesh mesh;

        sealed class Coat { public MeshRenderer Body; public Material Look; public float Share = 1f, Drawn = 1f; public int Left = Steps; public bool Seen; }

        readonly Transform parent;
        readonly Dictionary<int, Coat> coats = new Dictionary<int, Coat>();
        readonly List<int> gone = new List<int>();
        float last = -1f;

        public Gel(Transform parent) { this.parent = parent; }

        /// <summary>Is this ship covered in gel?</summary>
        public bool Has(int id) => coats.ContainsKey(id);
        /// <summary>How much of its gel is drawn, 0 to 1, -1: it has none (the tests).</summary>
        public float Left(int id) => coats.TryGetValue(id, out var c) ? c.Share : -1f;

        /// <summary>Draws the gel of one ship this frame; <paramref name="share"/>: how much of it is left. Returns how many pieces were torn off since the last frame.</summary>
        public int Draw(int id, Transform ship, float radius, float share)
        {
            if (!coats.TryGetValue(id, out var c)) { coats[id] = c = Make(id); c.Left = Mathf.CeilToInt(share * Steps); c.Drawn = share; }
            c.Seen = true; c.Share = share;
            var left = Mathf.CeilToInt(share * Steps);
            var torn = Mathf.Max(0, c.Left - left);
            c.Left = left;
            var t = c.Body.transform;
            t.SetPositionAndRotation(ship.position + Vector3.up * .3f, ship.rotation);
            t.localScale = new Vector3(radius * .98f, radius * .5f, radius * .98f);
            return torn;
        }

        /// <summary>Drops the gel of ships not drawn since the last call and lets the rest wobble; <paramref name="clock"/> in seconds.</summary>
        public void EndFrame(float clock)
        {
            var dt = last < 0f ? 0f : Mathf.Clamp(clock - last, 0f, .1f);
            last = clock;
            foreach (var p in coats)
            {
                var c = p.Value;
                if (!c.Seen) { gone.Add(p.Key); continue; }
                c.Seen = false;
                c.Drawn = Mathf.MoveTowards(c.Drawn, c.Share, dt * 1.5f + (dt == 0f ? 1f : 0f));   // the holes open and close, they do not jump
                c.Look.SetFloat("_Share", c.Drawn);
                c.Look.SetFloat("_Clock", clock);
            }
            foreach (var id in gone) { var c = coats[id]; if (c.Body) ModelTint.Remove(c.Body.gameObject); ModelTint.Remove(c.Look); coats.Remove(id); }
            gone.Clear();
        }

        Coat Make(int id)
        {
            var go = new GameObject("Gel");
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = Ball();
            var r = go.AddComponent<MeshRenderer>();
            var shader = Resources.Load<Shader>("Gel");
            if (!shader) Debug.LogError("Gel: Resources/Gel.shader is missing");
            var look = new Material(shader ? shader : Shader.Find("Hidden/InternalErrorShader")) { hideFlags = HideFlags.HideAndDontSave };
            look.SetFloat("_Seed", id * 1.7f % 20f);
            r.sharedMaterial = look;
            r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
            return new Coat { Body = r, Look = look };
        }

        /// <summary>A ball of facets, one unit round: an octahedron cut three times.</summary>
        static Mesh Ball()
        {
            if (mesh) return mesh;
            var points = new List<Vector3> { Vector3.up, Vector3.right, Vector3.forward, Vector3.left, Vector3.back, Vector3.down };
            var faces = new List<int> { 0, 2, 1, 0, 3, 2, 0, 4, 3, 0, 1, 4, 5, 1, 2, 5, 2, 3, 5, 3, 4, 5, 4, 1 };
            for (int cut = 0; cut < 3; cut++)
            {
                var middles = new Dictionary<(int, int), int>();
                int Middle(int a, int b)
                {
                    var key = a < b ? (a, b) : (b, a);
                    if (middles.TryGetValue(key, out var m)) return m;
                    points.Add((points[a] + points[b]).normalized);
                    return middles[key] = points.Count - 1;
                }
                var finer = new List<int>();
                for (int i = 0; i < faces.Count; i += 3)
                {
                    int a = faces[i], b = faces[i + 1], c = faces[i + 2], ab = Middle(a, b), bc = Middle(b, c), ca = Middle(c, a);
                    finer.AddRange(new[] { a, ab, ca, ab, b, bc, ca, bc, c, ab, bc, ca });
                }
                faces = finer;
            }
            mesh = new Mesh { name = "Gel", hideFlags = HideFlags.HideAndDontSave };
            mesh.SetVertices(points);
            mesh.SetTriangles(faces, 0);
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
