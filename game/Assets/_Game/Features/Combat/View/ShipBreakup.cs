using System.Collections.Generic;
using GD.Core.View;
using UnityEngine;

namespace GD.Features.Combat.View
{
    /// <summary>The lost ship coming apart (docs/design/04-combat-death.md → Ship loss), the way <see cref="WreckView"/> cuts a wreck into chunks: a copy of the model that was drawn (its class, paint, guns and heading, not a stand-in), cut at its renderers.
    /// <see cref="Pose"/> puts the pieces where they are a share <c>u</c> (0 to 1) through the break-up: every small part drifts away from the middle on its own heading and speed, turning as it goes, the big ones (the hull) hardly move and all shrink away in the last part, to nothing at 1.
    /// Everything is worked out from <c>u</c> alone, so a stopped clock stops it and a picture at a moment is always the same; nothing is allocated after <see cref="Of"/>. The copy's scripts are gone (no thruster fire, no guns turning).</summary>
    public sealed class ShipBreakup
    {
        /// <summary>How far a part flies by the end, in lengths of the ship's longest side, and the share of the way at which parts start to shrink.</summary>
        const float Reach = 1.3f, ShrinkFrom = 0.6f, BigPart = 0.55f, SmallPart = 0.25f;

        readonly Transform root;
        readonly Transform[] chunks;
        readonly Vector3[] from, way;
        readonly Vector3[] scale;
        readonly Quaternion[] turned;
        readonly float[] spin;   // turns by the end, each part its own way
        readonly Vector3 middle;
        readonly float size;

        /// <summary>The copy's middle on the plane and about how many cells it is round (the explosion's flash is sized by it).</summary>
        public Vector3 Middle => middle;
        public float Radius => Mathf.Max(3f, size * 0.8f);
        public bool Alive => root;
        public int Parts => chunks.Length;

        ShipBreakup(Transform root, List<Transform> parts, List<Vector3> from, List<Vector3> way, List<float> spin, Vector3 middle, float size)
        {
            this.root = root; chunks = parts.ToArray(); this.from = from.ToArray(); this.way = way.ToArray(); this.middle = middle; this.size = size;
            this.spin = spin.ToArray();
            scale = new Vector3[chunks.Length];
            turned = new Quaternion[chunks.Length];
            for (int i = 0; i < chunks.Length; i++) { scale[i] = chunks[i].localScale; turned[i] = chunks[i].rotation; }
        }

        /// <summary>A copy of a ship as it is drawn now, with no life of its own: no scripts, no thruster fire.</summary>
        internal static Transform Still(Transform model, Transform parent)
        {
            var copy = Object.Instantiate(model.gameObject, parent, true);
            foreach (var script in copy.GetComponentsInChildren<MonoBehaviour>(true)) Object.DestroyImmediate(script);   // at once: the copy may be copied again in this frame
            foreach (var r in copy.GetComponentsInChildren<Renderer>(true))
                if (r.gameObject.name == "flame") r.enabled = false;   // the thrusters' fire was a script's: it would hang in the air
            return copy.transform;
        }

        /// <summary>A copy of <paramref name="model"/> under <paramref name="parent"/>, where the model is now; <paramref name="smallOnly"/>: only its small parts are seen (the hull is a wreck's: <see cref="WreckHull"/>).</summary>
        public static ShipBreakup Of(Transform model, Transform parent, bool smallOnly = false)
        {
            var copy = Still(model, parent).gameObject;
            copy.name = "Breakup " + model.name;
            var extent = ModelParts.BoundsOf(copy);
            var middle = extent.center; middle.y = copy.transform.position.y;
            var size = Mathf.Max(extent.size.x, extent.size.z);
            var parts = new List<Transform>();
            var from = new List<Vector3>();
            var way = new List<Vector3>();
            var spin = new List<float>();
            uint seed = 2463534242u;
            foreach (var r in copy.GetComponentsInChildren<Renderer>())   // parents before children: each is put where it belongs in the same order every frame
            {
                if (!r.enabled) continue;
                var b = r.bounds;
                if (smallOnly && Mathf.Max(b.size.x, b.size.z) > size * SmallPart) { r.enabled = false; continue; }
                parts.Add(r.transform);
                from.Add(r.transform.position);
                var away = Vector3.ProjectOnPlane(b.center - extent.center, Vector3.up);
                if (Mathf.Max(b.size.x, b.size.z) >= size * BigPart) { way.Add(new Vector3(Next(ref seed) - 0.5f, 0f, Next(ref seed) - 0.5f) * 0.5f); spin.Add(0.12f * (Next(ref seed) < 0.5f ? -1f : 1f)); continue; }   // the hull hardly moves: it turns a little and shrinks
                var a = Next(ref seed) * 0.7f - 0.35f;   // a little off the straight way out, so the pieces do not fan out like a flower
                away = away.sqrMagnitude < 1e-3f ? new Vector3(Mathf.Cos(Next(ref seed) * 6.2832f), 0f, Mathf.Sin(Next(ref seed) * 6.2832f)) : away.normalized;
                var dir = Quaternion.Euler(0f, a * Mathf.Rad2Deg, 0f) * away;
                way.Add(new Vector3(dir.x, 0.25f * Next(ref seed), dir.z) * (0.45f + 0.8f * Next(ref seed)));
                spin.Add((Next(ref seed) * 2f - 1f) * 1.5f);
            }
            return new ShipBreakup(copy.transform, parts, from, way, spin, middle, size);
        }

        static float Next(ref uint s)
        {
            s ^= s << 13; s ^= s >> 17; s ^= s << 5;
            return (s & 0xFFFFFF) / 16777216f;
        }

        /// <summary>Puts every part where it is <paramref name="u"/> of the way through (0: the ship as it was, 1: nothing left).</summary>
        public void Pose(float u)
        {
            u = Mathf.Clamp01(u);
            var fly = 1f - Mathf.Pow(1f - u, 2.5f);   // fast at first, then drifting
            var s = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(ShrinkFrom, 1f, u));
            for (int i = 0; i < chunks.Length; i++)
            {
                if (!chunks[i]) continue;
                chunks[i].position = from[i] + way[i] * (fly * size * Reach);
                chunks[i].rotation = Quaternion.Euler(0f, spin[i] * 360f * fly, 0f) * turned[i];
                chunks[i].localScale = scale[i] * Mathf.Max(0.001f, s);
            }
        }

        /// <summary>A place inside the ship for the n-th small burst (where one of its parts began).</summary>
        public Vector3 PopAt(int n) => chunks.Length == 0 ? middle : from[(int)((uint)(n * 2654435761u) % (uint)chunks.Length)];

        public void Destroy()
        {
            if (!root) return;
            if (Application.isPlaying) Object.Destroy(root.gameObject); else Object.DestroyImmediate(root.gameObject);
        }
    }
}
