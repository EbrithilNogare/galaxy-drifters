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

        public PilotTuning(Fields f)
        {
            Id = f.String("id"); Pace = Range(f, "pace", 0.05f, 1f); Chase = Range(f, "chase", 0.05f, 1f); Gap = Range(f, "gap", 0f, 1f); Steer = Rate(f, "steer"); Approach = Rate(f, "approach");
            Turn = Rate(f, "turn"); TurnFrom = Range(f, "turnFrom", 0f, 1000f); Arrive = Range(f, "arrive", 1f, 1000f);
            WaitMin = Range(f, "waitMin", 0f, 600f); WaitMax = Range(f, "waitMax", 0f, 600f); LegMax = Range(f, "legMax", 1f, 3600f);
            if (WaitMax < WaitMin) throw f.Bad("waitMax", $"is {WaitMax}, less than waitMin {WaitMin}");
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
