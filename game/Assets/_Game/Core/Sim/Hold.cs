using GD.Data;

namespace GD.Core.Sim
{
    /// <summary>The ship's cargo hold: what it carries now and how much it can (its class's cargo, plus the cargo modules when ships are fitted). Core's type, because the feature that
    /// fills it (Mining) and the one that empties it for coins (Trade) must not know each other; the store itself is made by Mining, so a game without Mining has no hold to sell from.</summary>
    public struct Hold
    {
        public Stock Items;
        public int Capacity;

        public static ulong Hash(ulong h, in Hold c) => SimHash.Mix(c.Items.Hash(h), (ulong)(uint)c.Capacity);

        public static void State(in Hold c, Json e) => e.Add("cargo", c.Items.Describe()).Add("cargoMax", Json.Of(c.Capacity)).Add("cargoUsed", Json.Of(c.Items.Total));
    }
}
