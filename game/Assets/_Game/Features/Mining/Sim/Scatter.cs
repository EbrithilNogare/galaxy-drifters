using System;
using System.Collections.Generic;
using GD.Core.Sim;

namespace GD.Features.Mining.Sim
{
    /// <summary>Lays the system's ore field out and keeps it full (<see cref="OreField"/>). Part of <see cref="MiningSystem"/>: it makes rocks into Mining's own store. Its random numbers come from its own
    /// <see cref="Rng"/>, started from the Sim's state without using it up, so the field is the same for the same seed and no other feature's random numbers move.</summary>
    sealed class Scatter
    {
        readonly OreField field;
        readonly MiningTuning tuning;
        readonly Store<Rock> rocks;
        readonly int totalWeight, respawnTicks;
        Disc disc;   // where the field lies: the system's circle, known in the first tick
        int[] counts = new int[0];
        bool[] used = new bool[0];   // the sectors of the grid that are in the field's disc
        readonly List<int> due = new List<int>();   // the ticks new rocks are due, oldest first
        Rng rng;
        int target;
        // the Debug menu's load test (WorldLoad): extra rocks made by the same rules, a few a tick, none of them counted in the field and none of them takeable
        readonly List<int> extras = new List<int>();
        readonly HashSet<int> extraSet = new HashSet<int>();
        readonly List<(Vec2 at, float radius)> blockers = new List<(Vec2, float)>();
        Rng loadRng;
        float load = 1f;

        public Scatter(OreField field, MiningTuning tuning, Store<Rock> rocks)
        {
            this.field = field; this.tuning = tuning; this.rocks = rocks;
            foreach (var w in field.Weights) totalWeight += w;
            respawnTicks = (int)(field.RespawnSeconds * Simulation.TickRate + 0.5f);
        }

        /// <summary>The rocks in the field now (taken ones do not count).</summary>
        public int Target => target;

        /// <summary>True for a rock the load test made: it is scenery for the test (the ship can fly to it, nothing is taken).</summary>
        public bool IsExtra(int rock) => extraSet.Contains(rock);

        /// <summary>The extra rocks standing now.</summary>
        public int Extras => extras.Count;

        /// <summary>The load test asks for the field <paramref name="factor"/> times as full (1: the normal field): <see cref="TickLoad"/> makes or removes the difference a few rocks a tick.</summary>
        public void SetLoad(float factor) => load = factor < 1f ? 1f : factor;

        /// <summary>The system's circle (Core's <see cref="GD.Core.Sim.Place"/> of any entity that has one: the feature that lays the system out writes it on the player), or none.</summary>
        static GD.Core.Sim.Place Circle(World world)
        {
            var places = world.Find<GD.Core.Sim.Place>();
            for (int id = 1; places != null && id < world.NextId; id++)
                if (places.Has(id) && places.Get(id).Radius > 0f) return places.Get(id);
            return default;
        }

        /// <summary>Tick 1, after the fixed rocks exist: lays the field over the system's circle and fills every sector up to its share.</summary>
        public void Populate(Simulation sim)
        {
            disc = field.DiscIn(Circle(sim.World));
            counts = new int[disc.Across * disc.Across];
            used = new bool[counts.Length];
            for (int s = 0; s < used.Length; s++) used[s] = disc.Uses(s % disc.Across, s / disc.Across);
            rng = new Rng(sim.Rng.State ^ 0x5DEECE66DUL);
            Recount(sim.World);
            for (int s = 0; s < counts.Length; s++)
                for (int tries = 0; used[s] && counts[s] < field.PerSector && tries < 3 * field.PerSector; tries++)
                    if (Place(sim, s)) counts[s]++;
            Recount(sim.World);
            target = 0;
            foreach (var c in counts) target += c;
        }

        /// <summary>Every tick: a rock that is gone (taken) is replaced after the delay somewhere else with room.</summary>
        public void Tick(Simulation sim)
        {
            if (rng == null) return;
            var alive = Recount(sim.World);
            while (alive + due.Count < target) due.Add(sim.Tick + respawnTicks);
            while (due.Count > 0 && due[0] <= sim.Tick)
            {
                if (Spawn(sim)) due.RemoveAt(0);
                else { due[0] = sim.Tick + Simulation.TickRate; break; }   // no room that is clear of everything just now: try again in a second
            }
            TickLoad(sim);
        }

