using System;

namespace GD.Core.Sim
{
    /// <summary>The pieces of alien books a player has found, by race (docs/design/09-world.md → Languages), on the player's ship. The feature that hides them (Features/Books) counts, the lab's desk shows the count; only there once a piece
    /// was found, so a game without any hashes as before.</summary>
    public struct BookPieces
    {
        /// <summary>The races by their id, how many pieces of each, and how many its language needs.</summary>
        public string[] Races;
        public int[] Count, Need;

        /// <summary>The pieces of that race's books and how many it takes; (0, 0) in a game that hides none.</summary>
        public static (int Have, int Need) Of(World world, int ship, string race)
        {
            var store = world.Find<BookPieces>();
            if (store == null || !store.Has(ship)) return (0, 0);
            var b = store.Get(ship);
            var i = Array.IndexOf(b.Races, race);
            return i < 0 ? (0, 0) : (b.Count[i], b.Need[i]);
        }

        public static ulong Hash(ulong h, in BookPieces b)
        {
            for (int i = 0; i < b.Races.Length; i++) if (b.Count[i] > 0) h = SimHash.Mix(SimHash.Text(h, b.Races[i]), (ulong)(uint)b.Count[i]);
            return h;
        }
    }

    /// <summary>A name with a number, as the save keeps them (<see cref="SaveBooks"/>): the pieces of a race's books, or a place where some lay and the unix second it was emptied (0: for ever).</summary>
    public readonly struct SavedFind
    {
        public readonly string Id;
        public readonly long N;

        public SavedFind(string id, long n) { Id = id; N = n; }
    }
}
