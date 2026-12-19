using System;
using System.Collections.Generic;
using GD.Data;

namespace GD.Features.Map.Sim
{
    /// <summary>A star system as the map knows it, one entry of data/starmap.json: where it stands in its galaxy (the hexagon, pointy top, axial [q, r]: q right, r down-right), its kind, who owns it, its zone,
    /// its two ores and how rich the rocks are, the rule of the whole system and, for the black hole of a galaxy, when it opens. Each side of a hexagon is a jump to the neighbour on that side. The play layout of a system
    /// (planets, station, pilots) is the Sol feature's data/systems.json; this is only the chart.</summary>
    public sealed class StarNode : IEntry, ILinks
    {
        public const string TopicName = "starmap";
        public string Id { get; }
        public string Name { get; }
        public string Galaxy { get; }
        public int Q { get; }
        public int R { get; }
        public string[] Ores { get; }
        public float Rich { get; }
        public string Kind { get; }
        public string Owner { get; }
        public string Zone { get; }
        /// <summary>radiation, dark or heat, or "".</summary>
        public string Rule { get; }
        /// <summary>For a black hole: when it opens ("" for every other system).</summary>
        public string Hole { get; }
        public string Only { get; }

        public StarNode(Fields f)
        {
            Id = f.String("id"); Name = f.String("name"); Galaxy = f.String("galaxy");
            var hex = f.Ints("hex");
            Ores = f.Strings("ores"); Rich = f.Float("rich"); Kind = f.String("kind"); Owner = f.String("own"); Zone = f.String("zone");
            Rule = f.Has("rule") ? f.String("rule") : ""; Hole = f.Has("hole") ? f.String("hole") : ""; Only = f.String("only");
            if (hex.Length != 2) throw f.Bad("hex", $"must be two whole numbers [q, r]");
            Q = hex[0]; R = hex[1];
            if (Math.Abs((long)Q) > 1000 || Math.Abs((long)R) > 1000) throw f.Bad("hex", $"[{Q}, {R}] must be within 1000 of [0, 0]");
            if (Ores.Length != 2) throw f.Bad("ores", $"has {Ores.Length}, must be two");
            if (!(Rich >= 0.5f && Rich <= 4f)) throw f.Bad("rich", $"is {Rich}, must be 0.5 to 4");
            if (Rule.Length > 0 && Rule != "radiation" && Rule != "dark" && Rule != "heat") throw f.Bad("rule", $"is \"{Rule}\", must be radiation, dark or heat");
            if ((Kind == "hole") != (Hole.Length > 0)) throw f.Bad("hole", $"must be set on a system of kind hole, and only on it");
        }

        public bool IsHole => Kind == "hole";

        public IEnumerable<(string Topic, string Id)> Links()
        {
            yield return ("galaxies", Galaxy);
            yield return ("zones", Zone);
            foreach (var o in Ores) yield return ("resources", o);
        }

        public static Topic<StarNode> Topic() => new Topic<StarNode>(TopicName, f => new StarNode(f));
    }
}
