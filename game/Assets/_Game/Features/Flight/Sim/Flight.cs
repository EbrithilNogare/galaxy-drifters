using GD.Core.Sim;
using GD.Data;

namespace GD.Features.Flight.Sim
{
    /// <summary>The flight feature (docs/design/05-energy-flight.md → Flight, 07-ui-controls.md → point to move): every ship flies to the
    /// point of its last <see cref="Commands.MoveTo"/>, slows down near it, stops there and turns its nose where it flies. A ship whose helm is taken (Core's <see cref="Helm"/>) takes no order: it brakes to rest as the helm says.
    /// Its lines in App/Sim/FeatureList.cs are <see cref="Topics"/> and <see cref="Systems"/>; its View is FlightView.</summary>
    public static class Flight
    {
        /// <summary>Emitted once when a ship reaches the point it was sent to (entity = the ship, point = that point).</summary>
        public const string Arrived = "ship.arrived";

        public static Topic[] Topics() => new Topic[] { FlightTuning.Topic() };

        public static ISystem[] Systems(DataSet data) => new ISystem[] { new Steering(data) };
    }

    /// <summary>Flight's component, on every ship with a body: where it flies, and where its nose points.</summary>
    public struct Flying
    {
        /// <summary>The destination; only meaningful while <see cref="Going"/>.</summary>
        public Vec2 Dest;
        public bool Going;
        /// <summary>Where the nose points, radians from east (Sim +x) toward north (+y), in -π to π; <see cref="PrevHeading"/> one tick
        /// earlier, so the View turns the model between the two like it moves it between Body.Prev and Body.Pos.</summary>
        public float Heading, PrevHeading;
        /// <summary>How many move orders were refused because the ship has no speed (no engine fitted); the View says why when it grows.</summary>
        public int Refused;

        internal static ulong Hash(ulong h, in Flying f)
        {
            h = SimHash.Mix(SimHash.Mix(SimHash.Mix(h, SimHash.Bits(f.Dest)), f.Going ? 1UL : 0UL), (SimHash.Bits(f.Heading) << 32) | SimHash.Bits(f.PrevHeading));
            return f.Refused == 0 ? h : SimHash.Mix(h, (ulong)(uint)f.Refused);   // mixed only when set: a game that never refused hashes as before
        }

        internal static void State(in Flying f, Json e)
        {
            e.Add("heading", SimHash.ToJson(f.Heading)).Add("dest", f.Going ? SimHash.ToJson(f.Dest) : Json.Null());
            if (f.Refused != 0) e.Add("moveRefused", Json.Of(f.Refused));
        }
    }

    /// <summary>How ships fly, data/flight.json (one entry, "default"). Rates are per second; distances and speeds in Full HD pixels like
    /// the ships' speed (<see cref="Ships.PixelsPerCell"/>). The design document's playable space view (design/gdd.html) flies by the same numbers.</summary>
    public sealed class FlightTuning : IEntry
    {
        public const string Default = "default";

        public string Id { get; }
        /// <summary>How fast the velocity turns into the wanted one (the wanted one: toward the destination at the wanted speed).</summary>
        public float Steer { get; }
        /// <summary>Near the destination the wanted speed is distance × this, so the ship slows down and settles on the point.</summary>
        public float Approach { get; }
        /// <summary>With nowhere to go the velocity fades by this: the ship drifts and settles.</summary>
        public float Drag { get; }
        /// <summary>Closer than this (px) the ship has arrived.</summary>
        public float Arrive { get; }
        /// <summary>How fast the nose follows the velocity.</summary>
        public float Turn { get; }
        /// <summary>Slower than this (px per second) the nose stays where it is.</summary>
        public float TurnFrom { get; }
        /// <summary>The keyboard (WASD, <see cref="KeySteer"/>) flies toward a point this far (cells) ahead of the ship in the pressed direction: far enough that the ship stays at full speed (top speed ÷ approach).</summary>
        public float KeysReach { get; }
        /// <summary>How long the line "No engine fitted: this ship cannot fly." stays after a move order was refused (seconds).</summary>
        public float NoticeSeconds { get; }

        public FlightTuning(Fields f)
        {
            Id = f.String("id"); Steer = Rate(f, "steer"); Approach = Rate(f, "approach"); Drag = Rate(f, "drag");
            Arrive = Distance(f, "arrive", 100); Turn = Rate(f, "turn"); TurnFrom = Distance(f, "turnFrom", 100);
            KeysReach = f.Float("keysReach"); NoticeSeconds = f.Float("noticeSeconds");
            if (!(NoticeSeconds >= 0.5f && NoticeSeconds <= 30f)) throw f.Bad("noticeSeconds", $"is {NoticeSeconds}, must be 0.5 to 30 seconds");
            if (!(KeysReach >= 50 && KeysReach <= 5000)) throw f.Bad("keysReach", $"is {KeysReach}, must be 50 to 5000 cells");
        }

        /// <summary>A rate per second above 0 and below one tick's worth (30): faster would overshoot inside a single tick.</summary>
        static float Rate(Fields f, string name)
        {
            var v = f.Float(name);
            return v > 0 && v < Simulation.TickRate ? v : throw f.Bad(name, $"is {v}, a rate per second must be above 0 and below {Simulation.TickRate}");
        }

        static float Distance(Fields f, string name, float most)
        {
            var v = f.Float(name);
            return v >= 0 && v <= most ? v : throw f.Bad(name, $"is {v}, must be 0 to {most}");
        }

        public static Topic<FlightTuning> Topic() => new Topic<FlightTuning>("flight", f => new FlightTuning(f));
    }
}
