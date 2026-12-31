using System.Collections.Generic;
using GD.Data;

namespace GD.Features.Missions.Sim
{
    /// <summary>One kind of enemy a Hunt contract may name (data/contracts.json "hunt" → "prey" → "foes"): an id of data/foes.json, its name in the plural for the screens ("Krett scouts") and
    /// the Lode for each one destroyed (what a job pays an hour: <c>node tools/balance.js --hunt</c>).</summary>
    public sealed class PreyFoe
    {
        public string Foe { get; }
        public string Name { get; }
        public int Pay { get; }

        internal PreyFoe(Fields f)
        {
            Foe = f.String("foe"); Name = f.String("name"); Pay = f.Int("pay");
            if (Foe.Length == 0 || Foe.Length > 32 || Foe.IndexOf(' ') >= 0 || Foe.IndexOf(':') >= 0) throw f.Bad("foe", $"is \"{Foe}\", must be 1 to 32 characters without a space or a colon");
            if (Name.Length == 0 || Name.Length > 24) throw f.Bad("name", $"has {Name.Length} characters, must be 1 to 24");
            if (Pay < 1 || Pay > 1000000) throw f.Bad("pay", $"is {Pay}, must be 1 to 1000000");
        }
    }

    /// <summary>The enemies of one star system the exchange pays for (data/contracts.json "hunt" → "prey"; its name and zone are those of "ores").</summary>
    public sealed class Prey
    {
        public string System { get; }
        /// <summary>The jumps from the exchange (a test checks them against the star map).</summary>
        public int Jumps { get; }
        /// <summary>The Lode for the flight there and back, whatever the number of enemies: more for a system further from Earth.</summary>
        public int Way { get; }
        public PreyFoe[] Foes { get; }

        internal Prey(Fields f)
        {
            System = f.String("system"); Jumps = f.Int("jumps"); Way = f.Int("way"); Foes = f.Records("foes", g => new PreyFoe(g));
            if (System.Length == 0 || System.Length > 32) throw f.Bad("system", $"is \"{System}\", must be 1 to 32 characters");
            if (Jumps < 1 || Jumps > 100) throw f.Bad("jumps", $"is {Jumps}, must be 1 to 100");
            if (Way < 0 || Way > 10000000) throw f.Bad("way", $"is {Way}, must be 0 to 10000000");
            if (Foes.Length == 0) throw f.Bad("foes", $"is empty");
            var seen = new HashSet<string>();
            foreach (var p in Foes) if (!seen.Add(p.Foe)) throw f.Bad("foes", $"has \"{p.Foe}\" twice");
        }

        /// <summary>The entry of a foe (an id), or null when the exchange does not pay for it here.</summary>
        public PreyFoe Of(string foe)
        {
            foreach (var p in Foes) if (p.Foe == foe) return p;
            return null;
        }
    }

    /// <summary>How Hunt contracts are offered (data/contracts.json "hunt"): <see cref="Offers"/> of them come after the collect and Deliver ones, each to destroy one of <see cref="Counts"/> enemies of one kind in a system the pilot has reached
    /// (<see cref="Prey"/>); Earth's words are <see cref="Lines"/> with {n}, {ship} and {place} filled in.</summary>
    public sealed class HuntTuning
    {
        public int Offers { get; }
        public int[] Counts { get; }
        public string[] Lines { get; }
        public Prey[] Prey { get; }

        internal HuntTuning(Fields f)
        {
            Offers = f.Int("offers"); Counts = f.Ints("counts"); Lines = f.Strings("lines"); Prey = f.Records("prey", g => new Prey(g));
            if (Offers < 1 || Offers > 6) throw f.Bad("offers", $"is {Offers}, must be 1 to 6");
            if (Counts.Length == 0 || Counts.Length > 16) throw f.Bad("counts", $"has {Counts.Length}, must be 1 to 16");
            foreach (var n in Counts) if (n < 1 || n > 1000) throw f.Bad("counts", $"has {n}, must be 1 to 1000");
            if (Lines.Length == 0) throw f.Bad("lines", $"is empty");
            if (Prey.Length == 0) throw f.Bad("prey", $"is empty");
            var seen = new HashSet<string>();
            foreach (var p in Prey) if (!seen.Add(p.System)) throw f.Bad("prey", $"has the system \"{p.System}\" twice");
        }

        /// <summary>The prey of a system (an id), or null when it has none.</summary>
        public Prey In(string system)
        {
            foreach (var p in Prey) if (p.System == system) return p;
            return null;
        }
    }
}
