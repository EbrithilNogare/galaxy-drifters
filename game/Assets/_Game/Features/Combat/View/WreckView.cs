using System.Collections.Generic;
using GD.Core.View;
using UnityEngine;

namespace GD.Features.Combat.View
{
    /// <summary>A wreck on screen (docs/design/02-resources.md → Loot tables, 11-models.md → Loot): the destroyed ship's own model, burnt out (<see cref="WreckHull"/>), adrift from where and how it was turned; when it has crumbled to ash some of its salvage canisters wait there; a wreck whose
    /// ship was never drawn is the stock model wreck_fresh. When looted its salvage canisters (the resource's colour on their band) fly to the ship, then the pieces drift away and shrink to nothing. Timed by the Sim's ticks.</summary>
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
        WreckHull own;
        Quaternion turned;
        float born;
        bool built;

        public Transform Root => root;
        public bool Alive => root;
        /// <summary>The ship's own model in pieces, or null (the stock model).</summary>
        public WreckHull Hull => own;

        WreckView(int id, Transform root, Transform hull, float size, List<Color> bands, GameObject piece)
        {
            this.id = id; this.root = root; this.hull = hull; this.size = size; this.bands = bands; pieceModel = piece;
        }

        /// <summary>The wreck of <paramref name="ship"/>, a ship drawn now that was destroyed at the tick <paramref name="born"/>; it lies round the ship's middle.</summary>
        public static WreckView Of(int id, Transform ship, float born, List<Color> bands, GameObject piece)
        {
            var root = new GameObject("Wreck " + id).transform;
            root.position = ship.position;
            var hull = new WreckHull(ship, root, id);
            var made = new WreckView(id, root, hull.Root, hull.Size, bands, piece) { own = hull, turned = hull.Root.localRotation, born = born };
            made.chunks.Add(hull.Root);
            made.chunkAt.Add(Vector3.zero);
            made.chunkWay.Add(Vector3.zero);
            return made;
        }

        /// <summary>Lets go of what was made for it (its object goes with its body).</summary>
        public void Destroy() { own?.Destroy(); own = null; }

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
            if (own != null)
            {
                var age = Mathf.Max(0f, now - born);
                hull.localRotation = Quaternion.Euler(0f, age * (id % 2 == 0 ? 0.05f : -0.05f), 0f) * turned;   // adrift, from the ship's own heading
                own.Pose(age / GD.Core.Sim.Simulation.TickRate);
            }
            else hull.localRotation = Quaternion.Euler(0f, id * 41f + now * 0.05f, 0f);
            if (taken < 0f)
            {
                var left = own == null ? 0f : Mathf.Clamp01(((now - born) / GD.Core.Sim.Simulation.TickRate - WreckHull.AshFrom) / 2f);
                if (left <= 0f) return;
                if (!built) Build();
                for (int i = 0; i < pieces.Count; i += Every)   // what is left when the hull is ash: a few of its canisters, still to be picked up
                {
                    pieces[i].gameObject.SetActive(true);
                    pieces[i].position = root.position + Rest(i, now);
                    pieces[i].localScale = Vector3.one * (3.4f * left);
                    pieces[i].rotation = Quaternion.Euler(0f, i * 70f + now * 0.6f, 0f);
                }
                return;
            }
            if (!built) Build();
            for (int i = 0; i < pieces.Count; i++)
            {
                var s = (taken - (PieceStart + i * PieceEvery)) / PieceFlight;
                pieces[i].gameObject.SetActive(s < 1f && (s > 0f || i % Every == 0 && pieces[i].gameObject.activeSelf));
                if (s <= 0f || s >= 1f) continue;
                var e = s * s * (3f - 2f * s);
                var p = Vector3.Lerp(root.position + from[i], ship, e);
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

        /// <summary>One canister in this many is seen while they wait: at most four.</summary>
        int Every => Mathf.Max(1, Mathf.CeilToInt(pieces.Count / 4f));

        /// <summary>The canisters waiting now (the tests read it).</summary>
        public int Waiting { get { var n = 0; foreach (var p in pieces) if (p && p.gameObject.activeSelf) n++; return n; } }

        Vector3 Rest(int i, float now) => from[i] + Vector3.up * (0.6f + 0.15f * Mathf.Sin(now * 0.05f + i));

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
                from.Add(new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * size * (0.1f + 0.2f * (float)rng.NextDouble()));
            }
        }
    }
}
