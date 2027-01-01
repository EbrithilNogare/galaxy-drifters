using GD.Core.Sim;

namespace GD.Features.Sol.Sim
{
    /// <summary>The traffic's turns at the opening of the station's deck (<see cref="HatchTuning"/>; a station without one: none of this runs). One ship uses it at a time. A ship that leaves stands still on the station's
    /// middle while the field opens and it climbs, then flies; one that comes in waits outside until the opening is free, flies over it and stays there until the field has closed over it. Both count down
    /// <see cref="Pilot.Wait"/>, from which the View draws how far they are (<see cref="Ride"/>). Only ships near the player do this: far ones dock and leave as at any other station.</summary>
    public sealed partial class Pilots
    {
        HatchTuning hatch;   // null: the station has no opening
        int user, called;    // this tick: the ship in the opening, and the one that comes in next (0: none)
        string flown;        // the class the player flew in the last tick
        const int Gone = 3 * Simulation.TickRate;   // ticks after which a ship that left is long past the opening (HatchTuning.Close is shorter)
        int keep;            // ticks the opening is still kept for the player's new ship

        void FindHatch()
        {
            var h = HatchTuning.Of(data);
            if (system.Stations.Length > 0 && h.Has(system.Stations[0].Model)) hatch = h;
        }

        /// <summary>Seconds a pilot has been using the opening of its station (0: its first tile opens), or -1 when it does not.</summary>
        public static float Ride(HatchTuning h, in Pilot p)
        {
            if (p.Mode == Pilot.Arriving && p.Wait > 0) return System.Math.Max(0f, h.Use - p.Wait * Simulation.Dt);
            if (p.Mode != Pilot.Leaving || p.Far) return -1f;
            var since = p.Wait > 0 ? System.Math.Max(0f, h.Ride - p.Wait * Simulation.Dt) : h.Ride + p.Leg * Simulation.Dt;
            return since < h.Use ? since : -1f;
        }

        /// <summary>Once a tick, before the ships move: who is in the opening, who comes in next (the nearest; it keeps its turn once it is inside the ring), and whether the player's new ship has it.</summary>
        void Turns(Simulation sim)
        {
            if (hatch == null) return;
            var world = sim.World;
            user = called = 0;
            var best = float.MaxValue;
            for (int id = 1; id < world.NextId; id++)
            {
                if (world.Lockers.Has(id) && world.Ships.Has(id) && world.Bodies.Has(id)) Keep(sim, id);
                if (!pilots.Has(id)) continue;
                ref var p = ref pilots.Get(id);
                if (p.Kind != CastKind.Traffic || p.Member < 0) continue;
                if (Ride(hatch, p) >= 0f) { user = id; continue; }
                if (p.Mode != Pilot.Arriving || p.Far || !world.Bodies.Has(id)) continue;
                var away = (world.Bodies.Get(id).Pos - dock).Length;
                if (away < best) { best = away; called = id; }
            }
        }

        /// <summary>The player has a new ship at the station (another class, or put there after a loss): the opening is its own for a while.</summary>
        void Keep(Simulation sim, int player)
        {
            var world = sim.World;
            var cls = world.Ships.Get(player).Class;
            var fresh = flown != cls;
            foreach (var e in sim.Events.Items) if (e.Type == ShipEvents.Lost && e.Entity == player) fresh = true;
            flown = cls;
            if (!Dock.At(world, world.Bodies.Get(player).Pos, out _)) { keep = 0; return; }
            if (fresh) keep = Simulation.Ticks(hatch.Keep);
            else if (keep > 0) keep--;
        }

        bool Free => user == 0 && keep == 0;

        /// <summary>A docked ship whose time is up: true when it must wait for its turn.</summary>
        bool MustWait(World world, in Pilot p) => hatch != null && p.Member >= 0 && Near(dock) && (!Free || called != 0 && (world.Bodies.Get(called).Pos - dock).Length < hatch.Ring);

        /// <summary>It leaves through the opening: it stands still until it has climbed out.</summary>
        void StartClimb(int id, ref Pilot p)
        {
            if (hatch == null || p.Member < 0 || !Near(dock)) return;
            p.Wait = Simulation.Ticks(hatch.Ride);
            user = id;
        }

        /// <summary>One tick of a ship near the player at a station with an opening: true when it stands in the opening or waits for it, and nothing else moves it.</summary>
        bool AtHatch(World world, int id, ref Pilot p, ref Body b)
        {
            if (hatch == null || p.Member < 0) return false;
            if (p.Mode == Pilot.Leaving)
            {
                if (p.Wait <= 0) return false;
                p.Wait--;
                b.Vel = Vec2.Zero;
                return true;
            }
            if (p.Mode != Pilot.Arriving || p.Far) return false;
            var away = (b.Pos - dock).Length;
            if (p.Wait > 0)
            {
                if (--p.Wait > 0) { p.PrevHeading = p.Heading; b.Vel += (Toward(p, b, t.TripPace) - b.Vel) * (t.Steer * Simulation.Dt); return true; }   // it settles over the middle, its nose where it was
                Docked(id, ref p);
                world.Bodies.Remove(id);
                return true;
            }
            var mine = Free && called == id;
            if (mine && away < hatch.Over) { p.Wait = Simulation.Ticks(hatch.Use); user = id; return true; }
            if (mine || away > hatch.Ring * 2f) return false;
            Steer(ref p, ref b, Chase(dock - b.Pos, hatch.Ring, Top(p.Class) * t.TripPace));
            AddNear(id, p.Class);
            return true;
        }

        /// <summary>It is in the station: how long it stays, by its own seed.</summary>
        void Docked(int id, ref Pilot p)
        {
            var h = Callsigns.Seed(system.Id, Traffic, p.Slot, p.Trip * 2) + 7;
            p.Wait = Seconds(Callsigns.Next(ref h), t.DockMin, t.DockMax);
            p.Mode = Pilot.Docked;
            p.Leg = 0;
        }
    }
}
