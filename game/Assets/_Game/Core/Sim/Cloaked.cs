using GD.Data;

namespace GD.Core.Sim
{
    /// <summary>A ship nobody sees for <see cref="Left"/> more ticks. The cloak feature writes it for the player's ship and Combat for enemies that hide in the dark; the Views draw neither the ship nor its marks. Combat obeys it: enemies neither find such a ship nor go on hunting it, its own beam ends it
    /// (<see cref="End"/>), and the guns it had firing stop when it starts (<see cref="Fresh"/>, which Combat clears).</summary>
    public struct Cloaked
    {
        public int Left;
        public bool Fresh;
        /// <summary>Hidden because it lies still with a Drift Sac (<see cref="ShipStats.Drift"/>), not by a cloak: it has no time, it ends when the ship moves, fires or is hit.</summary>
        public bool Adrift;

        public static bool Is(World world, int id) => world.Cloaks.Has(id) && world.Cloaks.Get(id).Left > 0;

        public static void End(World world, int id) { if (Is(world, id)) world.Cloaks.Set(id, default); }

        public static ulong Hash(ulong h, in Cloaked c) => c.Left == 0 ? h : SimHash.Mix(h, ((ulong)(uint)c.Left << 1) | (c.Fresh ? 1ul : 0ul));   // a game without a cloak hashes as before
        public static void State(in Cloaked c, Json e) => e.Add("cloak", Json.Of(c.Left));
    }

    /// <summary>The xenon in the lab's tank as the features that burn it see it: whole units, and what they took since the lab last looked (it takes that out of the tank at its next step). The lab makes the store.</summary>
    public struct Xenon
    {
        public const string Gas = "xenon";
        public int Units, Spent;

        public readonly int Free => Units - Spent;

        /// <summary>Takes that much, or nothing and false when there is less (or no lab).</summary>
        public static bool TryTake(World world, int ship, int units)
        {
            if (FreeOf(world, ship) < units || units < 0) return false;
            if (units > 0) world.Find<Xenon>().Get(ship).Spent += units;
            return true;
        }

        public static int FreeOf(World world, int ship) => world.Find<Xenon>() is { } tanks && tanks.Has(ship) ? tanks.Get(ship).Free : 0;

        public static ulong Hash(ulong h, in Xenon x) => x.Spent == 0 ? h : SimHash.Mix(h, (ulong)(uint)x.Spent);   // the units are the lab's, which hashes them
        public static void State(in Xenon x, Json e) => e.Add("xenon", Json.Of(x.Free));
    }
}
