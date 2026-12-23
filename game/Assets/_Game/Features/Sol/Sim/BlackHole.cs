using GD.Data;

namespace GD.Features.Sol.Sim
{
    /// <summary>The black hole of a system (the key "hole" of data/systems.json: one in each galaxy; docs/design/03-universe-zones.md → The Drain): it is the middle of the system's circle. A ship whose middle comes within
    /// <see cref="Radius"/> cells of it can cross to the system <see cref="To"/> (an id of data/systems.json) when its pilot owns the crossing; the Jump feature does that, App's Travel tells it where the hole is.</summary>
    public sealed class BlackHole
    {
        public string To { get; }
        public float Radius { get; }
        /// <summary>Crossing it costs no fuel cell (the key "free"): a hole in a system without a station, or a ship that came through with its last cell could never leave.</summary>
        public bool Free { get; }
        /// <summary>The way on to the next galaxy (the key "on": "to" a system, "technology" what opens it), or null. It costs a fuel cell, also where the way back is free.</summary>
        public WayOn On { get; }

        internal BlackHole(Fields f)
        {
            To = f.String("to"); Radius = f.Float("radius"); Free = f.Has("free") && f.Bool("free");
            On = f.Has("on") ? f.Object("on", o => new WayOn(o)) : null;
            if (To.Length == 0 || To.Length > 32) throw f.Bad("to", $"is \"{To}\", must be 1 to 32 characters");
            if (!(Radius >= 1 && Radius <= 200)) throw f.Bad("radius", $"is {Radius}, must be 1 to 200 cells");
            if (On != null && On.To == To) throw f.Bad("on", $"leads to \"{To}\", as \"to\" does: must be another system");
        }
    }

    /// <summary>A black hole's second way: the system it leads to and the technology (data/technologies.json) that shows it.</summary>
    public sealed class WayOn
    {
        public string To { get; }
        public string Technology { get; }

        internal WayOn(Fields f)
        {
            To = f.String("to"); Technology = f.String("technology");
            if (To.Length == 0 || To.Length > 32) throw f.Bad("to", $"is \"{To}\", must be 1 to 32 characters");
        }
    }
}
