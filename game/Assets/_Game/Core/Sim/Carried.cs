using GD.Data;

namespace GD.Core.Sim
{
    /// <summary>The player's coins as the features that only spend them see them (docs/architecture.md → Lab): Trade owns the coins (its <c>Purse</c>) and keeps this in step with it, the lab pays from it, and neither knows the other.
    /// A spender calls <see cref="TryPay"/>; Trade takes the <see cref="Spent"/> coins off its purse at the start of its next step and publishes the new <see cref="Coins"/> at the end of it.
    /// Nothing is paid twice and nothing is lost, as long as Trade runs after the spender in the tick (the order of App/Sim/FeatureList.cs).</summary>
    public struct Wallet
    {
        /// <summary>The coins the purse held when Trade last finished a step, what spenders have taken since then and what earners (missions) have paid since then.</summary>
        public int Coins, Spent, Earned;

        /// <summary>The coins that can still be spent now.</summary>
        public readonly int Free => Coins - Spent;

        /// <summary>Pays: false (and nothing changes) when there are fewer than <paramref name="coins"/> coins, or the amount is negative.</summary>
        public bool TryPay(int coins)
        {
            if (coins < 0 || Free < coins) return false;
            Spent += coins;
            return true;
        }

        /// <summary>Pays the player: Trade adds it to the purse at the start of its next step. A negative amount is ignored.</summary>
        public void Earn(int coins)
        {
            if (coins > 0) Earned = (int)System.Math.Min((long)Earned + coins, Save.MaxSingle);
        }

        public static ulong Hash(ulong h, in Wallet w)
        {
            var hash = SimHash.Mix(SimHash.Mix(h, (ulong)(uint)w.Coins), (ulong)(uint)w.Spent);
            return w.Earned == 0 ? hash : SimHash.Mix(hash, (ulong)(uint)w.Earned);   // 0 adds nothing, so replays recorded before earners existed keep their hashes
        }
    }

    /// <summary>What a shop pays per piece of a resource, by its tier (index 0 is never used): Trade writes it on every ship it gives a purse (data/trade.json resourceValue), so others (contracts) can price cargo
    /// without knowing Trade. A game without Trade has no <see cref="Market"/> store.</summary>
    public struct Market
    {
        public float[] ValueByTier;

        /// <summary>The coins one piece of a resource of this tier sells for; 0 for a tier the market does not know.</summary>
        public readonly float Value(int tier) => ValueByTier != null && tier >= 0 && tier < ValueByTier.Length ? ValueByTier[tier] : 0f;

        public static ulong Hash(ulong h, in Market m)
        {
            if (m.ValueByTier != null) foreach (var v in m.ValueByTier) h = SimHash.Mix(h, SimHash.Bits(v));
            return h;
        }
    }

    /// <summary>The player's fuel cells (docs/design/10-lab.md): the lab writes <see cref="Max"/> (what its cell store holds) and <see cref="Queued"/> (cell jobs waiting in its queue) every tick, and takes <see cref="Count"/> back
    /// from here at the start of its step, so Trade may add cells it sells without knowing the lab. A game without the lab has no <see cref="Cells"/> store, and Trade sells none.</summary>
    public struct Cells
    {
        public int Count, Max, Queued;

        /// <summary>True when one more cell fits in the store, jobs in the queue counted.</summary>
        public readonly bool HasRoom => Count + Queued < Max;

        public static ulong Hash(ulong h, in Cells c) => SimHash.Mix(SimHash.Mix(h, (ulong)(uint)c.Count), ((ulong)(uint)c.Max << 32) | (uint)c.Queued);

        public static void State(in Cells c, Json e) => e.Add("cells", Json.Obj().Add("count", Json.Of(c.Count)).Add("max", Json.Of(c.Max)).Add("queued", Json.Of(c.Queued)));
    }

    /// <summary>The player's module parts, made in the lab and spent on M3 and M4 modules (docs/design/10-lab.md); the same arrangement as <see cref="Cells"/>.</summary>
    public struct ModuleParts
    {
        public int Count, Max, Queued;

        public readonly bool HasRoom => Count + Queued < Max;

        public static ulong Hash(ulong h, in ModuleParts c) => SimHash.Mix(SimHash.Mix(h, (ulong)(uint)c.Count), ((ulong)(uint)c.Max << 32) | (uint)c.Queued);

        public static void State(in ModuleParts c, Json e) => e.Add("parts", Json.Obj().Add("count", Json.Of(c.Count)).Add("max", Json.Of(c.Max)).Add("queued", Json.Of(c.Queued)));
    }

    /// <summary>Which zone the ship is in, an id of data/zones.json (Sol writes it; the lab reads it, because the rate of the collectors depends on the place). Without it a ship is in the safe zone.</summary>
    public struct Place
    {
        public string Zone;

        public static ulong Hash(ulong h, in Place p) => SimHash.Text(h, p.Zone);

        public static void State(in Place p, Json e) => e.Add("zone", Json.Of(p.Zone ?? ""));
    }

    /// <summary>The player's level (Levels writes it; the lab reads it to open collectors, recipes and upgrades). Without it the level is 1.</summary>
    public struct Rank
    {
        public int Level;

        public static ulong Hash(ulong h, in Rank r) => SimHash.Mix(h, (ulong)(uint)r.Level);
    }
}
