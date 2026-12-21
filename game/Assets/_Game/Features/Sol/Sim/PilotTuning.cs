using GD.Core.Sim;
using GD.Data;

namespace GD.Features.Sol.Sim
{
    /// <summary>How the Earth pilots fly, data/pilotflight.json (one entry, "default"). Rates are per second; distances and speeds in Full HD pixels like
    /// the ships' speed (<see cref="Ships.PixelsPerCell"/>), times in seconds. Pilots fly like the player's Nano does (flight.json), a little more lazily.</summary>
    public sealed class PilotTuning : IEntry
    {
        public const string Default = "default";

        public string Id { get; }
        /// <summary>Share of the ship class's top speed a pilot cruises at (0 to 1).</summary>
        public float Pace { get; }
        /// <summary>Share of the top speed a pilot flies at when it follows someone (an angry pilot chasing the player: <see cref="Npc.Follow"/>), 0 to 1.</summary>
        public float Chase { get; }
        /// <summary>A pilot that follows someone never comes closer than this share of the distance it was asked to keep (<see cref="Npc.Keep"/>), 0 to 1: it is pushed out at once, even when the player flies into it.</summary>
        public float Gap { get; }
        /// <summary>How fast the velocity turns into the wanted one.</summary>
        public float Steer { get; }
        /// <summary>Near the point the wanted speed is distance × this, so the pilot slows down and settles on it.</summary>
        public float Approach { get; }
        /// <summary>How fast the nose follows the velocity.</summary>
        public float Turn { get; }
        /// <summary>Slower than this (px per second) the nose stays where it is.</summary>
        public float TurnFrom { get; }
        /// <summary>Closer than this (px) the pilot has arrived.</summary>
        public float Arrive { get; }
        /// <summary>A pilot rests at a point for a time between these (seconds), then picks the next point.</summary>
        public float WaitMin { get; }
        public float WaitMax { get; }
        /// <summary>A flight that takes longer than this (seconds) is given up for a new point, so no pilot is ever stuck.</summary>
        public float LegMax { get; }
        /// <summary>Traffic (ships that come in, dock and leave): the share of the top speed it flies at, how long it stays docked at the station and how long after one leaves the next one comes (seconds, between each pair).</summary>
        public float TripPace { get; }
        public float DockMin { get; }
        public float DockMax { get; }
        public float AwayMin { get; }
        public float AwayMax { get; }
        /// <summary>A traffic ship has docked when it is this share of the station's width from its middle (it is over the station, so it vanishes into it); a ship coming in or at the start is on its way with the chance <see cref="OnTheWay"/>
        /// (else docked already), at a place between <see cref="ComeInFrom"/> and <see cref="ComeInFrom"/> + <see cref="ComeInSpan"/> of the way from the edge to the station. A ship that leaves is gone <see cref="LeaveReach"/> arrive distances from its point on the edge,
        /// and one that never gets there gives up after <see cref="TripLegs"/> times <see cref="LegMax"/>.</summary>
        public float DockShare { get; }
        public float OnTheWay { get; }
        public float ComeInFrom { get; }
        public float ComeInSpan { get; }
        public float LeaveReach { get; }
        public float TripLegs { get; }
        /// <summary>A pilot that follows someone and is nearer than it should keep backs off at this share of its top speed.</summary>
        public float BackOff { get; }
        /// <summary>The living system (docs/design/03-universe-zones.md → A living system). A member of the cast within <see cref="Near"/> cells of the player (about two screens at the furthest zoom, data/camera.json zoomMax)
        /// decides every <see cref="Think"/> seconds and is steered every tick; a farther one only drifts round its home on a circle of <see cref="Drift"/> of the home's radius, its velocity set once a <see cref="Think"/>.
        /// A killed one comes back at its home after <see cref="RespawnMinutes"/>, never within <see cref="Near"/> of the player. A crew mining a rock hovers <see cref="MineGap"/> cells from it.
        /// Two ships closer than <see cref="PushGap"/> × their mean length are pushed apart at <see cref="Push"/> × the overlap per second.</summary>
        public float Near { get; }
        public float Think { get; }
        public float RespawnMinutes { get; }
        public float Drift { get; }
        public float MineGap { get; }
        public float PushGap { get; }
        public float Push { get; }
        /// <summary>Lone enemies (a system's encounters; cells): the radius of the small home each patrols round its spot, how far beyond a station's circle and from the start point a spot lies, and the least between two spots (they are alone).</summary>
        public float LoneHome { get; }
        public float LoneStation { get; }
        public float LoneStart { get; }
        public float LoneApart { get; }
        /// <summary>A sleeping crew (a cast entry with "asleep") wakes, with the others of its home, when a ship is this close (cells): well under any foe's sensors, so it is the player who decides to come this near.</summary>
        public float WakeRange { get; }

