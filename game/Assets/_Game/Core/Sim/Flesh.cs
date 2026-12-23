namespace GD.Core.Sim
{
    /// <summary>A ship whose hull comes off in pieces (Ullo): whoever fights adds up in <see cref="Lost"/> the hull it loses, and gives it what stands in <see cref="Heal"/>; the lairs, which make the store, take pieces off for the one and bring them back for the other.</summary>
    public struct Flesh
    {
        public float Lost, Heal;

        public static void Cut(World world, int id, float hull)
        {
            if (hull > 0f && world.Find<Flesh>() is { } store && store.Has(id)) store.Get(id).Lost += hull;
        }

        /// <summary>What it is to win back now; asked once, then nothing.</summary>
        public static float Healed(World world, int id)
        {
            if (!(world.Find<Flesh>() is { } store) || !store.Has(id)) return 0f;
            var heal = store.Get(id).Heal;
            store.Get(id).Heal = 0f;
            return heal;
        }

        public static ulong Hash(ulong h, in Flesh f) => f.Lost == 0f && f.Heal == 0f ? h : SimHash.Mix(h, (SimHash.Bits(f.Lost) << 32) | SimHash.Bits(f.Heal));
    }
}
