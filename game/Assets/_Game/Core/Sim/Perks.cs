using GD.Data;

namespace GD.Core.Sim
{
    /// <summary>What a skill can change, in the order of data/skillstats.json's ids (<see cref="Perks.Ids"/>).</summary>
    public enum Perk
    {
        PickupTime, PickupReach, Ore, Cargo, Damage, Shield, Hull, Range, Recharge, Speed, Turning, JumpCharge, Rim,
        Gas, Craft, Study, Tank, Sell, Buy, Pay, Repair, Salvage, Hidden, LabUpgrade, Loot,
    }

    /// <summary>The skills that change a rule instead of a number (<see cref="Perks.BigIds"/>).</summary>
    public enum BigPerk { FreeJumps, LongShift, EarthJump, Cloak, Robot, Scanner, PlainSpeech }

    /// <summary>What the pilot's skills change, on the ship that flies: percent per <see cref="Perk"/> and the big ones. The skills feature writes it, whoever owns the number asks here
    /// (<see cref="Of"/>, <see cref="Has"/>); without that feature everything is as the data says.</summary>
    public struct Perks
    {
        const string Names = "pickup-time pickup-reach ore cargo damage shield hull range recharge speed turning jump-charge rim gas craft study tank sell buy pay repair salvage hidden lab-upgrade loot";
        const string BigNames = "free-jumps long-shift earth-jump cloak robot scanner plain-speech";

        /// <summary>The ids the data uses, in the order of <see cref="Perk"/> and of <see cref="BigPerk"/>.</summary>
        public static string[] Ids() => Names.Split(' ');
        public static string[] BigIds() => BigNames.Split(' ');

        /// <summary>The percent per perk (minus = less), and a bit per big one. Written whole, never changed in place.</summary>
        public int[] Percent;
        public int Big;

        /// <summary>What the number is multiplied by: 1 without skills.</summary>
        public static float Of(World world, int ship, Perk perk) => 1f + PercentOf(world, ship, perk) / 100f;

        public static int PercentOf(World world, int ship, Perk perk)
        {
            if (!world.Perks.Has(ship)) return 0;
            var p = world.Perks.Get(ship).Percent;
            return p == null ? 0 : p[(int)perk];
        }

        public static bool Has(World world, int ship, BigPerk big) => world.Perks.Has(ship) && (world.Perks.Get(ship).Big & (1 << (int)big)) != 0;

        /// <summary>A ship's stats with the pilot's skills in them (the hull is not one of the stats: <see cref="Perk.Hull"/>).</summary>
        public static ShipStats On(World world, int ship, ShipStats s)
        {
            s.Speed *= Of(world, ship, Perk.Speed); s.Shield *= Of(world, ship, Perk.Shield); s.Regen *= Of(world, ship, Perk.Recharge); s.Dps *= Of(world, ship, Perk.Damage);
            s.Cargo = Whole(world, ship, Perk.Cargo, (int)s.Cargo); s.Safe = Whole(world, ship, Perk.Cargo, (int)s.Safe);   // the room of a vault grows with the hold
            return s;
        }

        /// <summary>A price or an amount with the perk in it, to the nearest whole; what was at least 1 stays at least 1.</summary>
        public static int Whole(World world, int ship, Perk perk, int amount)
        {
            var percent = PercentOf(world, ship, perk);
            if (percent == 0 || amount <= 0) return amount;
            return (int)System.Math.Max(1L, ((long)amount * (100 + percent) + 50) / 100);
        }

        /// <summary>An amount of pieces with the perk in it: the part of a piece is a chance, so small rocks and wrecks gain too. No perk: no roll.</summary>
        public static int Pieces(World world, int ship, Perk perk, int amount, Rng rng)
        {
            var percent = PercentOf(world, ship, perk);
            if (percent <= 0 || amount <= 0) return amount;
            var hundredths = (long)amount * percent;
            return amount + (int)(hundredths / 100) + (rng.Next(100) < hundredths % 100 ? 1 : 0);
        }

        internal static ulong Hash(ulong h, in Perks p)
        {
            if (p.Percent == null) return h;
            foreach (var v in p.Percent) h = SimHash.Mix(h, (ulong)(uint)v);
            return SimHash.Mix(h, (ulong)(uint)p.Big);
        }

        internal static void State(in Perks p, Json e)
        {
            if (p.Percent == null) return;
            var o = Json.Obj();
            string[] ids = Ids(), big = BigIds();
            for (int i = 0; i < p.Percent.Length; i++) if (p.Percent[i] != 0) o.Add(ids[i], Json.Of(p.Percent[i]));
            for (int i = 0; i < big.Length; i++) if ((p.Big & (1 << i)) != 0) o.Add(big[i], Json.Of(true));
            e.Add("perks", o);
        }
    }
}