        public PilotTuning(Fields f)
        {
            Id = f.String("id"); Pace = Range(f, "pace", 0.05f, 1f); Chase = Range(f, "chase", 0.05f, 1f); Gap = Range(f, "gap", 0f, 1f); Steer = Rate(f, "steer"); Approach = Rate(f, "approach");
            Turn = Rate(f, "turn"); TurnFrom = Range(f, "turnFrom", 0f, 1000f); Arrive = Range(f, "arrive", 1f, 1000f);
            WaitMin = Range(f, "waitMin", 0f, 600f); WaitMax = Range(f, "waitMax", 0f, 600f); LegMax = Range(f, "legMax", 1f, 3600f);
            TripPace = Range(f, "tripPace", 0.05f, 1f); DockMin = Range(f, "dockMin", 0f, 3600f); DockMax = Range(f, "dockMax", 0f, 3600f); AwayMin = Range(f, "awayMin", 0f, 3600f); AwayMax = Range(f, "awayMax", 0f, 3600f);
            DockShare = Range(f, "dockShare", 0.01f, 1f); OnTheWay = Range(f, "onTheWay", 0f, 1f); ComeInFrom = Range(f, "comeInFrom", 0f, 1f); ComeInSpan = Range(f, "comeInSpan", 0f, 1f);
            LeaveReach = Range(f, "leaveReach", 1f, 100f); TripLegs = Range(f, "tripLegs", 1f, 100f); BackOff = Range(f, "backOff", 0f, 1f);
            Near = Range(f, "near", 100f, 2000f); Think = Range(f, "think", 0.1f, 10f); RespawnMinutes = Range(f, "respawnMinutes", 0.1f, 120f); Drift = Range(f, "drift", 0.1f, 1f);
            MineGap = Range(f, "mineGap", 0f, 50f); PushGap = Range(f, "pushGap", 0f, 3f); Push = Rate(f, "push");
            LoneHome = Range(f, "loneHome", 10f, 100f); LoneStation = Range(f, "loneStation", 0f, 1000f); LoneStart = Range(f, "loneStart", 0f, 2000f); LoneApart = Range(f, "loneApart", 0f, 2000f);
            WakeRange = Range(f, "wakeRange", 1f, 100f);
            if (ComeInFrom + ComeInSpan > 1f) throw f.Bad("comeInSpan", $"is {ComeInSpan}: comeInFrom {ComeInFrom} + comeInSpan must stay within the way, 1");
            if (WaitMax < WaitMin) throw f.Bad("waitMax", $"is {WaitMax}, less than waitMin {WaitMin}");
            if (DockMax < DockMin) throw f.Bad("dockMax", $"is {DockMax}, less than dockMin {DockMin}");
            if (AwayMax < AwayMin) throw f.Bad("awayMax", $"is {AwayMax}, less than awayMin {AwayMin}");
        }

        /// <summary>A rate per second above 0 and below one tick's worth (30): faster would overshoot inside a single tick.</summary>
        static float Rate(Fields f, string name)
        {
            var v = f.Float(name);
            return v > 0 && v < Simulation.TickRate ? v : throw f.Bad(name, $"is {v}, a rate per second must be above 0 and below {Simulation.TickRate}");
        }

        static float Range(Fields f, string name, float min, float max)
        {
            var v = f.Float(name);
            return v >= min && v <= max ? v : throw f.Bad(name, $"is {v}, must be {min} to {max}");
        }

        public static Topic<PilotTuning> Topic() => new Topic<PilotTuning>("pilotflight", f => new PilotTuning(f));
    }
}
