namespace GD.Core.Sim
{
    /// <summary>The Sim's only random source: PCG32 (O'Neill), integer math only, so every runtime gives the same numbers
    /// from the same seed. Its whole state is one number, saved with the game.</summary>
    public sealed class Rng
    {
        const ulong Mul = 6364136223846793005UL, Inc = 1442695040888963407UL;

        /// <summary>The whole state; <see cref="FromState"/> continues exactly where this one stands.</summary>
        public ulong State { get; private set; }

        /// <summary>A new sequence from a seed (PCG32's reference seeding).</summary>
        public Rng(ulong seed)
        {
            NextUInt();
            State += seed;
            NextUInt();
        }

        Rng() { }

        public static Rng FromState(ulong state) => new Rng { State = state };

        public uint NextUInt()
        {
            ulong old = State;
            State = old * Mul + Inc;
            uint xorShifted = (uint)(((old >> 18) ^ old) >> 27);
            int rot = (int)(old >> 59);
            return (xorShifted >> rot) | (xorShifted << (-rot & 31));
        }

        /// <summary>A whole number in [0, max), without modulo bias (Lemire's method). max must be at least 1.</summary>
        public int Next(int max)
        {
            uint range = (uint)max;
            ulong m = (ulong)NextUInt() * range;
            if ((uint)m < range)
            {
                uint floor = unchecked(0u - range) % range;
                while ((uint)m < floor) m = (ulong)NextUInt() * range;
            }
            return (int)(m >> 32);
        }

        /// <summary>A number in [0, 1) with 24 random bits: exact in a float on every runtime.</summary>
        public float NextFloat() => (NextUInt() >> 8) * (1f / 16777216f);

        public float Range(float min, float max) => min + (max - min) * NextFloat();
    }
}
