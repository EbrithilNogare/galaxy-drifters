using System.Collections.Generic;
using GD.Core.Sim;
using GD.Data;

namespace GD.Features.Mining.Sim
{
    /// <summary>How ore is scattered over a whole system, one entry of data/orefield.json (docs/design/02-resources.md → The ore field). The square of 2 × <see cref="Half"/> cells round the start is cut into
    /// sectors <see cref="Sector"/> cells wide. A new game puts <see cref="PerSector"/> rocks at random spots in every sector (the fixed rocks of data/rocks.json count), and whenever a rock is
    /// taken a new one appears <see cref="RespawnSeconds"/> later at a random spot of a random sector that has fewer than <see cref="MaxPerSector"/>, so the number of rocks in the system
    /// never changes (fresh game or two hours of taking every rock) and it is never emptied where nobody mines. Nothing appears within <see cref="ClearStation"/> cells of a dock's edge, within
    /// <see cref="ClearShip"/> of a ship, or within <see cref="RockGap"/> of another rock. Rich rocks (x1 to x2, <see cref="RichMin"/> to <see cref="RichMax"/>) are picked at random.</summary>
    public sealed class OreField : IEntry, ILinks
    {
        public string Id { get; }
        public string System { get; }
        public float Half { get; }
        public float Sector { get; }
        public int PerSector { get; }
        public int MaxPerSector { get; }
        public string[] Ores { get; }
        public int[] Weights { get; }
        public float RichMin { get; }
        public float RichMax { get; }
        public float RespawnSeconds { get; }
        public float ClearStation { get; }
        public float ClearShip { get; }
        public float RockGap { get; }

        /// <summary>Sectors across (the square has this many squared).</summary>
        public int Across => (int)global::System.Math.Ceiling(2 * Half / Sector);

        public OreField(Fields f)
        {
            Id = f.String("id"); System = f.String("system"); Half = Range(f, "half", 50, 5000); Sector = Range(f, "sector", 20, 1000);
            PerSector = (int)Range(f, "perSector", 0, 20); MaxPerSector = (int)Range(f, "maxPerSector", 1, 20);
            Ores = f.Strings("ores"); Weights = f.Ints("weights");
            RichMin = Range(f, "richMin", 1, 2); RichMax = Range(f, "richMax", 1, 2);
            RespawnSeconds = Range(f, "respawnSeconds", 0, 3600); ClearStation = Range(f, "clearStation", 0, 500); ClearShip = Range(f, "clearShip", 0, 500); RockGap = Range(f, "rockGap", 0, 200);
            if (MaxPerSector <= PerSector) throw f.Bad("maxPerSector", $"is {MaxPerSector}, must be above perSector {PerSector}: a sector at its cap would be the only place a new rock can appear, always where one was taken");
            if (RichMax < RichMin) throw f.Bad("richMax", $"is {RichMax}, less than richMin {RichMin}");
            if (Ores.Length == 0 || Ores.Length != Weights.Length) throw f.Bad("weights", $"has {Weights.Length} entries for {Ores.Length} ores");
            var total = 0;
            foreach (var w in Weights) { if (w < 1 || w > 1000) throw f.Bad("weights", $"has {w}, must be 1 to 1000"); total += w; }
            if (Across * Across * PerSector > 600) throw f.Bad("half", $"{Across * Across} sectors of {PerSector} rocks are more than 600 rocks");
        }

        static float Range(Fields f, string name, float min, float max)
        {
            var v = f.Float(name);
            return v >= min && v <= max ? v : throw f.Bad(name, $"is {v}, must be {min} to {max}");
        }

        public IEnumerable<(string Topic, string Id)> Links()
        {
            foreach (var o in Ores) yield return ("resources", o);
        }

        public static Topic<OreField> Topic() => new Topic<OreField>("orefield", f => new OreField(f));
    }
}
