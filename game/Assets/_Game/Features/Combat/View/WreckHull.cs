using System.Collections.Generic;
using GD.Core.View;
using UnityEngine;
using UnityEngine.Rendering;

namespace GD.Features.Combat.View
{
    /// <summary>How a destroyed ship looks: in how many pieces it lies and how far apart (in its own lengths), how burnt, holed, cracked and dented it is, and how long its embers glow.</summary>
    public struct WreckStyle
    {
        public int Pieces;
        public float Gap, Char, Holes, Cracks, Dent, GlowSeconds;
        /// <summary>The user's pick (#365): one burnt hull with holes and glowing cracks that cools a few seconds after the explosion.</summary>
        public static WreckStyle Husk => new WreckStyle { Pieces = 1, Char = 0.85f, Holes = 0.62f, Cracks = 0.95f, Dent = 0.08f, GlowSeconds = 9f };
    }

    /// <summary>A copy of the ship that was destroyed (its class, paint and guns), broken into jagged pieces that drift apart, its materials burnt by GD/WreckHull. Timed by the caller.</summary>
    public sealed class WreckHull
    {
        static readonly int RestId = Shader.PropertyToID("_Rest"), BackId = Shader.PropertyToID("_Back"), CutId = Shader.PropertyToID("_Cut"), HeatId = Shader.PropertyToID("_Heat"), BaseId = Shader.PropertyToID("baseColorFactor");
        /// <summary>The seconds the pieces take to drift to their places.</summary>
        const float Apart = 3f;
        const float Slack = 0.12f;   // the cuts are jagged by up to this share of the ship

        readonly Transform root;
        readonly Transform[] pieces;
        readonly Vector3[] way;
        readonly Quaternion[] lean;
        readonly List<Material> materials = new List<Material>();
        readonly Dictionary<Material, Material> burnt = new Dictionary<Material, Material>();
        readonly WreckStyle style;

        public Transform Root => root;
        public Transform[] Pieces => pieces;
        /// <summary>Cells from end to end.</summary>
        public float Size { get; }

        /// <param name="model">The ship as it is drawn now; it is copied, not kept.</param>
        /// <param name="parent">The copy lies in its middle, turned as the ship was.</param>
        public WreckHull(Transform model, Transform parent, WreckStyle style, int seed)
        {
            this.style = style;
            var rng = new System.Random(seed * 7919);
            float Next() => (float)rng.NextDouble();
            root = new GameObject("Hull").transform;
            root.SetParent(parent, false);
            var first = ShipBreakup.Still(model, root);
            var turned = first.rotation;
            first.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            var box = ModelParts.BoundsOf(first.gameObject);
            Size = Mathf.Max(0.01f, Mathf.Max(box.size.x, box.size.z));
            // the ship's own space: one unit long, along z, whatever way it is longer
            var toShip = Matrix4x4.Rotate(Quaternion.Euler(0f, box.size.x > box.size.z ? 90f : 0f, 0f)) * Matrix4x4.Scale(Vector3.one / Size) * Matrix4x4.Translate(-box.center);
            var shader = Resources.Load<Shader>("WreckHull");
            var n = Mathf.Max(1, style.Pieces);
            pieces = new Transform[n]; way = new Vector3[n]; lean = new Quaternion[n];
            var cuts = new float[n + 1];
            cuts[0] = -9f; cuts[n] = 9f;
            for (int i = 1; i < n; i++) cuts[i] = -0.5f + (i + (Next() - 0.5f) * 0.4f) / n;
            float leanX = (Next() - 0.5f) * 0.9f, leanY = (Next() - 0.5f) * 0.5f;
            for (int i = n - 1; i >= 0; i--)   // the first copy is the last piece
            {
                var piece = i == 0 ? first : Object.Instantiate(first.gameObject, root, false).transform;
                piece.name = "Piece " + i;
                pieces[i] = piece;
            }
            for (int i = 0; i < n; i++)
            {
                foreach (var r in pieces[i].GetComponentsInChildren<Renderer>())
                {
                    var rest = toShip * r.localToWorldMatrix;
                    if (!r.enabled || r is not MeshRenderer || !Within(r, toShip, cuts[i], cuts[i + 1], leanX, leanY)) { r.enabled = false; continue; }
                    var own = r.sharedMaterials;
                    for (int k = 0; k < own.Length; k++) own[k] = Burn(own[k], shader, seed);
                    r.sharedMaterials = own;
                    r.shadowCastingMode = ShadowCastingMode.Off;
                    var block = new MaterialPropertyBlock();
                    block.SetMatrix(RestId, rest); block.SetMatrix(BackId, rest.inverse); block.SetVector(CutId, new Vector4(cuts[i], cuts[i + 1], leanX, leanY));
                    r.SetPropertyBlock(block);
                }
            }
            // each piece turns about its own middle: a holder there
            for (int i = 0; i < n; i++)
            {
                var mid = n == 1 ? 0f : (Mathf.Max(-0.5f, cuts[i]) + Mathf.Min(0.5f, cuts[i + 1])) / 2f;
                var middle = toShip.inverse.MultiplyPoint3x4(new Vector3(0f, 0f, mid));
                var holder = new GameObject("Piece").transform;
                holder.SetParent(root, false);
                holder.localPosition = middle - box.center;
                pieces[i].SetParent(holder, false);
                pieces[i].localPosition = -middle;
                pieces[i] = holder;
                var side = toShip.inverse.MultiplyVector(new Vector3((Next() - 0.5f) * 1.1f, (Next() - 0.5f) * 0.5f, n == 1 ? 0f : (mid < 0f ? -1f : 1f) * Mathf.Min(1f, Mathf.Abs(mid) * 3f)));
                way[i] = n == 1 ? Vector3.zero : side * style.Gap;
                lean[i] = Quaternion.Euler((Next() - 0.5f) * 34f, (Next() - 0.5f) * 44f, (Next() - 0.5f) * 50f);
            }
            at = new Vector3[n];
            for (int i = 0; i < n; i++) at[i] = pieces[i].localPosition;
            root.localRotation = turned;
            Pose(0f);
        }

