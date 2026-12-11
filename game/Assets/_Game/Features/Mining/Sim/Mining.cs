using System.Collections.Generic;
using GD.Core.Sim;
using GD.Data;

namespace GD.Features.Mining.Sim
{
    /// <summary>The mining feature (task slice-fight, docs/design/02-resources.md → How to collect): ore rocks float in the system, a click on one sends the ship to it
    /// (Core's <see cref="Errands"/> walks it up) and it takes the ore into the cargo, as much as the ship's cargo holds. The ship lost: the cargo is lost with it.
    /// Its lines in App/Sim/FeatureList.cs are <see cref="Topics"/> and <see cref="Systems"/>; its View is MiningView.</summary>
    public static class Mining
    {
        /// <summary>A rock was emptied into the cargo: entity = the ship, other = the rock, value = the pieces taken.</summary>
        public const string Taken = "ore.taken";
        /// <summary>The cargo had no room (all or part of the rock stays): entity = the ship, other = the rock.</summary>
        public const string Full = "cargo.full";

        public static Topic[] Topics() => new Topic[] { MiningTuning.Topic(), RockSpot.Topic() };

        /// <param name="scenery">False: no rocks are made (a bare world for tests of the core).</param>
        /// <param name="system">The star system the game starts in: its rocks are placed (data/rocks.json).</param>
        public static ISystem[] Systems(DataSet data, string system, bool scenery = true) => new ISystem[] { new MiningSystem(data, system, scenery) };
    }

    /// <summary>An ore rock: which mineral, how many pieces are left in it and how many cells across it is (and looks).</summary>
    public struct Rock
    {
        public string Ore;
        public int Left;
        public float Cells;

        internal static ulong Hash(ulong h, in Rock r) => SimHash.Mix(SimHash.Mix(SimHash.Text(h, r.Ore), (ulong)(uint)r.Left), SimHash.Bits(r.Cells));

        internal static void State(in Rock r, Json e) => e.Add("rock", Json.Of(r.Ore ?? "")).Add("left", Json.Of(r.Left)).Add("cells", SimHash.ToJson(r.Cells));
    }

    /// <summary>The ship's cargo hold: what it carries now and how much it can (its class's cargo, data/ships.json).</summary>
    public struct Hold
    {
        public Stock Items;
        public int Capacity;

        internal static ulong Hash(ulong h, in Hold c) => SimHash.Mix(c.Items.Hash(h), (ulong)(uint)c.Capacity);

        internal static void State(in Hold c, Json e) => e.Add("cargo", c.Items.Describe()).Add("cargoMax", Json.Of(c.Capacity)).Add("cargoUsed", Json.Of(c.Items.Total));
    }

    /// <summary>How mining pays, data/mining.json (one entry, "default"; design/gdd-data.js → shipRules.loot.asteroid).</summary>
    public sealed class MiningTuning : IEntry
    {
        public const string Default = "default";

        public string Id { get; }
        /// <summary>Pieces in a rock at richness x1.</summary>
        public int PerRock { get; }
        /// <summary>Cells across a rock at richness x1; it grows with the richness (2, 3 and 4 cells at x1, x1.5 and x2).</summary>
        public float CellsAtX1 { get; }

        public MiningTuning(Fields f)
        {
            Id = f.String("id"); PerRock = f.Int("perRock"); CellsAtX1 = f.Float("cellsAtX1");
            if (PerRock < 1 || PerRock > 100000) throw f.Bad("perRock", $"is {PerRock}, must be 1 to 100000");
            if (!(CellsAtX1 >= 1 && CellsAtX1 <= 10)) throw f.Bad("cellsAtX1", $"is {CellsAtX1}, must be 1 to 10");
        }

        public static Topic<MiningTuning> Topic() => new Topic<MiningTuning>("mining", f => new MiningTuning(f));

        public static MiningTuning Of(DataSet data)
        {
            foreach (var e in data.Get(Topic())) if (e.Id == Default) return e;
            throw new DataException(new[] { $"mining.json: no entry \"{Default}\"" });
        }
    }

    /// <summary>Where a rock floats: one entry of data/rocks.json. <see cref="Rich"/> is the system's richness (x1 to x2: it scales the pieces and the size).</summary>
    public sealed class RockSpot : IEntry, ILinks
    {
        public string Id { get; }
        public string System { get; }
        public string Ore { get; }
        public Vec2 At { get; }
        public float Rich { get; }

        public RockSpot(Fields f)
        {
            Id = f.String("id"); System = f.String("system"); Ore = f.String("ore"); At = new Vec2(Pos(f, "x"), Pos(f, "y")); Rich = f.Float("rich");
            if (!(Rich >= 1 && Rich <= 2)) throw f.Bad("rich", $"is {Rich}, must be 1 to 2");
        }

        static float Pos(Fields f, string name)
        {
            var v = f.Float(name);
            return v >= -100000 && v <= 100000 ? v : throw f.Bad(name, $"is {v}, must be within 100000 cells of the start");
        }

        public IEnumerable<(string Topic, string Id)> Links() { yield return ("resources", Ore); }

        public static Topic<RockSpot> Topic() => new Topic<RockSpot>("rocks", f => new RockSpot(f));
    }
}
