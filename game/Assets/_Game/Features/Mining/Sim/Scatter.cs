using System;
using System.Collections.Generic;
using GD.Core.Sim;

namespace GD.Features.Mining.Sim
{
    /// <summary>Lays the system's ore field out and keeps it full (<see cref="OreField"/>). Part of <see cref="MiningSystem"/>: it makes rocks into Mining's own store. The field has two parts, the starter belt (a disc round the home station: the first dock)
    /// and the far field (the rest of the system's disc); each keeps its own number of rocks, so the rocks stay where they were laid out however many are taken. Some of them are kept at the work sites (<see cref="WorkSites"/>). Its random numbers come from its own
    /// <see cref="Rng"/>, started from the Sim's state without using it up, so the field is the same for the same seed and no other feature's random numbers move.</summary>
    sealed class Scatter
    {
        readonly OreField field;
        readonly MiningTuning tuning;
        readonly Store<Rock> rocks;
        readonly int totalWeight, respawnTicks;
        Disc disc;   // where the field lies: the system's circle, known in the first tick
        Vec2 home;   // the home station: the middle of the belt
        bool hasBelt;
        int beltCount, farCount, beltTarget, farTarget;
        readonly List<int> due = new List<int>();   // the ticks new rocks are due, oldest first
        readonly List<(Vec2 at, float radius)> standing = new List<(Vec2, float)>();   // the landmarks (Core's IFootprints): no rock under one, as at a station's edge
        readonly List<(Vec2 at, float radius)> sites = new List<(Vec2, float)>();   // the work sites named in the first tick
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

        /// <summary>Tick 1, after the fixed rocks exist: lays the field over the system's circle and fills the belt and the far field up to their share.</summary>
        public void Populate(Simulation sim)
        {
            var world = sim.World;
            disc = field.DiscIn(Circle(world));
            foreach (var s in sim.Systems) if (s is IFootprints marks) marks.Footprints(standing);
            for (int id = 1; id < world.NextId && !hasBelt; id++)
                if (world.Alive(id) && world.Docks.Has(id) && world.Bodies.Has(id)) { home = world.Bodies.Get(id).Pos; hasBelt = true; }
            beltTarget = hasBelt ? (int)Math.Round(field.Count * field.BeltShare) : 0;
            farTarget = field.Count - beltTarget;
            rng = new Rng(sim.Rng.State ^ 0x5DEECE66DUL);
            Recount(world);
            if (disc.Radius > 0f)
            {
                FillSites(sim);
                for (int tries = 0; beltCount < beltTarget && tries < 40 * beltTarget; tries++) if (Place(sim, true)) beltCount++;
                for (int tries = 0; farCount < farTarget && tries < 40 * farTarget; tries++) if (Place(sim, false)) farCount++;
            }
            Recount(world);
            target = beltCount + farCount;
        }

        /// <summary>The work sites of this tick's events, each filled up to its rocks (the fixed rocks in it count).</summary>
        void FillSites(Simulation sim)
        {
            if (field.Sites == null) return;
            foreach (var e in sim.Events.Items)
                if (e.Type == field.Sites.Event) sites.Add((e.Point, e.Value * field.Sites.Reach));
            foreach (var site in sites)
                for (int have = Within(sim.World, site.at, site.radius); have < field.Sites.Rocks; have++)
                {
                    var belt = !ReachesOut(site.at, site.radius);
                    if (!PlaceAt(sim, belt, site.at, site.radius)) break;
                    if (belt) beltCount++; else farCount++;
                }
        }

        /// <summary>Whether a site has ground outside the starter belt (its rocks are laid there, so the belt keeps its count).</summary>
        bool ReachesOut(Vec2 at, float radius) => !hasBelt || (at - home).Length + radius > field.BeltRadius + field.RockGap;

        /// <summary>The field's rocks within <paramref name="radius"/> of <paramref name="at"/>.</summary>
        int Within(World world, Vec2 at, float radius)
        {
            var n = 0;
            for (int id = 1; id < world.NextId; id++)
                if (InField(world, id) && (world.Bodies.Get(id).Pos - at).Length <= radius) n++;
            return n;
        }

        bool InField(World world, int id) => rocks.Has(id) && world.Bodies.Has(id) && world.Pickups.Get(id).Taken == 0 && !extraSet.Contains(id);