        readonly Vector3[] at;
        float heatShown = -1f;

        /// <summary>Whether a part of the ship reaches into the piece between two cuts.</summary>
        static bool Within(Renderer r, Matrix4x4 toShip, float from, float to, float leanX, float leanY)
        {
            var b = r.bounds;
            float low = float.MaxValue, high = float.MinValue;
            for (int c = 0; c < 8; c++)
            {
                var p = toShip.MultiplyPoint3x4(new Vector3((c & 1) == 0 ? b.min.x : b.max.x, (c & 2) == 0 ? b.min.y : b.max.y, (c & 4) == 0 ? b.min.z : b.max.z));
                var along = p.z + p.x * leanX + p.y * leanY;
                low = Mathf.Min(low, along); high = Mathf.Max(high, along);
            }
            return high >= from - Slack && low <= to + Slack;
        }

        Material Burn(Material from, Shader shader, int seed)
        {
            if (!from) return null;
            if (burnt.TryGetValue(from, out var made)) return made;
            made = new Material(shader) { name = "Wreck " + from.name };
            if (from.HasProperty(BaseId)) made.SetColor(BaseId, from.GetColor(BaseId));
            foreach (var name in new[] { "metallicFactor", "roughnessFactor", "aoPower" }) if (from.HasProperty(name)) made.SetFloat(name, from.GetFloat(name));
            made.SetFloat("_Char", style.Char); made.SetFloat("_Holes", style.Holes); made.SetFloat("_Cracks", style.Cracks); made.SetFloat("_Dent", style.Dent); made.SetFloat("_Seed", seed % 97 * 1.7f);
            burnt[from] = made;
            materials.Add(made);
            return made;
        }

        /// <summary>The wreck <paramref name="age"/> seconds after the ship was destroyed: its pieces on their way apart, its embers cooling.</summary>
        public void Pose(float age)
        {
            var u = 1f - Mathf.Pow(1f - Mathf.Clamp01(age / Apart), 3f);
            for (int i = 0; i < pieces.Length; i++)
            {
                pieces[i].localPosition = at[i] + way[i] * u;
                pieces[i].localRotation = Quaternion.Slerp(Quaternion.identity, lean[i], u * Mathf.Min(1f, style.Gap * 6f));
            }
            var heat = style.GlowSeconds <= 0f ? 0f : Mathf.Clamp01(1.15f - age / style.GlowSeconds);
            if (heat == heatShown) return;   // cold: nothing changes any more
            heatShown = heat;
            foreach (var m in materials) m.SetFloat(HeatId, heat);
        }

        public void Destroy() { foreach (var m in materials) ModelTint.Remove(m); materials.Clear(); }
    }
}
