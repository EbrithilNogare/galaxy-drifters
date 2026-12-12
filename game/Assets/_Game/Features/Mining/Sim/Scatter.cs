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
        readonly int across, totalWeight, respawnTicks;
        readonly int[] counts;
        readonly List<int> due = new List<int>();   // the ticks new rocks are due, oldest first
        Rng rng;
        int target;

        public Scatter(OreField field, MiningTuning tuning, Store<Rock> rocks)
        {
            this.field = field; this.tuning = tuning; this.rocks = rocks;
            across = field.Across;
            counts = new int[across * across];
            foreach (var w in field.Weights) totalWeight += w;
            respawnTicks = (int)(field.RespawnSeconds * Simulation.TickRate + 0.5f);
        }

        /// <summary>The rocks in the field now (taken ones do not count).</summary>
        public int Target => target;

        /// <summary>Tick 1, after the fixed rocks exist: fills every sector up to its share.</summary>
        public void Populate(Simulation sim)
        {
            rng = new Rng(sim.Rng.State ^ 0x5DEECE66DUL);
            Recount(sim.World);
            for (int s = 0; s < counts.Length; s++)
                for (int tries = 0; counts[s] < field.PerSector && tries < 3 * field.PerSector; tries++)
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
        }

        int Recount(World world)
        {
            Array.Clear(counts, 0, counts.Length);
            int total = 0;
            for (int id = 1; id < world.NextId; id++)
            {
                if (!rocks.Has(id) || !world.Bodies.Has(id) || world.Pickups.Get(id).Taken != 0) continue;
                var s = SectorOf(world.Bodies.Get(id).Pos);
                if (s < 0) continue;   // a fixed rock outside the square is nobody's to replace
                counts[s]++;
                total++;
            }
            return total;
        }

        /// <summary>The sector a point is in, or -1 outside the square.</summary>
        int SectorOf(Vec2 p)
        {
            int ix = (int)Math.Floor((p.X + field.Half) / field.Sector), iy = (int)Math.Floor((p.Y + field.Half) / field.Sector);
            return ix < 0 || iy < 0 || ix >= across || iy >= across ? -1 : iy * across + ix;
        }

        /// <summary>One new rock in a random sector that has room (not full, and where a clear spot is found).</summary>
        bool Spawn(Simulation sim)
        {
            var open = 0;
            foreach (var c in counts) if (c < field.MaxPerSector) open++;
            for (int tries = 0; open > 0 && tries < 6; tries++)
            {
                int pick = rng.Next(open), s = 0;
                for (; s < counts.Length; s++) if (counts[s] < field.MaxPerSector && pick-- == 0) break;
                if (Place(sim, s)) { counts[s]++; return true; }
            }
            return false;
        }

        /// <summary>Makes a rock at a random clear spot of sector <paramref name="s"/> (a few tries); false when none was clear.</summary>
        bool Place(Simulation sim, int s)
        {
            var world = sim.World;
            float x0 = -field.Half + (s % across) * field.Sector, y0 = -field.Half + (s / across) * field.Sector;
            for (int attempt = 0; attempt < 12; attempt++)
            {
                var at = new Vec2(x0 + rng.Range(0, field.Sector), y0 + rng.Range(0, field.Sector));
                if (!Clear(world, at)) continue;
                var rich = field.RichMin + (field.RichMax - field.RichMin) * rng.NextFloat();
                var cells = tuning.CellsAtX1 * rich;
                var ore = field.Ores[0];
                var roll = rng.Next(totalWeight);
                for (int i = 0; i < field.Ores.Length; i++) { roll -= field.Weights[i]; if (roll < 0) { ore = field.Ores[i]; break; } }
                var id = world.Create();
                world.Bodies.Set(id, Body.At(at));
                rocks.Set(id, new Rock { Ore = ore, Left = (int)(tuning.PerRock * rich + 0.5f), Cells = cells });
                world.Pickups.Set(id, new Pickup { Radius = cells / 2f });
                return true;
            }
            return false;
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
                if (rocks.Has(id) && world.Pickups.Get(id).Taken == 0 && d < field.RockGap) return false;
            }
            return true;
        }
    }
}
