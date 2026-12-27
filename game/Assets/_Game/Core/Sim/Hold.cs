using GD.Data;

namespace GD.Core.Sim
{
    /// <summary>The ship's cargo hold: what it carries now and how much it can (its class's cargo, plus the cargo modules when ships are fitted). Core's type, because the feature that
    /// fills it (Mining) and the one that empties it for lode (Trade) must not know each other; the store itself is made by Mining, so a game without Mining has no hold to sell from.</summary>
    public struct Hold
    {
        public Stock Items;
        public int Capacity;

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

        /// <summary>True when a ship's hold has no room left (false when there is no hold).</summary>
        public static bool IsFull(World world, int ship) => world.Find<Hold>() is { } holds && holds.Has(ship) && holds.Get(ship).Items.Total >= holds.Get(ship).Capacity;

        public static ulong Hash(ulong h, in Hold c) => SimHash.Mix(c.Items.Hash(h), (ulong)(uint)c.Capacity);

        public static void State(in Hold c, Json e) => e.Add("cargo", c.Items.Describe()).Add("cargoMax", Json.Of(c.Capacity)).Add("cargoUsed", Json.Of(c.Items.Total));
    }
}
