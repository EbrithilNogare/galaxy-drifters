using System.Collections.Generic;
using GD.Core.View;
using UnityEngine;

namespace GD.Features.Combat.View
{
    /// <summary>A wreck on screen (docs/design/02-resources.md → Loot tables, 11-models.md → Loot): the wreck model cut into chunks, scaled to the ship it was, drifting a little
    /// apart. When looted its salvage canisters (the resource's colour on their band) fly to the ship, then the chunks drift away and shrink to nothing. Timed by the Sim's ticks.</summary>
    public sealed class WreckView
    {
        const float PieceStart = 0.02f, PieceEvery = 0.07f, PieceFlight = 0.4f, Split = 0.3f;

        readonly Transform root, hull;
        readonly List<Color> bands;
        readonly GameObject pieceModel;
        readonly int id;
        readonly List<Transform> chunks = new List<Transform>(), pieces = new List<Transform>();
        readonly List<Vector3> chunkAt = new List<Vector3>(), chunkWay = new List<Vector3>(), from = new List<Vector3>();
        readonly float size;
        bool built;

        public Transform Root => root;
        public bool Alive => root;

        WreckView(int id, Transform root, Transform hull, float size, List<Color> bands, GameObject piece)
        {
            this.id = id; this.root = root; this.hull = hull; this.size = size; this.bands = bands; pieceModel = piece;
        }

        /// <param name="cells">How many cells across the ship was: the model is scaled to it.</param>
        /// <param name="bands">The colour of each piece of loot (at most 12 fly to the ship, spread over the kinds when there are more).</param>
        public static WreckView Create(int id, GameObject model, float cells, List<Color> bands, GameObject piece)
        {
            var root = new GameObject("Wreck " + id).transform;
            var hull = Object.Instantiate(model, root, false).transform;
            hull.name = model.name;
            var extent = ModelParts.BoundsOf(hull.gameObject);
            hull.localScale = Vector3.one * (cells / Mathf.Max(0.01f, Mathf.Max(extent.size.x, extent.size.z)));
            var made = new WreckView(id, root, hull, cells, bands, piece);
            foreach (var r in hull.GetComponentsInChildren<Renderer>())
            {
                made.chunks.Add(r.transform);
                made.chunkAt.Add(r.transform.localPosition);
                var way = Vector3.ProjectOnPlane(r.bounds.center - extent.center, Vector3.up);
                made.chunkWay.Add(way.sqrMagnitude < 1e-4f ? Vector3.right : way.normalized);
            }
            return made;
        }

        /// <param name="now">The Sim's tick plus the share of the frame between two ticks.</param>
        /// <param name="taken">Share of the break-up done (0 to 1; below 0: not looted).</param>
        public void Update(float now, float taken, Vector3 ship)
        {
            if (!root) return;
            hull.localRotation = Quaternion.Euler(0f, id * 41f + now * 0.05f, 0f);   // adrift
            if (taken < 0f) return;
            if (!built) Build();
            for (int i = 0; i < pieces.Count; i++)
            {
                var s = (taken - (PieceStart + i * PieceEvery)) / PieceFlight;
                pieces[i].gameObject.SetActive(s > 0f && s < 1f);
                if (s <= 0f || s >= 1f) continue;
                var e = s * s * (3f - 2f * s);
                var p = Vector3.Lerp(from[i], ship, e);
                p.y += 0.6f + Mathf.Sin(Mathf.PI * s) * 2.4f;   // from the wreck's height to the ship's
                pieces[i].position = p;
                pieces[i].localScale = Vector3.one * (3.4f - 1.6f * e);
                pieces[i].rotation = Quaternion.Euler(0f, s * 360f, 0f);
            }
            var u = Mathf.Clamp01((taken - Split) / (1f - Split));
            for (int i = 0; i < chunks.Count; i++)
            {
                chunks[i].localPosition = chunkAt[i] + chunkWay[i] * (u * size * 0.5f / hull.localScale.x);
                chunks[i].localScale = Vector3.one * Mathf.Max(0.001f, 1f - u * u);
            }
        }

        void Build()
        {
            built = true;
            var rng = new System.Random(id * 104729);
            var shown = Mathf.Min(bands.Count, 12);
            for (int i = 0; pieceModel && i < shown; i++)
            {
                var piece = Object.Instantiate(pieceModel, root, false).transform;
                var own = ModelTint.Own(piece.gameObject, "vein");
                if (own.TryGetValue("vein", out var m)) { var band = bands[i * bands.Count / shown]; ModelTint.Glow(m, band); ModelTint.Surface(m, band * 0.1f); }
                piece.gameObject.SetActive(false);
                pieces.Add(piece);
                var a = (float)rng.NextDouble() * Mathf.PI * 2f;
                from.Add(root.position + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * size * 0.2f);
            }
        }
    }
}
