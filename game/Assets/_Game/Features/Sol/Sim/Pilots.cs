using System;
using System.Collections.Generic;
using GD.Core.Sim;
using GD.Data;

namespace GD.Features.Sol.Sim
{
    /// <summary>A neutral NPC pilot (docs/design/03-universe-zones.md → NPC pilots), Sol's component: it flies from point to point round the station,
    /// rests there for a while and picks the next point with the Sim's seeded random. It is not a Core <see cref="Ship"/> on purpose: Flight
    /// flies every Ship by commands, these fly themselves (inside the Sim step, no commands, so a replay has nothing to record).</summary>
    public struct Pilot
    {
        /// <summary>The ship class, an id of data/ships.json: its model and its top speed.</summary>
        public string Class;
        /// <summary>The point it flies to (while <see cref="Wait"/> is 0), and the ticks it still rests, and the ticks of this flight so far.</summary>
        public Vec2 Target;
        public int Wait, Leg;
        /// <summary>Where the nose points, radians from east toward north, in -π to π; <see cref="PrevHeading"/> one tick earlier (the View turns the model between the two).</summary>
        public float Heading, PrevHeading;
        /// <summary>What it is doing: <see cref="Wander"/> (a pilot of the station's rounds) or, for traffic, <see cref="Arriving"/>, <see cref="Docked"/>, <see cref="Leaving"/>, <see cref="Away"/>
        /// (docked and away it has no body: it is not in the system's space).</summary>
        public byte Mode;
        /// <summary>Its place in its list of data/systems.json and, for traffic, how many ships have come in that place before it (each trip is a new pilot with its own name).</summary>
        public int Slot, Trip;

        public const byte Wander = 0, Arriving = 1, Docked = 2, Leaving = 3, Away = 4;

        internal static ulong Hash(ulong h, in Pilot p) =>
            SimHash.Mix(SimHash.Mix(SimHash.Mix(SimHash.Mix(SimHash.Text(h, p.Class), SimHash.Bits(p.Target)), ((ulong)(uint)p.Wait << 32) | (uint)p.Leg),
                (SimHash.Bits(p.Heading) << 32) | SimHash.Bits(p.PrevHeading)), ((ulong)p.Mode << 56) | ((ulong)(uint)p.Slot << 24) | (uint)p.Trip);

        internal static void State(in Pilot p, Json e)
        {
            e.Add("pilot", Json.Of(p.Class ?? "")).Add("heading", SimHash.ToJson(p.Heading)).Add("dest", SimHash.ToJson(p.Target)).Add("wait", Json.Of(p.Wait));
            if (p.Mode != Wander) e.Add("trip", Json.Of(ModeName(p.Mode))).Add("trips", Json.Of(p.Trip));
        }

        static string ModeName(byte mode) => mode == Arriving ? "arriving" : mode == Docked ? "docked" : mode == Leaving ? "leaving" : "away";
    }

    /// <summary>A station on the play plane (Sol's component, next to Core's <see cref="Body"/> that holds its middle). Its model is an id under Art/Models.</summary>
    public struct Station
    {
        public string Model, Name;
        public float Cells;

        internal static ulong Hash(ulong h, in Station s) => SimHash.Mix(SimHash.Text(SimHash.Text(h, s.Model), s.Name), SimHash.Bits(s.Cells));

        internal static void State(in Station s, Json e) => e.Add("station", Json.Of(s.Model ?? "")).Add("cells", SimHash.ToJson(s.Cells));
    }

    /// <summary>Flies every <see cref="Pilot"/>; runs before Core's Motion, which moves the bodies. The velocity eases toward the wanted one (toward
    /// the point at the pilot's pace, slower near it), like Flight's: same feel, own rules. Never stuck: a pilot that has not arrived within
    /// <see cref="PilotTuning.LegMax"/> picks a new point.</summary>
    public sealed partial class Pilots : ISystem, IHasStores, ISaves
    {
        readonly Dictionary<string, float> topSpeed = new Dictionary<string, float>();   // cells per second, by ship class
        readonly PilotTuning t;
        readonly float arrive, turnFrom, legMax, waitMin, waitMax;
        readonly Vec2 centre;
        readonly float radius;
        /// <summary>The circle of the system (Core's <see cref="Place"/> as the player has it): nobody of the system is ever outside it, not even a pilot that chases you out (the rim is for the player, <c>Features/Rim</c>).</summary>
        readonly Place circle;
        readonly StarSystem system;
        readonly bool scenery;
        readonly Callsigns names;
        readonly Func<string, bool> friendly;
        Store<Pilot> pilots;
        Store<Station> stations;

