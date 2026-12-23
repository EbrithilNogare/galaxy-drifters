using GD.Data;

namespace GD.Core.Sim
{
    /// <summary>The player's lode as the features that only spend them see them (docs/architecture.md → Lab): Trade owns the lode (its <c>Purse</c>) and keeps this in step with it, the lab pays from it, and neither knows the other.
    /// A spender calls <see cref="TryPay"/>; Trade takes the <see cref="Spent"/> lode off its purse at the start of its next step and publishes the new <see cref="Lode"/> at the end of it.
    /// Nothing is paid twice and nothing is lost, as long as Trade runs after the spender in the tick (the order of App/Sim/FeatureList.cs).</summary>
    public struct Wallet
    {
        /// <summary>The lode the purse held when Trade last finished a step, what spenders have taken since then and what earners (missions) have paid since then.</summary>
        public int Lode, Spent, Earned;

        /// <summary>The lode that can still be spent now.</summary>
        public readonly int Free => Lode - Spent;

        /// <summary>The lode a ship can spend now: its wallet's <see cref="Free"/>, 0 when no feature keeps one.</summary>
        public static int FreeOf(World world, int ship) => world.Find<Wallet>() is { } wallets && wallets.Has(ship) ? wallets.Get(ship).Free : 0;

        /// <summary>Pays: false (and nothing changes) when there are fewer than <paramref name="lode"/> lode, or the amount is negative.</summary>
        public bool TryPay(int lode)
        {
            if (lode < 0 || Free < lode) return false;
            Spent += lode;
            return true;
        }

        /// <summary>Pays the player: Trade adds it to the purse at the start of its next step. A negative amount is ignored.</summary>
        public void Earn(int lode)
        {
            if (lode > 0) Earned = (int)System.Math.Min((long)Earned + lode, Save.MaxSingle);
        }

        public static ulong Hash(ulong h, in Wallet w)
        {
            var hash = SimHash.Mix(SimHash.Mix(h, (ulong)(uint)w.Lode), (ulong)(uint)w.Spent);
            return w.Earned == 0 ? hash : SimHash.Mix(hash, (ulong)(uint)w.Earned);   // 0 adds nothing, so replays recorded before earners existed keep their hashes
        }
    }

    /// <summary>What a shop pays per piece of a resource, by its tier (index 0 is never used): Trade writes it on every ship it gives a purse (data/trade.json resourceValue), so others (contracts) can price cargo
    /// without knowing Trade. A game without Trade has no <see cref="Market"/> store.</summary>
    public struct Market
    {
        public float[] ValueByTier;

        /// <summary>The lode one piece of a resource of this tier sells for; 0 for a tier the market does not know.</summary>
        public readonly float Value(int tier) => ValueByTier != null && tier >= 0 && tier < ValueByTier.Length ? ValueByTier[tier] : 0f;

        /// <summary>What <paramref name="pieces"/> of a resource of this tier are worth, cut down to whole lode (<paramref name="times"/>: a contract's share above the market). The one rule for the value of cargo: a sale and
        /// everyone who prices cargo ask here.</summary>
        public readonly int Worth(int tier, int pieces, float times = 1f) => (int)(float)(pieces * Value(tier) * times);   // (float): the same cut on Mono, which may keep more digits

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

    /// <summary>Where the ship is: the zone, an id of data/zones.json (the lab reads it, because the rate of the collectors depends on the place; without it a ship is in the safe zone), and the circle of its star system on the
    /// play plane, <see cref="Middle"/> and <see cref="Radius"/> in cells (its rim, a soft border: the Rim feature drops asteroids on a ship beyond it, a tap on the Map is clamped to it, a save outside it starts on it; radius 0: no edge). The feature that lays out the system writes it.</summary>
    public struct Place
    {
        public string Zone;
        public Vec2 Middle;
        public float Radius;
        /// <summary>The zone's rule (data/zones.json, docs/design/03-universe-zones.md → Zone rules), for whoever fights (Combat) without knowing the zones: <see cref="Hostile"/> enemies attack the moment their sensors see the ship
        /// (false: they stay calm until hit), <see cref="Locked"/> no weapon fires. Both false without a writer, as in Frontier.</summary>
        public bool Hostile, Locked;

        /// <summary>The point, or the nearest point of the system's circle when it lies outside (the point itself when there is no circle).</summary>
        public readonly Vec2 Inside(Vec2 point)
        {
            var off = point - Middle;
            var d = off.Length;
            return Radius <= 0f || d <= Radius ? point : Middle + off * (Radius / d);
        }

        public static ulong Hash(ulong h, in Place p)
        {
            h = SimHash.Mix(SimHash.Mix(SimHash.Text(h, p.Zone), SimHash.Bits(p.Middle)), SimHash.Bits(p.Radius));
            return p.Hostile || p.Locked ? SimHash.Mix(h, (p.Hostile ? 1UL : 0UL) | (p.Locked ? 2UL : 0UL)) : h;   // mixed only when set: a Frontier game hashes as before
        }

        public static void State(in Place p, Json e)
        {
            e.Add("zone", Json.Of(p.Zone ?? ""));
            if (p.Hostile) e.Add("zoneHostile", Json.Of(true));
            if (p.Locked) e.Add("weaponsLocked", Json.Of(true));
        }
    }

    /// <summary>The player's level (Levels writes it; the lab reads it to open collectors, recipes and upgrades). Without it the level is 1.</summary>
    public struct Rank
    {
        public int Level;

        /// <summary>The level of a ship's pilot, the one place that says it (the Sim's gates and the screens that show them): Levels' <see cref="Rank"/>, never below 1, and 1 when no feature writes it.</summary>
        public static int LevelOf(World world, int ship) => LevelOf(world.Find<Rank>(), ship);

        /// <summary>The same from the store itself (null when no feature writes it), for a loop over ships that looks the store up once.</summary>
        public static int LevelOf(Store<Rank> ranks, int ship) => ranks != null && ranks.Has(ship) ? System.Math.Max(1, ranks.Get(ship).Level) : 1;

        public static ulong Hash(ulong h, in Rank r) => SimHash.Mix(h, (ulong)(uint)r.Level);
    }
}
