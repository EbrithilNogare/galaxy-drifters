using GD.Data;

namespace GD.Core.Sim
{
    /// <summary>The ship's cargo hold: what it carries now and how much it can (its Cargo modules: no ship has a hold of its own, card #479). Core's type, because the feature that
    /// fills it (Mining) and the one that empties it for lode (Trade) must not know each other; the store itself is made by Mining, so a game without Mining has no hold to sell from.</summary>
    public struct Hold
    {
        public Stock Items;
        public int Capacity;
        /// <summary>The pieces of the contracts' goods aboard (Missions writes it): they are no cargo of the pilot's, never sold and in nobody's way, but the ship may not be swapped or refitted for one that could not have loaded them.</summary>
        public int Goods;

        /// <summary>What a refit or another ship must have room for.</summary>
        public readonly int Load => Items.Total + Goods;

        /// <summary>The hold of a class nobody fitted (a game without the fitting feature, the least a contract asks): Cargo at mark 1 in a third of its grid, as a pilot who takes the kinds in turn has it (tools/balance.js).</summary>
        public static int Standard(DataSet data, ShipClass c)
        {
            foreach (var kind in data.Get(ModuleKind.Topic()))
                if (kind.Grows && kind.Of("cargo") > 0f && Mark.Find(data, 1) is { } mark) return (int)(kind.Of("cargo") * mark.FactorFor(kind)) * System.Math.Max(1, c.Shape.Inner / 3);
            return 0;
        }

        /// <summary>How many pieces of a resource a ship carries: the one place that reads it (hand-ins, mission steps and their screens); 0 when no feature keeps a hold.</summary>
        public static int Count(World world, int ship, string resource) => world.Find<Hold>() is { } holds && holds.Has(ship) ? holds.Get(ship).Items.Of(resource) : 0;

        /// <summary>Puts pieces of an ore into a ship's hold, as many as there is room for, and says how many that were (0 without a hold).</summary>
        public static int Put(World world, int ship, string resource, int pieces)
        {
            if (!(world.Find<Hold>() is { } holds) || !holds.Has(ship)) return 0;
            ref var hold = ref holds.Get(ship);
            var n = System.Math.Min(pieces, System.Math.Max(0, hold.Capacity - hold.Items.Total));
            if (n > 0) hold.Items.Add(resource, n);
            return n;
        }

        /// <summary>True when a ship's hold has no room left (false for a ship without a Cargo module that carries nothing).</summary>
        public static bool IsFull(World world, int ship) => world.Find<Hold>() is { } holds && holds.Has(ship) && holds.Get(ship) is var hold && hold.Items.Total >= hold.Capacity && hold.Items.Total + hold.Capacity > 0;

        public static ulong Hash(ulong h, in Hold c) => SimHash.Mix(c.Items.Hash(h), ((ulong)(uint)c.Goods << 32) | (uint)c.Capacity);

        public static void State(in Hold c, Json e) => e.Add("cargo", c.Items.Describe()).Add("cargoMax", Json.Of(c.Capacity)).Add("cargoUsed", Json.Of(c.Items.Total));
    }
}
