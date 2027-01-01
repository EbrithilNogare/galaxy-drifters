using GD.Core.Sim;

namespace GD.Features.Sol.Sim
{
    /// <summary>The traffic of the system the player is in (decisions 2026-12-14: only that system is simulated, so it should feel busy): each traffic ship of the cast comes in from
    /// <see cref="StarSystem.TrafficFrom"/> cells away, flies to the station and docks there (it leaves the system's space: no body), undocks after a while, flies out and is gone; a while later the next
    /// ship of that place comes in, a new pilot with its own name. Every choice comes from the pilot's own seed (<see cref="Callsigns.Seed"/>), never the Sim's random.
    /// Each place keeps its entity, so nothing made later is renumbered by a ship coming or going. Far from the player it flies the same trips, its velocity set once a think.
    /// Nobody appears or vanishes near the player (<see cref="PilotTuning.Near"/>): a ship comes in at a point of the edge the player is not near (else it stays away a think longer), docks only inside the station,
    /// and one that leaves flies on outward while the player is near it. The edge lies beyond the near radius of a player at the station (the Pilots constructor checks it).</summary>
    public sealed partial class Pilots
    {
        const int Traffic = 1;   // the list of a pilot's seed: 0 the pilots and crews, 1 the traffic

        readonly Vec2 dock;
        readonly float dockRadius;

        /// <summary>One traffic ship of a place (the cast's traffic, and the load test's extra ones, whose places are past the traffic's count): on its way in or docked, by its own seed.</summary>
        int MakeTraffic(Simulation sim, string cls, int slot, int member)
        {
            var id = sim.World.Create();
            var h = Callsigns.Seed(system.Id, Traffic, slot, -1);
            var p = new Pilot { Class = cls, Slot = slot, Kind = CastKind.Traffic, Home = -1, Member = member, Heading = Heading.North, PrevHeading = Heading.North };
            sim.World.Npcs.Set(id, Named(sim, id, new Npc { Class = cls }, true, Traffic, slot, 0));
            var onTheWay = Callsigns.Next(ref h) < t.OnTheWay;
            var share = Callsigns.Next(ref h);
            var at = Vec2.Zero;
            if (onTheWay && FreeEdge(slot, 0, out var edge)) at = edge + (dock - edge) * (t.ComeInFrom + t.ComeInSpan * share);
            else onTheWay = false;
            if (onTheWay && !Near(at))   // a ship that would be on its way where the player is waits docked instead
            {
                p.Mode = Pilot.Arriving; p.Target = dock;
                p.Heading = p.PrevHeading = Heading.Of(dock - at);
                p.Far = !Near(at);
                sim.World.Bodies.Set(id, Body.At(at));
            }
            else { p.Mode = Pilot.Docked; p.Wait = Seconds(Callsigns.Next(ref h), t.DockMin, t.DockMax); }
            pilots.Set(id, p);
            return id;
        }