        /// <summary>Every tick: a rock that is gone (taken) is replaced after the delay in its own part of the field, somewhere with room.</summary>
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
            foreach (var (p, r) in standing) blockers.Add((p, r + field.ClearStation));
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

        /// <summary>Whether a point is in the starter belt.</summary>
        bool InBelt(Vec2 at) => hasBelt && (at - home).Length < field.BeltRadius;

        int Recount(World world)
        {
            beltCount = 0; farCount = 0;
            for (int id = 1; id < world.NextId; id++)
            {
                if (!InField(world, id)) continue;
                if (InBelt(world.Bodies.Get(id).Pos)) beltCount++; else farCount++;
            }
            return beltCount + farCount;
        }

        /// <summary>One new rock in the part of the field that is short of rocks (chosen by how many it lacks) at a clear spot: at a work site that is short of rocks when that part has one.</summary>
        bool Spawn(Simulation sim)
        {
            int lackBelt = Math.Max(0, beltTarget - beltCount), lackFar = Math.Max(0, farTarget - farCount);
            if (lackBelt + lackFar == 0) lackFar = 1;
            for (int tries = 0; tries < 6; tries++)
            {
                var belt = rng.Next(lackBelt + lackFar) < lackBelt;
                if (PlaceAtShortSite(sim, belt) || Place(sim, belt)) { if (belt) beltCount++; else farCount++; return true; }
            }
            return false;
        }

        bool PlaceAtShortSite(Simulation sim, bool belt)
        {
            foreach (var site in sites)
                if (Within(sim.World, site.at, site.radius) < field.Sites.Rocks && PlaceAt(sim, belt, site.at, site.radius)) return true;
            return false;
        }

        /// <summary>Makes a rock at a random clear spot of a site that lies in that part of the field; false when it found none (a site with no ground in the part finds none).</summary>
        bool PlaceAt(Simulation sim, bool belt, Vec2 middle, float radius)
        {
            var world = sim.World;
            for (int attempt = 0; attempt < 96; attempt++)
            {
                var at = middle + new Vec2(rng.Range(-radius, radius), rng.Range(-radius, radius));
                if ((at - middle).Length > radius || !disc.Holds(at) || InBelt(at) != belt || !Clear(world, at)) continue;
                Make(world, at, rng, true);
                return true;
            }
            return false;
        }

        /// <summary>Makes a rock at a random clear spot of the belt (a disc round the home station) or of the far field (the rest of the system's disc); a few tries, false when none was clear.</summary>
        bool Place(Simulation sim, bool belt)
        {
            var world = sim.World;
            var middle = belt ? home : disc.Middle;
            var half = belt ? field.BeltRadius : disc.Radius;
            for (int attempt = 0; attempt < 24; attempt++)
            {
                var at = middle + new Vec2(rng.Range(-half, half), rng.Range(-half, half));
                if (!disc.Holds(at) || InBelt(at) != belt || !Clear(world, at)) continue;
                Make(world, at, rng);
                return true;
            }
            return false;
        }

        /// <summary>A rock at <paramref name="at"/>: its richness and ore from <paramref name="random"/> (the field's own, or the load test's), or what the field's sites say <paramref name="atSite"/>.</summary>
        int Make(World world, Vec2 at, Rng random, bool atSite = false)
        {
            var own = atSite && field.Sites.Ore != null;
            var rich = own ? field.Sites.Rich : field.RichMin + (field.RichMax - field.RichMin) * random.NextFloat();
            float full = tuning.CellsAtX1 * rich, cells = full * field.Size;
            var ore = own ? field.Sites.Ore : field.Ores[0];
            var roll = own ? -1 : random.Next(totalWeight);
            for (int i = 0; roll >= 0 && i < field.Ores.Length; i++) { roll -= field.Weights[i]; if (roll < 0) { ore = field.Ores[i]; break; } }
            var id = world.Create();
            world.Bodies.Set(id, Body.At(at));
            rocks.Set(id, new Rock { Ore = ore, Left = (int)(tuning.PerRock * rich + 0.5f), Cells = cells, Full = full });
            world.Pickups.Set(id, new Pickup { Radius = cells / 2f });
            return id;
        }

        /// <summary>Not inside a dock or a landmark (and a margin), not on a ship, not on another rock.</summary>
        bool Clear(World world, Vec2 at)
        {
            foreach (var (p, r) in standing) if ((p - at).Length < r + field.ClearStation) return false;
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
