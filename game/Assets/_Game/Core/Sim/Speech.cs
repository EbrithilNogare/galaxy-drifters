using System;

namespace GD.Core.Sim
{
    /// <summary>How far the player is with a race's language.</summary>
    public enum Tongue { Unknown, HasBook, Studied, Known }

    /// <summary>The alien languages of a player (docs/design/09-world.md → Languages), on the player's ship: by race how far each is. The lab writes it every tick; a game without a lab has none, and then nobody asks for a language.</summary>
    public struct Tongues
    {
        public string[] Races;
        public Tongue[] How;

        public static ulong Hash(ulong h, in Tongues t)
        {
            for (int i = 0; i < t.Races.Length; i++) if (t.How[i] != Tongue.Unknown) h = SimHash.Mix(SimHash.Text(h, t.Races[i]), (ulong)t.How[i]);
            return h;
        }
    }

    /// <summary>A race's station buys and sells only with somebody who speaks its language: what Trade and Paints ask before they deal.</summary>
    public static class Speech
    {
        public static Tongue Of(World world, int ship, string race)
        {
            var store = world.Find<Tongues>();
            if (string.IsNullOrEmpty(race) || store == null || !store.Has(ship)) return Tongue.Known;
            var t = store.Get(ship);
            var i = Array.IndexOf(t.Races, race);
            return i < 0 ? Tongue.Known : t.How[i];
        }

        /// <summary>The station of this dock does not trade with the player yet.</summary>
        public static bool Locked(World world, int ship, in Dock dock) => Of(world, ship, dock.Race) != Tongue.Known;

        /// <summary>The race as it is written: "Krett".</summary>
        public static string NameOf(string race) => string.IsNullOrEmpty(race) ? "" : char.ToUpperInvariant(race[0]) + race.Substring(1);

        /// <summary>Why the station does not trade (one line), or null when it does.</summary>
        public static string WhyNot(World world, int ship, in Dock dock) => Locked(world, ship, dock) ? "They speak only " + NameOf(dock.Race) + "." : null;

        /// <summary>What the player can do about it: find pieces, study the book, or wait for the lab.</summary>
        public static string Hint(World world, int ship, in Dock dock)
        {
            switch (Of(world, ship, dock.Race))
            {
                case Tongue.Unknown: return "Old " + NameOf(dock.Race) + " wrecks hold pieces of their books.";
                case Tongue.HasBook: return "You have their whole book: study it in the lab.";
                case Tongue.Studied: return "The lab is studying their book.";
                default: return null;
            }
        }
    }
}
