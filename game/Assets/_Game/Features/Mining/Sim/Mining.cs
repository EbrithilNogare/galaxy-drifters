using System.Collections.Generic;
using GD.Core.Sim;
using GD.Data;

namespace GD.Features.Mining.Sim
{
    /// <summary>The mining feature (task slice-fight, docs/design/02-resources.md → How to collect): ore rocks float in the system, a click on one sends the ship to it
    /// (Core's <see cref="Errands"/> walks it up) and it takes the ore into the cargo, as much as the ship's cargo holds. The ship lost: the cargo is lost with it, but for what lay in a Vault Cargo.
    /// Its lines in App/Sim/FeatureList.cs are <see cref="Topics"/> and <see cref="Systems"/>; its View is MiningView.</summary>
    public static class Mining
    {
        /// <summary>A rock was emptied into the cargo: entity = the ship, other = the rock, value = the pieces taken.</summary>
        public const string Taken = "ore.taken";
        /// <summary>Debug tool: fills the hold with the ore of this system's first rock spot. Entity = the ship.</summary>
        public const string Fill = "debug.cargo";
        /// <summary>The cargo had no room (all or part of the rock stays): entity = the ship, other = the rock.</summary>
        public const string Full = "cargo.full";

        public static Topic[] Topics() => new Topic[] { MiningTuning.Topic(), RockSpot.Topic(), OreField.Topic() };

        /// <param name="scenery">False: no rocks are made (a bare world for tests of the core).</param>
        /// <param name="system">The star system the game plays in (an id of data/systems.json): its rocks (data/rocks.json) and its ore field (data/orefield.json, the entry whose <c>system</c> it is) are placed.</param>
        public static ISystem[] Systems(DataSet data, string system, bool scenery = true) => new ISystem[] { new MiningSystem(data, system, scenery) };
    }

    /// <summary>An ore rock: which mineral, how many pieces are left in it and how many cells across it is (and looks).</summary>
    public struct Rock
    {
        public string Ore;
        public int Left;
        public float Cells;
        /// <summary>Its cells across at full size (<see cref="OreField.Size"/> 1): which of the models it is.</summary>
        public float Full;
        /// <summary>The ore a skill adds is in it already.</summary>
        public bool Opened;

        internal static ulong Hash(ulong h, in Rock r) => SimHash.Mix(SimHash.Mix(SimHash.Text(h, r.Ore), (ulong)(uint)r.Left | (r.Opened ? 1ul << 32 : 0ul)), SimHash.Bits(r.Cells));

        internal static void State(in Rock r, Json e) => e.Add("rock", Json.Of(r.Ore ?? "")).Add("left", Json.Of(r.Left)).Add("cells", SimHash.ToJson(r.Cells));
    }

    /// <summary>How mining pays, data/mining.json (one entry, "default"; design/gdd-data.js → shipRules.loot.asteroid). The `bracket` fields are for the View only: the four orange corners round the rock the ship
    /// is flying to (<see cref="Bracket"/>, the share of its brightness a queued rock gets, how much bigger they start and how long they take to close in, their arm as a share of the side, the gap to the rock
    /// and their thickness in art pixels); <see cref="Near"/> (cells) is how far from the ship a rock is drawn at all.</summary>
    public sealed class MiningTuning : IEntry
    {
        public const string Default = "default";

        public string Id { get; }
        /// <summary>Pieces in a rock at richness x1.</summary>
        public int PerRock { get; }
        /// <summary>Cells across a rock at richness x1; it grows with the richness (2, 3 and 4 cells at x1, x1.5 and x2), times the system's <see cref="OreField.Size"/>.</summary>
        public float CellsAtX1 { get; }
        public string Bracket { get; }
        public float BracketQueued { get; }
        public float BracketSnapFrom { get; }
        public float BracketSnapSeconds { get; }
        public float BracketArm { get; }
        public int BracketPad { get; }
        public int BracketThick { get; }
        public float Near { get; }
        /// <summary>A full hold (docs/design/02-resources.md): the colour of the "HOLD FULL" tag under the ship and of a refused rock's corners, and how long a refusal flashes (seconds).</summary>
        public string Full { get; }
        public float FullSeconds { get; }

        public MiningTuning(Fields f)
        {
            Id = f.String("id"); PerRock = f.Int("perRock"); CellsAtX1 = f.Float("cellsAtX1");
            Bracket = f.String("bracket"); BracketQueued = f.Float("bracketQueued"); BracketSnapFrom = f.Float("bracketSnapFrom"); BracketSnapSeconds = f.Float("bracketSnapSeconds");
            BracketArm = f.Float("bracketArm"); BracketPad = f.Int("bracketPad"); BracketThick = f.Int("bracketThick"); Near = f.Float("near");
            Full = f.String("full"); FullSeconds = f.Float("fullSeconds");
            if (Full.Length != 7 || Full[0] != '#') throw f.Bad("full", $"is \"{Full}\", must be #rrggbb");
            if (!(FullSeconds > 0 && FullSeconds <= 5)) throw f.Bad("fullSeconds", $"is {FullSeconds}, must be above 0 and at most 5");
            if (Bracket.Length != 7 || Bracket[0] != '#') throw f.Bad("bracket", $"is \"{Bracket}\", must be #rrggbb");
            if (!(BracketQueued >= 0 && BracketQueued <= 1)) throw f.Bad("bracketQueued", $"is {BracketQueued}, must be 0 to 1");
            if (!(BracketSnapFrom >= 1 && BracketSnapFrom <= 5)) throw f.Bad("bracketSnapFrom", $"is {BracketSnapFrom}, must be 1 to 5");
            if (!(BracketSnapSeconds >= 0 && BracketSnapSeconds <= 2)) throw f.Bad("bracketSnapSeconds", $"is {BracketSnapSeconds}, must be 0 to 2");
            if (!(BracketArm >= 0.1f && BracketArm <= 0.5f)) throw f.Bad("bracketArm", $"is {BracketArm}, must be 0.1 to 0.5");
            if (BracketPad < 0 || BracketPad > 20) throw f.Bad("bracketPad", $"is {BracketPad}, must be 0 to 20");
            if (BracketThick < 1 || BracketThick > 6) throw f.Bad("bracketThick", $"is {BracketThick}, must be 1 to 6");
            if (!(Near >= 40 && Near <= 2000)) throw f.Bad("near", $"is {Near}, must be 40 to 2000 cells");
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
