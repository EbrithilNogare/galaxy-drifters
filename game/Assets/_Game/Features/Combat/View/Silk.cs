using System.Collections.Generic;
using GD.Core.View;
using UnityEngine;
using UnityEngine.Rendering;

namespace GD.Features.Combat.View
{
    /// <summary>The silk round a Wenna ship (docs/design/04-combat-death.md → Silk): threads wound round the hull at every angle, always seen, unlike a shield. Every hit that it takes leaves fewer of them; at none the ship is bare, and they come back one by one when it is spun again.</summary>
    public sealed class Silk
    {
        public const int Threads = 16;
        const int Points = 28;
        static readonly Color Thread = new Color(.85f, .69f, .94f, .72f), Deep = new Color(.55f, .42f, .78f, .6f);
        /// <summary>The colour of a torn thread, and of its bar on the name label.</summary>
        public static readonly Color Torn = new Color(.85f, .69f, .94f);
        public static readonly Color32 Bar = new Color32(216, 176, 240, 255);
        static Mesh[] meshes;   // by how many threads are left; shared by every ship

        sealed class Wrap { public MeshFilter Mesh; public int Left = -1; public bool Seen; }

        readonly Transform parent;
        readonly Dictionary<int, Wrap> wraps = new Dictionary<int, Wrap>();
        readonly List<int> gone = new List<int>();

        public Silk(Transform parent) { this.parent = parent; }

        /// <summary>Threads drawn round that ship now, -1: it has no silk (the tests).</summary>
        public int Left(int id) => wraps.TryGetValue(id, out var w) ? w.Left : -1;

        /// <summary>Is this ship wrapped (its hits are drawn as torn threads, not as a shield)?</summary>
        public bool Has(int id) => wraps.ContainsKey(id);

        /// <summary>Draws the silk of one ship this frame; <paramref name="share"/>: how much of it is left. Returns how many threads tore since the last frame.</summary>
        public int Draw(int id, Transform ship, float radius, float share)
        {
            if (!wraps.TryGetValue(id, out var w)) wraps[id] = w = Make();
            w.Seen = true;
            var left = share <= 0f ? 0 : Mathf.Clamp(Mathf.CeilToInt(share * Threads), 1, Threads);
            var torn = w.Left > left ? w.Left - left : 0;
            if (left != w.Left) { w.Left = left; w.Mesh.sharedMesh = Meshes[left]; }
            var t = w.Mesh.transform;
            t.SetPositionAndRotation(ship.position + Vector3.up * .2f, ship.rotation);
            t.localScale = new Vector3(radius, radius * .55f, radius);
            return torn;
        }

        /// <summary>Drops the silk of ships not drawn since the last call.</summary>
        public void EndFrame()
        {
            foreach (var p in wraps) { if (p.Value.Seen) p.Value.Seen = false; else gone.Add(p.Key); }
            foreach (var id in gone) { if (wraps[id].Mesh) ModelTint.Remove(wraps[id].Mesh.gameObject); wraps.Remove(id); }
            gone.Clear();
        }

        Wrap Make()
        {
            var go = new GameObject("Silk");
            go.transform.SetParent(parent, false);
            var w = new Wrap { Mesh = go.AddComponent<MeshFilter>() };
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = Core.View.Threads.Material;
            r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
            return w;
        }

        static Mesh[] Meshes
        {
            get
            {
                if (meshes != null && meshes[Threads]) return meshes;
                meshes = new Mesh[Threads + 1];
                for (int n = 0; n <= Threads; n++)
                {
                    var threads = new Threads();
                    for (int i = 0; i < n; i++)
                    {
                        // the axis each thread winds round: spread over the sphere (golden angle), leaning so that from above they cross like a ball of yarn
                        float a = i * 2.39996f, up = .12f + .5f * ((i * 7) % Threads) / Threads, flat = Mathf.Sqrt(1f - up * up);
                        var axis = new Vector3(Mathf.Cos(a) * flat, up, Mathf.Sin(a) * flat);
                        var x = Vector3.Cross(axis, Vector3.up).normalized; var y = Vector3.Cross(axis, x);
                        var off = axis * (.32f * Mathf.Sin(i * 5.1f));
                        var size = Mathf.Sqrt(1f - off.sqrMagnitude);
                        var way = new Vector3[Points + 1];
                        for (int k = 0; k <= Points; k++) { var t = k * 2f * Mathf.PI / Points; way[k] = off + (x * Mathf.Cos(t) + y * Mathf.Sin(t)) * size; }
                        threads.Add(way, i % 3 == 0 ? .042f : .026f, i % 3 == 1 ? Deep : Thread);
                    }
                    meshes[n] = threads.Mesh("Silk " + n);
                }
                return meshes;
            }
        }
    }
}