        /// <summary>The extra rocks of the load test: up to <see cref="WorldLoad.PerTick"/> × 4 a tick are made (anywhere in the disc, clear of docks and ships, rocks may touch) or taken away until there are (load - 1) × the field's rocks.</summary>
        void TickLoad(Simulation sim)
        {
            var wanted = (int)Math.Round((load - 1f) * target);
            var world = sim.World;
            if (extras.Count > wanted)
            {
                for (int n = 0; n < WorldLoad.PerTick * 4 && extras.Count > wanted; n++)
                {
                    var id = extras[extras.Count - 1];
                    extras.RemoveAt(extras.Count - 1);
                    extraSet.Remove(id);
                    world.Destroy(id);
                }
                return;
            }
            if (extras.Count == wanted) return;
            if (disc.Radius <= 0f) return;   // no circle, no field: nowhere to put them
            loadRng = loadRng ?? new Rng(0x10AD7E57UL);
            blockers.Clear();   // what a rock must stay clear of, looked up once a tick
            for (int id = 1; id < world.NextId; id++)
            {
                if (!world.Alive(id) || !world.Bodies.Has(id)) continue;
                if (world.Docks.Has(id)) blockers.Add((world.Bodies.Get(id).Pos, world.Docks.Get(id).Radius + field.ClearStation));
                else if (world.Ships.Has(id)) blockers.Add((world.Bodies.Get(id).Pos, field.ClearShip));
            }
            for (int n = 0; n < WorldLoad.PerTick * 4 && extras.Count < wanted; n++)
            {
                var at = disc.Middle + new Vec2(loadRng.Range(-disc.Radius, disc.Radius), loadRng.Range(-disc.Radius, disc.Radius));
                if (!disc.Holds(at)) continue;
                var blocked = false;
                foreach (var (p, r) in blockers) if ((p - at).Length < r) { blocked = true; break; }
                if (blocked) continue;
                var id = Make(world, at, loadRng);
                extras.Add(id); extraSet.Add(id);
            }
        }

        int Recount(World world)
        {
            Array.Clear(counts, 0, counts.Length);
            int total = 0;
            for (int id = 1; id < world.NextId; id++)
            {
                if (!rocks.Has(id) || !world.Bodies.Has(id) || world.Pickups.Get(id).Taken != 0 || extraSet.Contains(id)) continue;
                var s = disc.SectorOf(world.Bodies.Get(id).Pos);
                if (s < 0) continue;   // a fixed rock outside the grid is nobody's to replace
                counts[s]++;
                total++;
            }
            return total;
        }

        /// <summary>One new rock in a random sector that has room (not full, and where a clear spot is found).</summary>
        bool Spawn(Simulation sim)
        {
            var open = 0;
            for (int s = 0; s < counts.Length; s++) if (used[s] && counts[s] < field.MaxPerSector) open++;
            for (int tries = 0; open > 0 && tries < 6; tries++)
            {
                int pick = rng.Next(open), s = 0;
                for (; s < counts.Length; s++) if (used[s] && counts[s] < field.MaxPerSector && pick-- == 0) break;
                if (Place(sim, s)) { counts[s]++; return true; }
            }
            return false;
        }

        /// <summary>Makes a rock at a random clear spot of sector <paramref name="s"/> (a few tries); false when none was clear.</summary>
        bool Place(Simulation sim, int s)
        {
            var world = sim.World;
            var corner = disc.Corner(s);
            float x0 = corner.X, y0 = corner.Y;
            for (int attempt = 0; attempt < 12; attempt++)
            {
                var at = new Vec2(x0 + rng.Range(0, field.Sector), y0 + rng.Range(0, field.Sector));
                if (!disc.Holds(at) || !Clear(world, at)) continue;
                Make(world, at, rng);
                return true;
            }
            return false;
        }

        /// <summary>A rock at <paramref name="at"/>: its richness and ore from <paramref name="random"/> (the field's own, or the load test's).</summary>
        int Make(World world, Vec2 at, Rng random)
        {
            var rich = field.RichMin + (field.RichMax - field.RichMin) * random.NextFloat();
            var cells = tuning.CellsAtX1 * rich;
            var ore = field.Ores[0];
            var roll = random.Next(totalWeight);
            for (int i = 0; i < field.Ores.Length; i++) { roll -= field.Weights[i]; if (roll < 0) { ore = field.Ores[i]; break; } }
            var id = world.Create();
            world.Bodies.Set(id, Body.At(at));
            rocks.Set(id, new Rock { Ore = ore, Left = (int)(tuning.PerRock * rich + 0.5f), Cells = cells });
            world.Pickups.Set(id, new Pickup { Radius = cells / 2f });
            return id;
        }

        /// <summary>Not inside a dock (and a margin), not on a ship, not on another rock.</summary>
        bool Clear(World world, Vec2 at)
        {
            for (int id = 1; id < world.NextId; id++)
            {
                if (!world.Alive(id) || !world.Bodies.Has(id)) continue;
                var d = (world.Bodies.Get(id).Pos - at).Length;
                if (world.Docks.Has(id) && d < world.Docks.Get(id).Radius + field.ClearStation) return false;
                if (world.Ships.Has(id) && d < field.ClearShip) return false;
                if (rocks.Has(id) && world.Pickups.Get(id).Taken == 0 && !extraSet.Contains(id) && d < field.RockGap) return false;
            }
            return true;
        }
    }
}
