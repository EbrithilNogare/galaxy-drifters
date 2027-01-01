using GD.Core.Sim;
using GD.Data;

namespace GD.Features.Sol.Sim
{
    /// <summary>The opening in a station's deck that ships rise out of and sink into, data/hatch.json (one entry, "default"); docs/design/03-universe-zones.md → Earth Station. Times in seconds, distances in cells.
    /// A ship that uses it goes through the same steps both ways: the field of tiles opens, the ship climbs or sinks, the field closes (the View draws it: HatchView).</summary>
    public sealed class HatchTuning : IEntry
    {
        public const string Default = "default";

        public string Id { get; }
        /// <summary>The models of the stations whose deck has an opening: exactly those with an anchor "hatch" (a test holds the two together).</summary>
        public string[] Stations { get; }
        /// <summary>How long the field takes to open, how long after its first tile the ship starts to move, how long the ship climbs or sinks, and how long the field takes to close once the ship is through.</summary>
        public float Open { get; }
        public float Lead { get; }
        public float Climb { get; }
        public float Close { get; }
        /// <summary>How far under the deck a ship in the shaft stands.</summary>
        public float Deep { get; }
        /// <summary>A ship that comes in is over the opening when it is this near to the station's middle; while another ship uses the opening it waits <see cref="Ring"/> cells away.</summary>
        public float Over { get; }
        public float Ring { get; }
        /// <summary>A new ship of the player's at the station has the opening to itself for this long, or until it leaves the station.</summary>
        public float Keep { get; }

        /// <summary>Seconds from the first tile to the end of the climb (a ship that leaves stands still until then; one of the player's has risen), and to the closed field.</summary>
        public float Ride => Lead + Climb;
        public float Use => Ride + Close;

        public HatchTuning(Fields f)
        {
            Id = f.String("id"); Stations = f.Strings("stations");
            Open = Range(f, "open", 0.1f, 3f); Lead = Range(f, "lead", 0f, 3f); Climb = Range(f, "climb", 0.1f, 3f); Close = Range(f, "close", 0.1f, 3f);
            Deep = Range(f, "deep", 1f, 20f); Over = Range(f, "over", 1f, 20f); Ring = Range(f, "ring", 5f, 60f); Keep = Range(f, "keep", 0f, 600f);
            if (Lead > Open) throw f.Bad("lead", $"is {Lead}: the ship starts to move while the field opens, within open {Open}");
            if (Ring <= Over) throw f.Bad("ring", $"is {Ring}: a ship waits outside the opening, farther than over {Over}");
        }

        static float Range(Fields f, string name, float min, float max)
        {
            var v = f.Float(name);
            return v >= min && v <= max ? v : throw f.Bad(name, $"is {v}, must be {min} to {max}");
        }

        public bool Has(string model) => System.Array.IndexOf(Stations, model) >= 0;

        public static Topic<HatchTuning> Topic() => new Topic<HatchTuning>("hatch", f => new HatchTuning(f));

        public static HatchTuning Of(DataSet data)
        {
            foreach (var e in data.Get(Topic())) if (e.Id == Default) return e;
            throw new DataException(new[] { "hatch.json: no entry \"default\"" });
        }
    }
}
