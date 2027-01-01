using System;
using System.Collections.Generic;
using GD.Core.Sim;
using GD.Data;

namespace GD.Features.Sol.Sim
{
    /// <summary>A ship of the system's cast (docs/design/03-universe-zones.md → A living system), Sol's component: a pilot that patrols its sector, a crew that mines its part of the field, or traffic
    /// (it docks at the station and leaves). Near the player it is steered every tick and decides once a second; far away it only drifts round its home. It is not a Core <see cref="Ship"/> on purpose:
    /// Flight flies every Ship by commands, these fly themselves (inside the Sim step, no commands, so a replay has nothing to record).</summary>
    public struct Pilot
    {
        /// <summary>The ship class, an id of data/ships.json: its model and its top speed.</summary>
        public string Class;
        /// <summary>The point it flies to (while <see cref="Wait"/> is 0), and the ticks it still rests, and the ticks of this flight so far (a traveller: which stop of its route it flies to, 0 its home).</summary>
        public Vec2 Target;
        public int Wait, Leg;
        /// <summary>Where the nose points, radians from east toward north, in -π to π; <see cref="PrevHeading"/> one tick earlier (the View turns the model between the two).</summary>
        public float Heading, PrevHeading;
        /// <summary>What it is doing: <see cref="Wander"/> (a pilot or a crew round its home) or, for traffic, <see cref="Arriving"/>, <see cref="Docked"/>, <see cref="Leaving"/>, <see cref="Away"/>
        /// (docked and away it has no body: it is not in the system's space).</summary>
        public byte Mode;
        /// <summary>Its place among the pilots and crews (or among the traffic) of the cast, which seeds its name and its moves, and how many ships have come in that place before it
        /// (traffic: each trip is a new pilot; a pilot or crew: each time it came back after it was killed).</summary>
        public int Slot, Trip;
        /// <summary>Its kind (<see cref="CastKind"/>), its home (an index of the system's homes; -1 for traffic) and its entry of the cast (-1: made by the Debug menu's load test).</summary>
        public CastKind Kind;
        public int Home, Member;
        /// <summary>Beyond the near radius of the player (<see cref="PilotTuning.Near"/>): it only drifts round its home.</summary>
        public bool Far;
        /// <summary>Asleep (a cast entry with "asleep", Pilots.Sleep): it lies still where it was made; Core's <see cref="Npc.Asleep"/> keeps Combat from seeing for it. In the hash and the state only when set.</summary>
        public bool Asleep;
        /// <summary>Its own random (splitmix64, <see cref="Callsigns.Next"/>): every choice it makes comes from it, never from the Sim's random.</summary>
        public ulong Seed;

        public const byte Wander = 0, Arriving = 1, Docked = 2, Leaving = 3, Away = 4;

        internal static ulong Hash(ulong h, in Pilot p)
        {
            h = SimHash.Mix(SimHash.Mix(SimHash.Mix(SimHash.Mix(SimHash.Mix(SimHash.Mix(SimHash.Text(h, p.Class), SimHash.Bits(p.Target)), ((ulong)(uint)p.Wait << 32) | (uint)p.Leg),
                (SimHash.Bits(p.Heading) << 32) | SimHash.Bits(p.PrevHeading)), ((ulong)p.Mode << 56) | ((ulong)(uint)p.Slot << 24) | (uint)p.Trip),
                ((ulong)p.Kind << 56) | ((ulong)(p.Far ? 1 : 0) << 48) | ((ulong)(ushort)p.Home << 32) | (uint)p.Member), p.Seed);
            return p.Asleep ? SimHash.Mix(h, 1UL) : h;   // mixed only when set: a game with no sleeper hashes as before
        }

