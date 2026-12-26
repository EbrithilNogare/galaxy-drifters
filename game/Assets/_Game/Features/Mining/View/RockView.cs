using System.Collections.Generic;
using GD.Core.View;
using UnityEngine;

namespace GD.Features.Mining.View
{
    /// <summary>One ore rock on screen: the model turning slowly, and its pickup. <see cref="Update"/> takes the time as the Sim's ticks, so the same tick always draws the same picture.
    /// Ore pieces (docs/design/11-models.md: the pieces fly from the "pickup" anchor to the ship) leave the veins one after the other and arc to the ship while the veins go dark;
    /// then the rock is swapped for a few plain stones that fly apart and shrink to nothing. Lasts <c>pickup.json</c> breakSeconds: Core removes the entity then.</summary>
    public sealed class RockView
    {
        const int Pieces = 8, Stones = 6;
        /// <summary>Shares of the break-up (0 to 1): the veins go dark by <see cref="Dark"/>, the rock turns into stones at <see cref="Split"/>.</summary>
        const float Dark = 0.4f, Split = 0.4f, PieceStart = 0.02f, PieceEvery = 0.05f, PieceFlight = 0.35f, BelowHull = 1.5f;

        /// <summary>The ore's own shader materials (Editor/MaterialSetup.cs) and their colours that go out with the veins at a pickup.</summary>
        static readonly (string slot, string[] colours)[] Lit =
        {
            ("ore_ice", new[] { "_Light", "_Deep", "_Glint" }), ("ore_quartz", new[] { "_Light", "_Deep", "_Glint" }), ("ore_void", new[] { "_Star", "_Nebula", "_Rim" }), ("ore_core", new[] { "_Inner", "_Outer" }),
            ("ore_lava", new[] { "_Hot", "_Core" }), ("ore_glass", new[] { "_Star", "_Nebula", "_Rim" }),
        };

        readonly int id;
        readonly Transform root, rock;
        readonly Color glow;
        readonly Dictionary<string, Material> veins;
        readonly GameObject pieceModel;
        readonly GameObject[] stoneModels;
        readonly List<Transform> pieces = new List<Transform>(), stones = new List<Transform>();
        readonly List<Vector3> from = new List<Vector3>(), way = new List<Vector3>();
        readonly float radius;
        readonly List<(Material material, string name, Color full)> lit = new List<(Material, string, Color)>();
        bool built;

        /// <summary>How brightly the ore's own materials shine now, 0 to 1 (1 without any, or untouched; the tests read it).</summary>
        public float Shine => lit.Count == 0 ? 1f : lit[0].material.GetColor(lit[0].name).maxColorComponent / Mathf.Max(1e-4f, lit[0].full.maxColorComponent);

        public Transform Root => root;
        public bool Alive => root;

        RockView(int id, Transform root, Transform rock, Color glow, Dictionary<string, Material> veins, GameObject piece, GameObject[] stoneModels, float radius)
        {
            this.id = id; this.root = root; this.rock = rock; this.glow = glow; this.veins = veins; pieceModel = piece; this.stoneModels = stoneModels; this.radius = radius;
        }

        public static RockView Create(int id, GameObject model, Color glow, GameObject piece, GameObject[] stones, float scale = 1f)
        {
            var root = new GameObject("Rock " + id).transform;
            var rock = Object.Instantiate(model, root, false).transform;
            rock.name = model.name;
            rock.localScale *= scale;
            var veins = ModelTint.Own(rock.gameObject, "vein", "vein_hot", "vein_dark");
            var made = new RockView(id, root, rock, glow, veins, piece, stones, Mathf.Max(1f, ModelParts.BoundsOf(rock.gameObject).extents.x));
            made.Veins(1f);
            return made;
        }

        /// <summary>The veins at <paramref name="light"/> (1 = full glow, 0 = gone): the mineral's colour, hotter in the middle, darker in the cracks.</summary>
        void Veins(float light)
        {
            // the models leave the surface colour white (vein, vein_hot) or grey (vein_dark): lit, that would wash the glow out, so the game darkens it with the glow
            if (veins.TryGetValue("vein", out var v)) { ModelTint.Glow(v, glow * light); ModelTint.Surface(v, glow * 0.06f); }
            if (veins.TryGetValue("vein_hot", out var h)) { var hot = Color.Lerp(glow, Color.white, 0.12f); ModelTint.Glow(h, hot * light); ModelTint.Surface(h, hot * 0.06f); }
            if (veins.TryGetValue("vein_dark", out var d)) { ModelTint.Glow(d, glow * 0.35f * light); ModelTint.Surface(d, glow * 0.1f); }
        }

