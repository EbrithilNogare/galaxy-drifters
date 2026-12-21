using GD.Core.Sim;
using GD.Data;

namespace GD.Features.Sol.Sim
{
    /// <summary>The names friendly pilots fly under, data/callsigns.json (one entry, "default"; decisions 2026-12-14: the systems feel like an online game full of players):
    /// a first name or a handle, sometimes with a number, and a level between <see cref="LevelMin"/> and <see cref="LevelMax"/> (read as a rank like the player's).
    /// Each pilot's name comes from its own seed (the system, its place in the list and its trip), never from the Sim's random, so the same ship keeps its name and the other pilots fly as before.</summary>
    public sealed class Callsigns : IEntry
    {
        public const string Default = "default";

        public string Id { get; }
        public string[] First { get; }
        public string[] Handles { get; }
        /// <summary>Share of pilots named by a handle instead of a first name (0 to 1), and the share of those that carry a number after it.</summary>
        public float HandleShare { get; }
        public float NumberShare { get; }
        public int LevelMin { get; }
        public int LevelMax { get; }

        public Callsigns(Fields f)
        {
            Id = f.String("id"); First = f.Strings("first"); Handles = f.Strings("handles");
            HandleShare = f.Float("handleShare"); NumberShare = f.Float("numberShare");
            LevelMin = f.Int("levelMin"); LevelMax = f.Int("levelMax");
            if (First.Length == 0) throw f.Bad("first", $"is empty");
            if (Handles.Length == 0) throw f.Bad("handles", $"is empty");
            if (!(HandleShare >= 0 && HandleShare <= 1)) throw f.Bad("handleShare", $"is {HandleShare}, must be 0 to 1");
            if (!(NumberShare >= 0 && NumberShare <= 1)) throw f.Bad("numberShare", $"is {NumberShare}, must be 0 to 1");
            if (LevelMin < 1 || LevelMax < LevelMin || LevelMax > 250) throw f.Bad("levelMax", $"levels {LevelMin} to {LevelMax}: the first must be at least 1, the last at least the first and at most 250");
        }

        public static Topic<Callsigns> Topic() => new Topic<Callsigns>("callsigns", f => new Callsigns(f));

        public static Callsigns Of(DataSet data)
        {
            foreach (var c in data.Get(Topic())) if (c.Id == Default) return c;
            throw new DataException(new[] { $"callsigns.json: no entry \"{Default}\"" });
        }

        /// <summary>The name and level of the pilot of that seed (<see cref="Seed"/>): the same seed, the same pilot.</summary>
        public (string name, int level) Pilot(ulong seed)
        {
            var h = seed;
            var name = Next(ref h) < HandleShare ? Handles[Pick(ref h, Handles.Length)] : First[Pick(ref h, First.Length)];
            if (System.Array.IndexOf(Handles, name) >= 0 && Next(ref h) < NumberShare) name += "-" + (2 + Pick(ref h, 98)).ToString(System.Globalization.CultureInfo.InvariantCulture);
            var level = LevelMin + Pick(ref h, LevelMax - LevelMin + 1);
            return (name, level);
        }

        /// <summary>The seed of a pilot: its system, which list it is in (0 the pilots who fly round the station, 1 the traffic), its place there and its trip (a new trip is a new pilot).</summary>
        public static ulong Seed(string system, int list, int slot, int trip) =>
            SimHash.Mix(SimHash.Mix(SimHash.Text(0x5EEDCA11u, system), ((ulong)(uint)list << 32) | (uint)slot), (ulong)(uint)trip);

        /// <summary>A number in 0 to 1 from the seed, which moves on (splitmix64).</summary>
        public static float Next(ref ulong h)
        {
            h += 0x9E3779B97F4A7C15UL;
            var z = h;
            z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
            z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
            z ^= z >> 31;
            return (z >> 40) / (float)(1UL << 24);
        }

        static int Pick(ref ulong h, int n) => System.Math.Min(n - 1, (int)(Next(ref h) * n));
    }
}