        /// <param name="scenery">False: no station and no pilots are made (a bare world for tests of the core).</param>
        public Pilots(DataSet data, bool scenery = true)
        {
            foreach (var s in data.Get(Ships.Topic())) topSpeed[s.Id] = s.Speed / Ships.PixelsPerCell;
            PilotTuning tuning = null;
            foreach (var e in data.Get(PilotTuning.Topic())) if (e.Id == PilotTuning.Default) tuning = e;
            t = tuning ?? throw new DataException(new[] { $"pilotflight.json: no entry \"{PilotTuning.Default}\"" });
            system = SolFeature.Home(data);
            this.scenery = scenery;
            centre = system.PilotAt;
            circle = new Place { Middle = system.Middle, Radius = Chart.Radius(data, system) };
            radius = system.PilotArea;
            arrive = t.Arrive / Ships.PixelsPerCell;
            turnFrom = t.TurnFrom / Ships.PixelsPerCell;
            legMax = t.LegMax * Simulation.TickRate;
            waitMin = t.WaitMin; waitMax = t.WaitMax;
            names = Callsigns.Of(data);
            friendly = cls => Crew.FriendlyOf(data, cls);
            dock = system.Stations.Length > 0 ? system.Stations[0].At : system.PilotAt;
            dockRadius = system.Stations.Length > 0 ? system.Stations[0].Cells * t.DockShare : 4f;
        }

        /// <summary>Once: a Pilots flies one Simulation (it keeps that world's stores).</summary>
        public void AddStores(World world)
        {
            if (pilots != null) throw new InvalidOperationException("this Pilots already belongs to a Simulation: make one per Simulation (SolFeature.Systems)");
            pilots = world.AddStore<Pilot>(Pilot.Hash, Pilot.State);
            stations = world.AddStore<Station>(Station.Hash, Station.State);
            world.AddStore<Place>(Place.Hash, Place.State);   // Core's Place: the zone a ship is in (the lab's rate depends on it)
        }

        /// <summary>A point inside the pilots' area (the Sim's random: a point in the square, kept when it is in the circle, so no trigonometry is needed).</summary>
        public Vec2 Pick(Simulation sim)
        {
            for (int i = 0; i < 16; i++)
            {
                float x = sim.Rng.Range(-radius, radius), y = sim.Rng.Range(-radius, radius);
                if (x * x + y * y <= radius * radius) return centre + new Vec2(x, y);
            }
            return centre;
        }

        int Rest(Simulation sim) => (int)(sim.Rng.Range(waitMin, waitMax) * Simulation.TickRate);

        /// <summary>Puts the station and the pilots into the world: in the first tick, so that everything made before the first tick (the player, the
        /// bodies a scenario starts with) keeps its number and the feature can be removed without renumbering anything.</summary>
        void Populate(Simulation sim)
        {
            foreach (var s in system.Stations)
            {
                var id = sim.World.Create();
                sim.World.Bodies.Set(id, Body.At(s.At));
                stations.Set(id, new Station { Model = s.Model, Name = s.Name, Cells = s.Cells });
                sim.World.Docks.Set(id, new Dock { Radius = s.Cells / 2f, Name = s.Name });   // over the station a ship is docked: Trade and Garage open there (the HUD draws the same circle)
            }
            for (var slot = 0; slot < system.Pilots.Length; slot++)
            {
                var cls = system.Pilots[slot];
                var id = sim.World.Create();
                sim.World.Bodies.Set(id, Body.At(Pick(sim)));
                pilots.Set(id, new Pilot { Class = cls, Target = Pick(sim), Wait = Rest(sim), Heading = North, PrevHeading = North, Slot = slot });
                sim.World.Npcs.Set(id, Named(sim, id, new Npc { Class = cls }, 0, slot, 0));
            }
        }

        /// <summary>North, up the screen: where a ship's nose points before it has flown (the same as Flight's).</summary>
        const float North = 1.5707964f;

        /// <summary>The save's system is the one Sol lays out (the only one today).</summary>
        public void Save(Simulation sim, int player, SaveData into, long unixNow) => into.System = system.Id;

        /// <summary>A save from a system this game does not lay out, or from a point outside this one (<see cref="StarSystem.Far"/>: far out, float steps are lost and the ship could never fly back),
        /// starts at this system's start point (Core has put the ship at the saved position).</summary>
        public void Load(Simulation sim, int player, SaveData from, long unixNow)
        {
            var inside = from.X >= -StarSystem.Far && from.X <= StarSystem.Far && from.Y >= -StarSystem.Far && from.Y <= StarSystem.Far;
            if (from.System != system.Id || !inside) sim.World.Bodies.Set(player, Body.At(system.Start));
        }

        public void Tick(Simulation sim)
        {
            var world = sim.World;
            if (scenery && sim.Tick == 1) Populate(sim);
            if (scenery && sim.Tick == 2) ComeIn(sim);   // the traffic: after the first tick, so the things the first tick makes (the ore field) keep their numbers
            foreach (var c in sim.Commands) if (c.Type == WorldLoad.Name) load = WorldLoad.Factor(c);
            if (scenery && sim.Tick > 2) TickLoad(sim);
            foreach (var e in sim.Events.Items)
                if (e.Type == ShipEvents.Lost && world.Bodies.Has(e.Entity)) WakeAtStation(sim, e.Entity);
            for (int id = 1; id < world.NextId; id++)
            {
                if (!pilots.Has(id)) continue;
                ref var p = ref pilots.Get(id);
                if (p.Mode != Pilot.Wander) Travel(sim, id, ref p);
                else if (world.Bodies.Has(id)) Fly(sim, ref p, ref world.Bodies.Get(id), world.Npcs.Has(id) ? world.Npcs.Get(id) : default);
            }
        }