        /// <param name="now">The Sim's tick plus the share of the frame between two ticks.</param>
        /// <param name="taken">Share of the break-up done (0 to 1; below 0: not taken).</param>
        public void Update(float now, float taken, Vector3 ship)
        {
            if (!root) return;
            if (taken < 0f)
            {
                rock.localRotation = Quaternion.Euler(0f, id * 53f + now * 0.12f, 0f);
                rock.localPosition = new Vector3(0f, 0.12f * Mathf.Sin(now * 0.04f + id), 0f);
                return;
            }
            if (!built) Build();
            var centre = root.position;
            var light = 1f - Mathf.Clamp01(taken / Dark);
            Veins(light);
            foreach (var (material, name, full) in lit) material.SetColor(name, full * Mathf.Lerp(0.06f, 1f, light));   // burnt out, not a black hole
            rock.gameObject.SetActive(taken < Split);
            for (int i = 0; i < pieces.Count; i++)
            {
                var s = (taken - (PieceStart + i * PieceEvery)) / PieceFlight;
                pieces[i].gameObject.SetActive(s > 0f && s < 1f);
                if (s <= 0f || s >= 1f) continue;
                var e = s * s * (3f - 2f * s);
                var p = Vector3.Lerp(from[i], ship, e);
                p.y -= BelowHull * e;   // p.y runs from the rock's height up to the ship's (data/heights.json); it stops under the hull, so the piece rises into the belly and the hull covers it
                pieces[i].position = p;
                pieces[i].localScale = Vector3.one * (3.2f - 1.6f * e);
            }
            var u = Mathf.Clamp01((taken - Split) / (1f - Split));
            for (int i = 0; i < stones.Count; i++)
            {
                stones[i].gameObject.SetActive(taken >= Split && u < 1f);
                stones[i].position = centre + way[i] * (u * radius * 1.4f) + Vector3.up * (0.4f * Mathf.Sin(Mathf.PI * u));
                stones[i].localScale = Vector3.one * (radius * 0.28f * (1f - u * u));
                stones[i].rotation = Quaternion.Euler(u * 240f * (i % 2 == 0 ? 1 : -1), id * 31f + i * 60f + u * 160f, u * 90f);
            }
        }

        /// <summary>The pieces and stones, made once, when the rock is first seen taken.</summary>
        void Build()
        {
            built = true;
            foreach (var (slot, colours) in Lit)   // copies only now: untouched rocks share one material
                if (ModelTint.Own(rock.gameObject, slot).TryGetValue(slot, out var own)) foreach (var c in colours) lit.Add((own, c, own.GetColor(c)));
            var rng = new System.Random(id * 7919);
            var centre = root.position;
            for (int i = 0; pieceModel && i < Pieces; i++)
            {
                var piece = Object.Instantiate(pieceModel, root, false).transform;
                WorldLook.Finish(piece.gameObject);
                var own = ModelTint.Own(piece.gameObject, "vein");
                if (own.TryGetValue("vein", out var m)) { ModelTint.Glow(m, glow); ModelTint.Surface(m, glow * 0.06f); }
                piece.gameObject.SetActive(false);
                pieces.Add(piece);
                var a = (float)rng.NextDouble() * Mathf.PI * 2f;
                from.Add(centre + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * radius * 0.6f);
            }
            for (int i = 0; i < Stones; i++)
            {
                var model = stoneModels[i % stoneModels.Length];
                if (!model) continue;
                var stone = Object.Instantiate(model, root, false).transform;
                WorldLook.Finish(stone.gameObject);
                stone.gameObject.SetActive(false);
                stones.Add(stone);
                var a = (i + (float)rng.NextDouble() * 0.6f) / Stones * Mathf.PI * 2f;
                way.Add(new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)));
            }
        }
    }
}
