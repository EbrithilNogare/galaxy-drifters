using System.Collections.Generic;
using GD.Core.View;
using UnityEngine;

namespace GD.Features.Combat.View
{
    /// <summary>A wreck on screen (docs/design/02-resources.md → Loot tables, 11-models.md → Loot): the destroyed ship's own model, burnt out (<see cref="WreckHull"/>), adrift from where and how it was turned; when it has crumbled to ash some of its salvage canisters wait there; a wreck whose
    /// ship was never drawn burns the stock model wreck_fresh the same way. When looted its salvage canisters (the resource's colour on their band) fly to the ship; the hull goes on burning to ash (<see cref="Burn"/>), nothing shrinks. Timed by the Sim's ticks.</summary>
    public sealed class WreckView
    {
        const float PieceStart = 0.02f, PieceEvery = 0.07f, PieceFlight = 0.4f;

        readonly Transform root, hull;
        readonly List<Color> bands;
        readonly GameObject pieceModel;
        readonly int id;
        readonly List<Transform> pieces = new List<Transform>();
        readonly List<Vector3> from = new List<Vector3>();
        readonly float size;
        WreckHull own;
        Quaternion turned;
        float born;
        float ash = float.PositiveInfinity;   // seconds until its canisters are seen: never while the ship's own hull glows
        float looted = -1f;   // the tick its looting began, below 0: not yet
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
            return new WreckView(id, root, hull.Root, hull.Size, bands, piece) { own = hull, turned = hull.Root.localRotation, born = born };
        }

        /// <summary>Only what fell off a ship that is not dead (<see cref="GD.Features.Combat.Sim.Wreck.Shed"/>): its canisters, there from the first moment.</summary>
        public static WreckView Shed(int id, float cells, float born, List<Color> bands, GameObject piece) =>
            new WreckView(id, new GameObject("Shed " + id).transform, null, cells, bands, piece) { born = born, ash = 0f };

        /// <summary>Lets go of what was made for it (its object goes with its body; a hull that left it goes here).</summary>
        public void Destroy()
        {
            own?.Destroy();
            own = null;
            if (hull && hull.parent != root) Scrap.Kill(hull.gameObject);
        }

        /// <param name="cells">How many cells across the ship was: the model is scaled to it.</param>
        /// <param name="bands">The colour of each piece of loot (at most 12 fly to the ship, spread over the kinds when there are more).</param>
        public static WreckView Create(int id, GameObject model, float cells, float born, List<Color> bands, GameObject piece)
        {
            var stock = Object.Instantiate(model).transform;
            var extent = ModelParts.BoundsOf(stock.gameObject);
            stock.localScale *= cells / Mathf.Max(0.01f, Mathf.Max(extent.size.x, extent.size.z));
            stock.rotation = Quaternion.Euler(0f, id * 41f, 0f);
            var made = Of(id, stock, born, bands, piece);
            Object.DestroyImmediate(stock.gameObject);
            return made;
        }

        /// <summary>The hull <paramref name="now"/> ticks: adrift from the ship's own heading, cooling, turning to ash. False once nothing is left of it (or the clock went back).</summary>
        public bool Burn(float now)
        {
            var age = (now - born) / GD.Core.Sim.Simulation.TickRate;
            if (own == null || !hull || age < 0f) return false;
            hull.localRotation = Quaternion.Euler(0f, (now - born) * (id % 2 == 0 ? 0.05f : -0.05f), 0f) * turned;
            if (!root && looted < 0f) looted = now;   // the Sim took it away unlooted
            var since = looted < 0f ? -1f : (now - looted) / GD.Core.Sim.Simulation.TickRate;
            own.Pose(age, since);
            return since < WreckHull.Gone;
        }

        /// <param name="now">The Sim's tick plus the share of the frame between two ticks.</param>
        /// <param name="taken">Share of the break-up done (0 to 1; below 0: not looted).</param>
        public void Update(float now, float taken, Vector3 ship)
        {
            if (!root) return;
            if (taken >= 0f && looted < 0f) looted = now;
            Burn(now);
            if (taken >= 0f && hull && hull.parent == root) hull.SetParent(root.parent, true);   // the Sim takes the wreck away when the loot is in: the hull burns on without it
            if (taken < 0f)
            {
                var left = Mathf.Clamp01(((now - born) / GD.Core.Sim.Simulation.TickRate - ash) / 2f);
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
                WorldLook.Finish(piece.gameObject);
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