        void Fly(Simulation sim, ref Pilot p, ref Body b, in Npc npc)
        {
            var want = Vec2.Zero;
            var following = npc.Follow != 0 && sim.World.Bodies.Has(npc.Follow);
            if (following) want = Chase(circle.Inside(sim.World.Bodies.Get(npc.Follow).Pos) - b.Pos, npc.Keep, Top(p.Class) * t.Chase);   // the chase stops at the rim
            else if (p.Wait > 0) p.Wait--;
            else
            {
                var to = p.Target - b.Pos;
                var distance = to.Length;
                if (distance < arrive || ++p.Leg > legMax)
                {
                    p.Wait = Rest(sim);
                    p.Target = Pick(sim);
                    p.Leg = 0;
                }
                else want = Toward(p, b, t.Pace);
            }
            b.Vel += (want - b.Vel) * (t.Steer * Simulation.Dt);
            if (following) { KeepApart(ref b, sim.World.Bodies.Get(npc.Follow), npc.Keep * t.Gap); b.Pos = circle.Inside(b.Pos); }
            Turn(ref p, b);
        }

        /// <summary>The wanted velocity toward the pilot's point at that share of its top speed, slower near it so it settles there.</summary>
        Vec2 Toward(in Pilot p, in Body b, float pace)
        {
            var to = p.Target - b.Pos;
            var distance = to.Length;
            return distance < 1e-4f ? Vec2.Zero : to * (Math.Min(Top(p.Class) * pace, distance * t.Approach) / distance);
        }

        void Steer(ref Pilot p, ref Body b, Vec2 want)
        {
            b.Vel += (want - b.Vel) * (t.Steer * Simulation.Dt);
            Turn(ref p, b);
        }

        /// <summary>The nose follows the velocity (it stays where it is when the ship hardly moves).</summary>
        void Turn(ref Pilot p, in Body b)
        {
            p.PrevHeading = p.Heading;
            if (b.Vel.Length > turnFrom)
            {
                var off = Wrap(MathF.Atan2(b.Vel.Y, b.Vel.X) - p.Heading);
                p.Heading = Wrap(p.Heading + off * Math.Min(1f, Simulation.Dt * t.Turn));
            }
        }

        /// <summary>The wanted velocity of a pilot that follows someone <paramref name="to"/> away: toward them while farther than <paramref name="keep"/> (slowing down as it comes close,
        /// never faster than <paramref name="top"/>), backing off at half that speed when nearer, so it hovers at <paramref name="keep"/> and never sits on top of the one it follows.</summary>
        Vec2 Chase(Vec2 to, float keep, float top)
        {
            var distance = to.Length;
            var dir = distance < 1e-4f ? new Vec2(1f, 0f) : to * (1f / distance);
            var speed = Math.Max(-top * t.BackOff, Math.Min(top, (distance - keep) * t.Approach));
            return dir * speed;
        }

        /// <summary>No overlap, ever: where this tick's motion would leave the follower closer than <paramref name="gap"/> to the one it follows, it is moved out to exactly
        /// <paramref name="gap"/> (the other's own move counted, so a player flying into it pushes it ahead) and its velocity loses the part that closes in.</summary>
        static void KeepApart(ref Body b, in Body other, float gap)
        {
            var next = b.Pos + b.Vel * Simulation.Dt;
            var away = next - (other.Pos + other.Vel * Simulation.Dt);
            var distance = away.Length;
            if (distance >= gap) return;
            var dir = distance < 1e-4f ? new Vec2(1f, 0f) : away * (1f / distance);
            b.Pos += dir * (gap - distance);
            var rel = b.Vel - other.Vel;
            var closing = rel.X * dir.X + rel.Y * dir.Y;
            if (closing < 0f) b.Vel -= dir * closing;
        }

        /// <summary>The player's ship was lost: it wakes at the system's start point beside the station (docs/design/04-combat-death.md), standing still.</summary>
        void WakeAtStation(Simulation sim, int ship)
        {
            sim.Withdraw(Commands.MoveTo, ship);   // a walk-up the rules sent this tick would fly the woken ship back to where it was lost
            sim.World.Bodies.Get(ship) = Body.At(system.Start);
            sim.Emit(new Event(ShipEvents.Placed, ship, point: system.Start));
        }

        float Top(string shipClass) => shipClass != null && topSpeed.TryGetValue(shipClass, out var v) ? v
            : throw new InvalidOperationException($"pilots: no ship class \"{shipClass}\" in data/ships.json");

        static float Wrap(float a)
        {
            const float Tau = 2f * MathF.PI;
            a %= Tau;
            if (a > MathF.PI) a -= Tau;
            else if (a <= -MathF.PI) a += Tau;
            return a;
        }
    }
}
