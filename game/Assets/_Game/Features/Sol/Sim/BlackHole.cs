using GD.Data;

namespace GD.Features.Sol.Sim
{
    /// <summary>The black hole of a system (the key "hole" of data/systems.json, only the Drain has one; docs/design/03-universe-zones.md → The Drain): it is the middle of the system's circle. A ship whose middle comes within
    /// <see cref="Radius"/> cells of it can cross to the system <see cref="To"/> (an id of data/systems.json) when its pilot owns the crossing; the Jump feature does that, App's Travel tells it where the hole is.</summary>
    public sealed class BlackHole
    {
        public string To { get; }
        public float Radius { get; }
        /// <summary>Crossing it costs no fuel cell (the key "free"): a hole in a system without a station, or a ship that came through with its last cell could never leave.</summary>
        public bool Free { get; }

        internal BlackHole(Fields f)
        {
            To = f.String("to"); Radius = f.Float("radius"); Free = f.Has("free") && f.Bool("free");
            if (To.Length == 0 || To.Length > 32) throw f.Bad("to", $"is \"{To}\", must be 1 to 32 characters");
            if (!(Radius >= 1 && Radius <= 200)) throw f.Bad("radius", $"is {Radius}, must be 1 to 200 cells");
        }
    }
}