        internal static void State(in Pilot p, Json e)
        {
            e.Add("pilot", Json.Of(p.Class ?? "")).Add("kind", Json.Of(p.Kind == CastKind.Crew ? "crew" : p.Kind == CastKind.Traffic ? "traffic" : p.Kind == CastKind.Traveller ? "traveller" : "pilot"))
                .Add("heading", SimHash.ToJson(p.Heading)).Add("dest", SimHash.ToJson(p.Target)).Add("wait", Json.Of(p.Wait));
            if (p.Far) e.Add("far", Json.Of(true));
            if (p.Asleep) e.Add("asleep", Json.Of(true));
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

    /// <summary>The cast of the system (Sol's component, on one entity made at the end of the second tick): for each entry of the cast its ship now (0: killed, waiting to come back),
    /// the tick it may come back, and how many times it has.</summary>
    public struct Roster
    {
        public int[] Ship, Back, Lives;

        internal static ulong Hash(ulong h, in Roster r)
        {
            for (int i = 0; i < r.Ship.Length; i++) h = SimHash.Mix(h, ((ulong)(uint)r.Ship[i] << 32) | (uint)r.Back[i]) ^ (ulong)(uint)r.Lives[i];
            return h;
        }

        internal static void State(in Roster r, Json e)
        {
            var away = 0;
            foreach (var s in r.Ship) if (s == 0) away++;
            e.Add("cast", Json.Of(r.Ship.Length)).Add("away", Json.Of(away));
        }
    }

    /// <summary>Flies the whole cast (<see cref="Pilot"/>); runs before Core's Motion, which moves the bodies. Near the player the velocity eases toward the wanted one (toward the point at the
    /// pilot's pace, slower near it), like Flight's: same feel, own rules; far away it is set once a think (<see cref="Drift"/>). Never stuck: a pilot that has not arrived within
    /// <see cref="PilotTuning.LegMax"/> picks a new point.</summary>
    public sealed partial class Pilots : ISystem, IHasStores, ISaves
    {
        readonly ShipSpeeds speeds;   // the speed of a class with a standard engine in every slot: what the pilots fly at (a share of it: pilotflight.json)
        float engines = 1f;   // what the place leaves of the top speed of the ship whose turn it is (a hot system: Core's Conditions)
        readonly Dictionary<string, float> length = new Dictionary<string, float>();     // cells, by ship class
        readonly PilotTuning t;
        readonly float arrive, turnFrom, legMax, waitMin, waitMax, near2, wake2;
        readonly bool sleepy;   // some of the cast sleeps (Pilots.Sleep)
        readonly int thinkTicks, respawnTicks;
        /// <summary>The circle of the system (Core's <see cref="Place"/> as the player has it): nobody of the system is ever outside it, not even a pilot that chases you out (the rim is for the player, <c>Features/Rim</c>).</summary>
        readonly Place circle;
        readonly StarSystem system;
        readonly CastMember[] cast;   // the system's cast, then its lone enemies (Pilots.Lone)
        Home[] homes;                 // the system's homes, then the lone enemies' (made in the first tick)
        readonly bool scenery;
        readonly Callsigns names;
        Store<Pilot> pilots;
        Store<Station> stations;
        Store<Roster> rosters;

        /// <param name="system">The star system this Sim lays out (<see cref="SolFeature.Entry"/>): the only one simulated.</param>
        /// <param name="scenery">False: no station and no pilots are made (a bare world for tests of the core).</param>
        public Pilots(DataSet data, StarSystem system, bool scenery = true)
        {
            foreach (var s in data.Get(Ships.Topic())) { length[s.Id] = s.Length; }
            speeds = new ShipSpeeds(data);
            PilotTuning tuning = null;
            foreach (var e in data.Get(PilotTuning.Topic())) if (e.Id == PilotTuning.Default) tuning = e;
            t = tuning ?? throw new DataException(new[] { $"pilotflight.json: no entry \"{PilotTuning.Default}\"" });
            var crews = Crew.Problems(data);
            if (crews.Count > 0) throw new DataException(crews.ToArray());
            this.system = system; this.data = data;
            cast = system.AllCast();
            homes = new Home[system.Homes.Length + system.LoneCount];
            Array.Copy(system.Homes, homes, system.Homes.Length);
            this.scenery = scenery;
            circle = new Place { Middle = system.Middle, Radius = Chart.Radius(data, system) };
            arrive = t.Arrive / Ships.PixelsPerCell;
            turnFrom = t.TurnFrom / Ships.PixelsPerCell;
            legMax = t.LegMax * Simulation.TickRate;
            waitMin = t.WaitMin; waitMax = t.WaitMax;
            near2 = t.Near * t.Near;
            wake2 = t.WakeRange * t.WakeRange;
            foreach (var m in cast) if (m.Asleep) sleepy = true;
            thinkTicks = Math.Max(1, Simulation.Ticks(t.Think));
            respawnTicks = Simulation.Ticks(t.RespawnMinutes * 60f);
            names = Callsigns.Of(data);
            dock = system.Stations.Length > 0 ? system.Stations[0].At : system.Start;
            dockRadius = system.Stations.Length > 0 ? system.Stations[0].Cells * t.DockShare : 4f;
            foreach (var h in system.Homes)
                if ((h.At - circle.Middle).Length + h.Radius > circle.Radius)
                    throw new DataException(new[] { $"systems.json: {system.Id} home \"{h.Id}\" reaches beyond the system's circle ({circle.Radius:0} cells round the star): nobody of the system lives outside it" });
            if (system.TrafficCount > 0 && system.Stations.Length > 0 && system.TrafficFrom < t.Near + system.Stations[0].Cells)
                throw new DataException(new[] { $"systems.json: {system.Id} trafficFrom {system.TrafficFrom} is less than pilotflight.json near {t.Near} plus the station's {system.Stations[0].Cells} cells: traffic would come and go where a player at the station sees it" });
            Places();
            CheckLone();
            FindHatch();
        }

        /// <summary>The system this Sim lays out.</summary>
        public StarSystem Current => system;

        /// <summary>Once: a Pilots flies one Simulation (it keeps that world's stores).</summary>
        public void AddStores(World world)
        {
            if (pilots != null) throw new InvalidOperationException("this Pilots already belongs to a Simulation: make one per Simulation (SolFeature.Systems)");
            pilots = world.AddStore<Pilot>(Pilot.Hash, Pilot.State);
            stations = world.AddStore<Station>(Station.Hash, Station.State);
            rosters = world.AddStore<Roster>(Roster.Hash, Roster.State);
            world.AddStore<Place>(Place.Hash, Place.State);   // Core's Place: the zone a ship is in (the lab's rate depends on it)
        }

        /// <summary>The save says which system the pilot is in. The cast is not saved: a loaded game starts with the whole cast at home.</summary>
        public void Save(Simulation sim, int player, SaveData into, long unixNow) { into.System = system.Id; into.Home = home; }

        /// <summary>A save from another system than the one this Sim lays out (it names one the data has not: <see cref="SolFeature.SystemFor"/> gave the start system), or from a point outside this one (<see cref="StarSystem.Far"/>: far out, float steps are lost and the ship could never fly back),
        /// starts at this system's start point (Core has put the ship at the saved position).</summary>
        public void Load(Simulation sim, int player, SaveData from, long unixNow)
        {
            home = from.Home ?? "";
            var inside = from.X >= -StarSystem.Far && from.X <= StarSystem.Far && from.Y >= -StarSystem.Far && from.Y <= StarSystem.Far;
            if ((from.System.Length > 0 && from.System != system.Id) || !inside) sim.World.Bodies.Set(player, Body.At(system.Start));
        }

        public void Tick(Simulation sim)
        {
            var world = sim.World;
            if (scenery && sim.Tick == 1) Populate(sim);
            if (scenery && sim.Tick == 2) ComeIn(sim);   // the traffic and the rest of the cast: after the first tick, so the things the first tick makes (the ore field) keep their numbers
            foreach (var c in sim.Commands) if (c.Type == WorldLoad.Name) load = WorldLoad.Factor(c);
            if (scenery && sim.Tick > 2) TickLoad(sim);
            foreach (var e in sim.Events.Items)
                if (e.Type == ShipEvents.Lost && world.Bodies.Has(e.Entity)) Wake(sim, e.Entity);
            TrackDock(world);
            Gather(world);
            Roll(sim);
            if (sleepy) Rouse(world);
            nearCount = 0;
            Turns(sim);
            for (int id = 1; id < world.NextId; id++)
            {
                if (!pilots.Has(id)) continue;
                ref var p = ref pilots.Get(id);
                engines = Conditions.SpeedOf(world, id);
                var think = (sim.Tick + id) % thinkTicks == 0;   // each ship thinks once a second, spread over the ticks by its number
                if (p.Mode != Pilot.Wander) Travel(sim, id, ref p, think);
                else if (world.Bodies.Has(id)) Fly(sim, id, ref p, ref world.Bodies.Get(id), think);
            }
            PushApart(world);
        }

        /// <summary>One tick of a pilot or crew: a chase while it follows someone (Combat asks it to), else near the player it steers every tick toward its point and decides on a think tick,
        /// far away it only drifts.</summary>
        void Fly(Simulation sim, int id, ref Pilot p, ref Body b, bool think)
        {
            var world = sim.World;
            if (p.Asleep) { Doze(id, ref p, ref b, think); return; }
            var npc = world.Npcs.Has(id) ? world.Npcs.Get(id) : default;
            if (npc.Follow != 0 && world.Bodies.Has(npc.Follow))
            {
                p.Far = false;
                if (npc.Steered)
                {
                    npc.Obey(ref b, t.Steer);
                    b.Pos = circle.Inside(b.Pos);
                    Turn(ref p, b);
                    if (npc.Course == Vec2.Zero) AddNear(id, p.Class);   // one that rams is pushed aside by nobody
                    return;
                }
                var want = Chase(circle.Inside(world.Bodies.Get(npc.Follow).Pos) - b.Pos, npc.Keep, Top(p.Class) * t.Chase);   // the chase stops at the rim
                b.Vel += (want - b.Vel) * (t.Steer * Simulation.Dt);
                KeepApart(ref b, world.Bodies.Get(npc.Follow), npc.Keep * t.Gap);
                b.Pos = circle.Inside(b.Pos);
                Turn(ref p, b);
                AddNear(id, p.Class);
                return;
            }
            if (think) p.Far = !Near(b.Pos);
            if (p.Kind == CastKind.Traveller) { Journey(id, ref p, ref b, think); return; }
            if (p.Far) { if (think) Drift(sim, ref p, ref b); return; }
            if (p.Wait > 0) p.Wait--;
            else if (think && ((p.Target - b.Pos).Length < arrive || p.Leg > legMax)) Decide(sim, ref p, b);
            else p.Leg++;
            Steer(ref p, ref b, p.Wait > 0 ? Vec2.Zero : Toward(p, b, t.Pace));
            AddNear(id, p.Class);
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
            Heading.Follow(ref p.PrevHeading, ref p.Heading, b.Vel, t.Turn, turnFrom);
        }

        /// <summary>The wanted velocity of a pilot that follows someone <paramref name="to"/> away: toward them while farther than <paramref name="keep"/> (slowing down as it comes close,
        /// never faster than <paramref name="top"/>), backing off at <see cref="PilotTuning.BackOff"/> of that speed when nearer, so it hovers at <paramref name="keep"/> and never sits on top of the one it follows.</summary>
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

        /// <summary>The player's ship was lost: it wakes docked in the middle of the station (docs/design/04-combat-death.md), so the Garage can repair at once, standing still; in a system without one at its start point (<see cref="dock"/>).</summary>
        void WakeAtStation(Simulation sim, int ship)
        {
            sim.Withdraw(Commands.MoveTo, ship);   // a walk-up the rules sent this tick would fly the woken ship back to where it was lost
            sim.World.Bodies.Get(ship) = Body.At(dock);
            sim.Emit(new Event(ShipEvents.Placed, ship, point: dock));
        }

        /// <summary>The top speed of the ship whose turn it is in <see cref="Tick"/>.</summary>
        float Top(string shipClass) => speeds.Knows(shipClass) ? speeds.Cells(shipClass) * engines
            : throw new InvalidOperationException($"pilots: no ship class \"{shipClass}\" in data/ships.json");
    }
}