        /// <summary>One tick of a traffic ship: it flies to the station or away from it, waits docked or away, and moves on to the next part of its trip. Near the player it is steered every tick;
        /// far away only on its think ticks (where it is, whether it has arrived, a velocity toward its point).</summary>
        void Travel(Simulation sim, int id, ref Pilot p, bool think)
        {
            var world = sim.World;
            if (p.Mode == Pilot.Docked || p.Mode == Pilot.Away)
            {
                if (--p.Wait > 0) return;
                if (p.Mode == Pilot.Docked && MustWait(world, p)) { p.Wait = 1; return; }   // another ship is in the opening
                if (p.Mode == Pilot.Docked)   // undocks: from the station's middle out to a point on the edge
                {
                    p.Mode = Pilot.Leaving;
                    p.Target = Edge(p.Slot, p.Trip * 2 + 1);
                    world.Bodies.Set(id, Body.At(dock));
                    StartClimb(id, ref p);
                }
                else   // the next ship of this place comes in, a new pilot
                {
                    if (!FreeEdge(p.Slot, (p.Trip + 1) * 2, out var edge)) { p.Wait = thinkTicks; return; }   // every way in is near the player: away a think longer
                    p.Trip++;
                    p.Mode = Pilot.Arriving;
                    p.Target = dock;
                    world.Bodies.Set(id, Body.At(edge));
                    if (world.Npcs.Has(id)) world.Npcs.Set(id, p.Member < 0 ? Loaded(Named(sim, id, new Npc { Class = p.Class }, true, Traffic, p.Slot, p.Trip), id) : Named(sim, id, new Npc { Class = p.Class }, true, Traffic, p.Slot, p.Trip));   // no entry of the cast: the load test's
                }
                p.Heading = p.PrevHeading = Heading.Of(p.Target - world.Bodies.Get(id).Pos);
                p.Leg = 0;
                p.Far = !Near(world.Bodies.Get(id).Pos);
                return;
            }
            if (!world.Bodies.Has(id)) return;
            ref var b = ref world.Bodies.Get(id);
            if (AtHatch(world, id, ref p, ref b)) return;
            if (think) p.Far = !Near(b.Pos);
            if (p.Far && !think) return;
            p.Leg += p.Far ? thinkTicks : 1;
            var near = p.Mode != Pilot.Arriving ? arrive * t.LeaveReach : hatch != null && !p.Far && p.Member >= 0 ? 0f : dockRadius;   // into an opening it sinks (AtHatch)
            if ((p.Target - b.Pos).Length < near || p.Leg > legMax * t.TripLegs)   // there (or never getting there): it docks, or it has left the system
            {
                var docking = p.Mode == Pilot.Arriving;
                if (Near(b.Pos) && !(docking && (b.Pos - dock).Length <= dockRadius))   // the player would see it vanish: a ship leaving flies on outward, one that never got in tries again
                {
                    if (!docking) { var outward = p.Target - dock; var l = outward.Length; p.Target = circle.Inside(p.Target + (l < 1e-4f ? new Vec2(1f, 0f) : outward * (1f / l)) * (t.Near * 0.5f)); }
                    p.Leg = docking ? 0 : Gone;
                    return;
                }
                var h = Callsigns.Seed(system.Id, Traffic, p.Slot, p.Trip * 2 + (p.Mode == Pilot.Arriving ? 0 : 1)) + 7;
                p.Wait = p.Mode == Pilot.Arriving ? Seconds(Callsigns.Next(ref h), t.DockMin, t.DockMax) : Seconds(Callsigns.Next(ref h), t.AwayMin, t.AwayMax);
                p.Mode = p.Mode == Pilot.Arriving ? Pilot.Docked : Pilot.Away;
                p.Leg = 0;
                world.Bodies.Remove(id);
                return;
            }
            if (p.Far)
            {
                b.Vel = Toward(p, b, t.TripPace);
                if (b.Vel.Length > 1e-4f) p.Heading = p.PrevHeading = Heading.Of(b.Vel);
                return;
            }
            Steer(ref p, ref b, Toward(p, b, t.TripPace));
            AddNear(id, p.Class);
        }

        /// <summary>A point on the edge of the traffic's circle round the station, its own for each place, step of a trip and try (0 to 7).</summary>
        Vec2 Edge(int slot, int step, int attempt = 0)
        {
            var h = Callsigns.Seed(system.Id, Traffic + 1, slot, step);
            if (attempt > 0) h = SimHash.Mix(h, (ulong)attempt);
            var a = Callsigns.Next(ref h) * 2f * System.MathF.PI;
            return dock + new Vec2(System.MathF.Cos(a), System.MathF.Sin(a)) * system.TrafficFrom;
        }

        /// <summary>The first of eight edge points of that place and step that is not near the player; false when all of them are.</summary>
        bool FreeEdge(int slot, int step, out Vec2 edge)
        {
            for (int k = 0; k < 8; k++)
            {
                edge = Edge(slot, step, k);
                if (!Near(edge)) return true;
            }
            edge = default;
            return false;
        }

        /// <summary>The Npc of a pilot with the name and level of its seed when it is <paramref name="friendly"/> (a crew has neither). No two pilots of the system share a call sign: a name another pilot
        /// (not entity <paramref name="self"/>) flies under now is drawn again from the next seed, and after that many tries it takes the lowest number free.</summary>
        Npc Named(Simulation sim, int self, Npc n, bool friendly, int list, int slot, int trip)
        {
            if (!friendly) return n;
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

        static int Seconds(float share, float min, float max) => System.Math.Max(1, Simulation.Ticks(min + (max - min) * share));
    }
}
