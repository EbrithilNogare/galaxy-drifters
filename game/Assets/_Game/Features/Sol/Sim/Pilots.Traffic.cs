using GD.Core.Sim;

namespace GD.Features.Sol.Sim
{
    /// <summary>The traffic of the system the player is in (decisions 2026-12-14: only that system is simulated, so it should feel busy): each ship of data/systems.json traffic comes in from
    /// <see cref="StarSystem.TrafficFrom"/> cells away, flies to the station and docks there (it leaves the system's space: no body), undocks after a while, flies out and is gone; a while later the next
    /// ship of that place comes in, a new pilot with its own name. Every choice comes from the pilot's own seed (<see cref="Callsigns.Seed"/>), never the Sim's random, so the station's other pilots fly as before.
    /// Each place keeps its entity, so nothing made later is renumbered by a ship coming or going.</summary>
    public sealed partial class Pilots
    {
        /// <summary>A ship has docked when it is this share of the station's width from its middle: it is over the station, so it vanishes into it.</summary>
        const float DockShare = 0.12f;
        const int Traffic = 1;   // the list of a pilot's seed: 0 the station's rounds, 1 the traffic

        readonly Vec2 dock;
        readonly float dockRadius;

        /// <summary>The traffic comes in: half of the ships are already on their way (somewhere between the edge and the station), the others docked for a while.</summary>
        void ComeIn(Simulation sim)
        {
            if (system.Stations.Length == 0) return;
            for (var slot = 0; slot < system.Traffic.Length; slot++) MakeTraffic(sim, system.Traffic[slot], slot);
        }

        /// <summary>One traffic ship of a place (<see cref="ComeIn"/>, and the load test's extra ones, whose places are past the end of the list): on its way in or docked, by its own seed.</summary>
        int MakeTraffic(Simulation sim, string cls, int slot)
        {
            var id = sim.World.Create();
            var h = Callsigns.Seed(system.Id, Traffic, slot, -1);
            var p = new Pilot { Class = cls, Slot = slot, Heading = North, PrevHeading = North };
            sim.World.Npcs.Set(id, Named(sim, id, new Npc { Class = cls }, Traffic, slot, 0));
            if (Callsigns.Next(ref h) < 0.5f)
            {
                var edge = Edge(slot, 0);
                var at = edge + (dock - edge) * (0.15f + 0.75f * Callsigns.Next(ref h));
                p.Mode = Pilot.Arriving; p.Target = dock;
                p.Heading = p.PrevHeading = Angle(dock - at);
                sim.World.Bodies.Set(id, Body.At(at));
            }
            else { p.Mode = Pilot.Docked; p.Wait = Seconds(Callsigns.Next(ref h), t.DockMin, t.DockMax); }
            pilots.Set(id, p);
            return id;
        }

        /// <summary>One tick of a traffic ship: it flies to the station or away from it, waits docked or away, and moves on to the next part of its trip.</summary>
        void Travel(Simulation sim, int id, ref Pilot p)
        {
            var world = sim.World;
            if (p.Mode == Pilot.Docked || p.Mode == Pilot.Away)
            {
                if (--p.Wait > 0) return;
                if (p.Mode == Pilot.Docked)   // undocks: from the station's middle out to a point on the edge
                {
                    p.Mode = Pilot.Leaving;
                    p.Target = Edge(p.Slot, p.Trip * 2 + 1);
                    world.Bodies.Set(id, Body.At(dock));
                }
                else   // the next ship of this place comes in, a new pilot
                {
                    p.Trip++;
                    p.Mode = Pilot.Arriving;
                    p.Target = dock;
                    var edge = Edge(p.Slot, p.Trip * 2);
                    world.Bodies.Set(id, Body.At(edge));
                    if (world.Npcs.Has(id)) world.Npcs.Set(id, p.Slot >= system.Traffic.Length ? Loaded(Named(sim, id, new Npc { Class = p.Class }, Traffic, p.Slot, p.Trip), id) : Named(sim, id, new Npc { Class = p.Class }, Traffic, p.Slot, p.Trip));   // a place past the list is the load test's
                }
                p.Heading = p.PrevHeading = Angle(p.Target - world.Bodies.Get(id).Pos);
                p.Leg = 0;
                return;
            }
            if (!world.Bodies.Has(id)) return;
            ref var b = ref world.Bodies.Get(id);
            var near = p.Mode == Pilot.Arriving ? dockRadius : arrive * 4f;
            if ((p.Target - b.Pos).Length < near || ++p.Leg > legMax * 4)   // there (or never getting there): it docks, or it has left the system
            {
                var h = Callsigns.Seed(system.Id, Traffic, p.Slot, p.Trip * 2 + (p.Mode == Pilot.Arriving ? 0 : 1)) + 7;
                p.Wait = p.Mode == Pilot.Arriving ? Seconds(Callsigns.Next(ref h), t.DockMin, t.DockMax) : Seconds(Callsigns.Next(ref h), t.AwayMin, t.AwayMax);
                p.Mode = p.Mode == Pilot.Arriving ? Pilot.Docked : Pilot.Away;
                p.Leg = 0;
                world.Bodies.Remove(id);
                return;
            }
            Steer(ref p, ref b, Toward(p, b, t.TripPace));
        }

        /// <summary>A point on the edge of the traffic's circle round the station, its own for each place and step of a trip.</summary>
        Vec2 Edge(int slot, int step)
        {
            var h = Callsigns.Seed(system.Id, Traffic + 1, slot, step);
            var a = Callsigns.Next(ref h) * 2f * System.MathF.PI;
            return dock + new Vec2(System.MathF.Cos(a), System.MathF.Sin(a)) * system.TrafficFrom;
        }

        /// <summary>The Npc of a pilot with the name and level of its seed; friendly when its class is (data/crews.json). No two pilots of the system share a call sign: a name another pilot
        /// (not entity <paramref name="self"/>) flies under now is drawn again from the next seed, and after that many tries it takes the lowest number free.</summary>
        Npc Named(Simulation sim, int self, Npc n, int list, int slot, int trip)
        {
            if (!friendly(n.Class)) return n;
            var seed = Callsigns.Seed(system.Id, list, slot, trip);
            var (name, level) = names.Pilot(seed);
            for (var k = 1; k < 8 && Taken(sim, self, name); k++) name = names.Pilot(SimHash.Mix(seed, (ulong)k)).name;
            var bare = name;
            for (var k = 2; Taken(sim, self, name); k++) name = bare + "-" + k.ToString(System.Globalization.CultureInfo.InvariantCulture);
            n.Name = name; n.Level = level; n.Friendly = true;
            return n;
        }

        static bool Taken(Simulation sim, int self, string name)
        {
            var world = sim.World;
            for (int id = 1; id < world.NextId; id++)
                if (id != self && world.Npcs.Has(id) && world.Npcs.Get(id).Name == name) return true;
            return false;
        }

        static int Seconds(float share, float min, float max) => System.Math.Max(1, (int)((min + (max - min) * share) * Simulation.TickRate));

        static float Angle(Vec2 v) => v.Length < 1e-4f ? North : System.MathF.Atan2(v.Y, v.X);
    }
}
