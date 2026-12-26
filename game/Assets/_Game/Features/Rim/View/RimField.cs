using System.Collections.Generic;
using GD.Core.Sim;
using GD.Core.View;
using GD.Features.Rim.Sim;
using UnityEngine;

namespace GD.Features.Rim.View
{
    /// <summary>The faint field of drifting rocks beyond the rim, so the danger is seen before it is crossed. The space is a lattice of squares of <see cref="RimLook.FieldCell"/> cells; each square may hold one rock at a place that
    /// is a hash of the square (so a rock is always in the same place and nothing is stored), only outside the circle, the likelier the further out (none at the rim, <see cref="RimLook.FieldMax"/> from <see cref="RimLook.FieldFull"/> cells
    /// out, so the look does not change when a system is wider). Only the squares within <see cref="RimLook.FieldReach"/> cells of the ship get an object: a pool of <see cref="RimLook.FieldPool"/> stones (the hard cap), kept on their squares while the ship moves, shrunk to nothing
    /// at the edge of the reach so none pops. A rock wanders in a loop (<see cref="RimLook.FieldDrift"/> cells, <see cref="RimLook.FieldPeriod"/> seconds) and tumbles. Not entities: nothing in the Sim reads them.</summary>
    public sealed class RimField
    {
        readonly RimLook look;
        readonly Transform parent;
        readonly GameObject[] models;
        readonly Transform[] pool;
        readonly float[] width;
        readonly Dictionary<long, int> held = new Dictionary<long, int>();
        readonly HashSet<long> wanted = new HashSet<long>();
        readonly List<long> drop = new List<long>();
        readonly Stack<int> free = new Stack<int>();

        /// <summary>Rocks drawn in the last frame.</summary>
        public int Shown { get; private set; }

        public RimField(Transform parent, RimLook look, GameObject[] stones)
        {
            this.parent = parent; this.look = look; models = stones;
            pool = new Transform[models.Length == 0 ? 0 : look.FieldPool];
            width = new float[pool.Length];
            for (int i = pool.Length - 1; i >= 0; i--)
            {
                var t = Object.Instantiate(models[i % models.Length], parent, false).transform;
                WorldLook.Finish(t.gameObject);
                width[i] = Width(t.gameObject);
                t.gameObject.SetActive(false);
                pool[i] = t;
                free.Push(i);
            }
        }

        /// <summary>How many cells across a model is as it stands (the longer side on the plane; 1 for a model with nothing to draw): the stones differ, so a size in cells is divided by this.</summary>
        internal static float Width(GameObject model)
        {
            var e = ModelParts.BoundsOf(model).extents;
            var w = 2f * Mathf.Max(e.x, e.z);
            return w > 1e-3f ? w : 1f;
        }

        static uint Hash(long cell, uint salt)
        {
            ulong z = (ulong)cell * 0x9E3779B97F4A7C15UL + salt * 0xBF58476D1CE4E5B9UL + 0x94D049BB133111EBUL;
            z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL; z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
            return (uint)((z ^ (z >> 31)) >> 32);
        }

        static float Unit(long cell, uint salt) => Hash(cell, salt) / 4294967296f;

        public static long Key(int ix, int iz) => ((long)ix << 32) ^ (uint)iz;

        /// <summary>Where the rock of that square rests (Sim x, y), or null when the square holds none: the chance by how far beyond the circle it is.</summary>
        public Vec2? RockOf(int ix, int iz, in Place place)
        {
            var key = Key(ix, iz);
            var at = new Vec2((ix + 0.15f + 0.7f * Unit(key, 1)) * look.FieldCell, (iz + 0.15f + 0.7f * Unit(key, 2)) * look.FieldCell);
            var beyond = place.Radius > 0f ? (at - place.Middle).Length - place.Radius : 0f;   // cells beyond the circle: a look on the screen, not a share of the system's size
            if (beyond <= 0f) return null;
            var chance = look.FieldMax * Mathf.Clamp01(beyond / look.FieldFull);
            return Unit(key, 3) < chance ? at : (Vec2?)null;
        }

        /// <summary>One frame: the rocks round <paramref name="ship"/> (Sim x, y), at <paramref name="height"/> above the plane, <paramref name="clock"/> in seconds. A null <paramref name="place"/> draws none.</summary>
        public void Draw(Vec2 ship, Place? place, float height, float clock)
        {
            wanted.Clear();
            if (place.HasValue && pool.Length > 0)
            {
                var c = look.FieldCell;
                int x0 = Mathf.FloorToInt((ship.X - look.FieldReach) / c), x1 = Mathf.FloorToInt((ship.X + look.FieldReach) / c);
                int z0 = Mathf.FloorToInt((ship.Y - look.FieldReach) / c), z1 = Mathf.FloorToInt((ship.Y + look.FieldReach) / c);
                for (int ix = x0; ix <= x1; ix++)
                    for (int iz = z0; iz <= z1; iz++)
                    {
                        var rock = RockOf(ix, iz, place.Value);
                        if (!rock.HasValue || (rock.Value - ship).Length > look.FieldReach) continue;
                        wanted.Add(Key(ix, iz));
                    }
            }
            drop.Clear();
            foreach (var kv in held) if (!wanted.Contains(kv.Key)) drop.Add(kv.Key);
            foreach (var key in drop) { var slot = held[key]; pool[slot].gameObject.SetActive(false); free.Push(slot); held.Remove(key); }
            Shown = 0;
            if (!place.HasValue) return;
            foreach (var key in wanted)
            {
                if (!held.TryGetValue(key, out var slot))
                {
                    if (free.Count == 0) continue;   // the pool is full: this one waits
                    slot = free.Pop(); held[key] = slot; pool[slot].gameObject.SetActive(true);
                }
                int ix = (int)(key >> 32), iz = (int)(uint)key;
                var at = RockAt(ix, iz, place.Value, clock);
                var t = pool[slot];
                var edge = Mathf.Clamp01((look.FieldReach - (at - ship).Length) / (look.FieldReach * 0.25f));
                var size = look.FieldSize * (0.35f + 0.65f * Unit(key, 4)) * edge * edge;
                t.position = new Vector3(at.X, height, at.Y);
                t.localScale = Vector3.one * (Mathf.Max(size, 0.001f) / width[slot]);
                t.rotation = Quaternion.Euler(clock * (6f + 14f * Unit(key, 5)), Unit(key, 6) * 360f + clock * 9f, clock * (4f + 10f * Unit(key, 7)));
                Shown++;
            }
        }

        /// <summary>The rock of a square where it is now: its resting place and a loop of the drift's size.</summary>
        Vec2 RockAt(int ix, int iz, in Place place, float clock)
        {
            var key = Key(ix, iz);
            var rest = RockOf(ix, iz, place).GetValueOrDefault();
            var phase = Unit(key, 8) * 6.2831853f + clock * 6.2831853f / look.FieldPeriod;
            return rest + new Vec2(Mathf.Cos(phase), Mathf.Sin(phase * 0.8f)) * look.FieldDrift;
        }

        public void Destroy()
        {
            foreach (var t in pool) if (t) Scrap.Kill(t.gameObject);
            held.Clear();
        }
    }
}
