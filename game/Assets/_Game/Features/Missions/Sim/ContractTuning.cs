using System.Collections.Generic;
using GD.Data;

namespace GD.Features.Missions.Sim
{
    /// <summary>One place a Deliver contract can go (data/contracts.json "deliver" → "routes"): a star system (an id of data/systems.json) that has a station, its name for the screens, that station's name and the jumps from the exchange's system
    /// (a test checks them against the star map). The pay is the pieces times these jumps times <see cref="DeliverTuning.Rate"/>.</summary>
    public sealed class DeliverRoute
    {
        public string System { get; }
        public string Name { get; }
        public string Station { get; }
        public int Jumps { get; }

        internal DeliverRoute(Fields f)
        {
            System = f.String("system"); Name = f.String("name"); Station = f.String("station"); Jumps = f.Int("jumps");
            if (System.Length == 0 || System.Length > 32) throw f.Bad("system", $"is \"{System}\", must be 1 to 32 characters");
            if (Name.Length == 0 || Name.Length > 24) throw f.Bad("name", $"has {Name.Length} characters, must be 1 to 24");
            if (Station.Length == 0 || Station.Length > 32) throw f.Bad("station", $"has {Station.Length} characters, must be 1 to 32");
            if (Jumps < 1 || Jumps > 100) throw f.Bad("jumps", $"is {Jumps}, must be 1 to 100");
        }
    }

    /// <summary>One size of the big Deliver jobs (data/contracts.json "deliver" → "hauls"; the user, 2026-12-31: the need for a Transporter's grid): <see cref="N"/> pieces at once, offered to pilots of level <see cref="Level"/> to
    /// <see cref="Until"/>, more than any class but <see cref="Ship"/> (and bigger ones that come later) holds with the Cargo modules of that level (a test proves it).</summary>
    public sealed class Haul
    {
        public int N { get; }
        public int Level { get; }
        /// <summary>The last level it is offered at (data "until"; left out: for good).</summary>
        public int Until { get; }
        public string Ship { get; }
        /// <summary>The lode it pays per piece and jump, when it is not <see cref="DeliverTuning.Rate"/> (0): the biggest would pay far more than anything else.</summary>
        public float Rate { get; }

        internal Haul(Fields f)
        {
            N = f.Int("n"); Level = f.Int("level"); Until = f.Has("until") ? f.Int("until") : int.MaxValue; Ship = f.String("ship");
            if (N < 1 || N > 1000000) throw f.Bad("n", $"is {N}, must be 1 to 1000000");
            if (Level < 1 || Level > 500) throw f.Bad("level", $"is {Level}, must be 1 to 500");
            if (f.Has("until") && Until > 500) throw f.Bad("until", $"is {Until}, must be at most 500");
            if (Until < Level) throw f.Bad("until", $"is {Until}, must not be below the level {Level}");
            if (f.Has("rate")) { Rate = f.Float("rate"); if (Rate <= 0f || Rate > 100f) throw f.Bad("rate", $"is {Rate}, must be above 0 and at most 100"); }
        }

        public bool At(int level) => level >= Level && level <= Until;
    }

    /// <summary>How Deliver contracts are offered (data/contracts.json "deliver"): goods of the exchange carried to a station in another star system. <see cref="Offers"/> of them come after the collect offers, each
    /// <see cref="Amounts"/> pieces of one of <see cref="Resources"/> to one of <see cref="Routes"/>, paying pieces x jumps x <see cref="Rate"/> Lode; Earth's words are <see cref="Lines"/> with {n}, {ore}, {to} and {station} filled in.</summary>
    public sealed class DeliverTuning
    {
        public float Rate { get; }
        public int Offers { get; }
        public int[] Amounts { get; }
        public string[] Resources { get; }
        public DeliverRoute[] Routes { get; }
        public string[] Lines { get; }
        /// <summary>The big jobs and Earth's words for them (none in a data set without them).</summary>
        public Haul[] Hauls { get; }
        public string[] HaulLines { get; }
        /// <summary>A technology (data/technologies.json) the pilot must own before Deliver contracts are offered; null: from the start.</summary>
        public string Technology { get; }

        internal DeliverTuning(Fields f)
        {
            Technology = f.Has("technology") ? f.String("technology") : null;
            Rate = f.Float("rate"); Offers = f.Int("offers"); Amounts = f.Ints("amounts"); Resources = f.Strings("resources"); Routes = f.Records("routes", g => new DeliverRoute(g)); Lines = f.Strings("lines");
            Hauls = f.Has("hauls") ? f.Records("hauls", g => new Haul(g)) : new Haul[0]; HaulLines = Hauls.Length > 0 ? f.Strings("haulLines") : new string[0];
            if (Hauls.Length > 0 && HaulLines.Length == 0) throw f.Bad("haulLines", $"is empty");
            foreach (var h in Hauls) if (System.Array.IndexOf(Amounts, h.N) >= 0) throw f.Bad("hauls", $"has {h.N}, which is one of the amounts too");
            if (!(Rate >= 0 && Rate <= 1000)) throw f.Bad("rate", $"is {Rate}, must be 0 to 1000");
            if (Offers < 1 || Offers > 6) throw f.Bad("offers", $"is {Offers}, must be 1 to 6");
            if (Amounts.Length == 0 || Amounts.Length > 32) throw f.Bad("amounts", $"has {Amounts.Length}, must be 1 to 32");
            foreach (var a in Amounts) if (a < 1 || a > 100000) throw f.Bad("amounts", $"has {a}, must be 1 to 100000");
            if (Resources.Length == 0) throw f.Bad("resources", $"is empty");
            if (Routes.Length == 0) throw f.Bad("routes", $"is empty");
            if (Lines.Length == 0) throw f.Bad("lines", $"is empty");
            var seen = new HashSet<string>();
            foreach (var r in Routes) if (!seen.Add(r.System)) throw f.Bad("routes", $"has the system \"{r.System}\" twice");
        }

        /// <summary>Is a job of so many pieces one of the big ones?</summary>
        public bool IsHaul(int n)
        {
            foreach (var h in Hauls) if (h.N == n) return true;
            return false;
        }

        /// <summary>The route to a system (an id), or null when the exchange sends nothing there.</summary>
        public DeliverRoute Route(string system)
        {
            foreach (var r in Routes) if (r.System == system) return r;
            return null;
        }
    }

    /// <summary>What the exchange can ask for once the pilot has reached a system (data/contracts.json "ores"): the ores of its rocks, with its name and zone for the screens (a test checks them against data/orefield.json and systems.json).</summary>
    public sealed class SystemOres
    {
        public string System { get; }
        public string Name { get; }
        public string Zone { get; }
        /// <summary>How many seconds Earth's words need to a ship there (data "relay"): slower the further you go.</summary>
        public float Relay { get; }
        public string[] Resources { get; }

        internal SystemOres(Fields f)
        {
            System = f.String("system"); Name = f.String("name"); Zone = f.String("zone"); Relay = f.Float("relay"); Resources = f.Strings("resources");
            if (!(Relay > 0 && Relay <= 2592000)) throw f.Bad("relay", $"is {Relay}, must be above 0 and at most 2592000 seconds (30 days)");
            if (Name.Length == 0 || Name.Length > 24) throw f.Bad("name", $"has {Name.Length} characters, must be 1 to 24");
            if (System.Length == 0 || System.Length > 32) throw f.Bad("system", $"is \"{System}\", must be 1 to 32 characters");
            if (Resources.Length == 0) throw f.Bad("resources", $"is empty");
        }
    }

    /// <summary>How contracts are offered, data/contracts.json (one entry, "default"): the station they come from and are handed in at , how many may be taken (<see cref="Slots"/>) and offered at once,
    /// how often the offers change, the pay over the market (<see cref="Collect"/>, design/gdd-data.js → shipRules.contracts.collect), the amounts (<see cref="Loads"/> holds of the ship's class, rounded to <see cref="Step"/>), the ores of the systems the pilot has reached (<see cref="Ores"/>), and Earth's lines.
    /// The optional <see cref="Deliver"/> adds the contracts that carry goods to another system.</summary>
    public sealed class ContractTuning : IEntry, ILinks
    {
        public const string Default = "default";

        public string Id { get; }
        public string From { get; }
        public int Slots { get; }
        public int Offers { get; }
        public float RefreshMinutes { get; }
        public float Collect { get; }
        public float[] Loads { get; }
        public int Step { get; }
        public SystemOres[] Ores { get; }
        public string[] Lines { get; }
        /// <summary>What every contract asks of the ship besides its pieces (data "needs").</summary>
        public Needs Needs { get; }
        /// <summary>The XP it pays (data "xp"; tools/check keeps it equal to data/xp.json, Missions does not read Levels), the level the pilot should have (data "rec", 0 = no advice) and the best ship class for it (data "bestShip", "" = any). Shown only.</summary>
        public int Xp { get; }
        public int Rec { get; }
        public string BestShip { get; }
        /// <summary>The Deliver contracts; null when the data has none.</summary>
        public DeliverTuning Deliver { get; }
        /// <summary>The Hunt contracts; null when the data has none.</summary>
        public HuntTuning Hunt { get; }

        public ContractTuning(Fields f)
        {
            Id = f.String("id"); From = f.String("from"); Slots = f.Int("slots"); Offers = f.Int("offers"); RefreshMinutes = f.Float("refreshMinutes"); Collect = f.Float("collect");
            Loads = f.Floats("loads"); Step = f.Int("step"); Ores = f.Records("ores", g => new SystemOres(g)); Lines = f.Strings("lines");
            Xp = f.Int("xp"); Rec = f.Has("rec") ? f.Int("rec") : 0; BestShip = f.Has("bestShip") ? f.String("bestShip") : "";
            if (Xp < 0 || Xp > 100000) throw f.Bad("xp", $"is {Xp}, must be 0 to 100000");
            if (Rec < 0 || Rec > 500) throw f.Bad("rec", $"is {Rec}, must be 0 to 500");
            if (BestShip.Length > 24) throw f.Bad("bestShip", $"has {BestShip.Length} characters, must be at most 24");
            Needs = Needs.Read(f);
            Deliver = f.Has("deliver") ? f.Object("deliver", g => new DeliverTuning(g)) : null;
            Hunt = f.Has("hunt") ? f.Object("hunt", g => new HuntTuning(g)) : null;
            if (Slots < 1 || Slots > 8) throw f.Bad("slots", $"is {Slots}, must be 1 to 8 (the save holds at most 8)");
            if (Offers < 1 || Offers > 12) throw f.Bad("offers", $"is {Offers}, must be 1 to 12");
            if (!(RefreshMinutes >= 0.5f && RefreshMinutes <= 600)) throw f.Bad("refreshMinutes", $"is {RefreshMinutes}, must be 0.5 to 600");
            if (!(Collect >= 0 && Collect <= 10)) throw f.Bad("collect", $"is {Collect}, must be 0 to 10");
            if (Step < 1 || Step > 1000) throw f.Bad("step", $"is {Step}, must be 1 to 1000");
            if (Loads.Length == 0 || Loads.Length > 32) throw f.Bad("loads", $"has {Loads.Length}, must be 1 to 32");
            foreach (var l in Loads) if (!(l >= 0.1f && l <= 20f)) throw f.Bad("loads", $"has {l}, must be 0.1 to 20 holds");
            if (Ores.Length == 0) throw f.Bad("ores", $"is empty");
            var once = new HashSet<string>();
            foreach (var o in Ores) if (!once.Add(o.System)) throw f.Bad("ores", $"has the system \"{o.System}\" twice");
            if (Lines.Length == 0) throw f.Bad("lines", $"is empty");
            int deliver = Deliver?.Offers ?? 0, big = Deliver?.Hauls.Length ?? 0, hunt = Hunt?.Offers ?? 0;
            if (Offers + deliver + big + hunt > 12) throw f.Bad("offers", $"{Offers} collect, {deliver} deliver, {big} big and {hunt} hunt offers are more than the 12 a table shows");
            if (Hunt != null)
                foreach (var p in Hunt.Prey) if (!once.Contains(p.System)) throw f.Bad("hunt", $"has prey in \"{p.System}\", which is not one of the ores' systems");
        }

        public IEnumerable<(string Topic, string Id)> Links()
        {
            foreach (var o in Ores) foreach (var r in o.Resources) yield return ("resources", r);
            if (Deliver != null) foreach (var r in Deliver.Resources) yield return ("resources", r);
            if (Deliver?.Technology != null) yield return ("technologies", Deliver.Technology);
            if (Needs.Mission != null) yield return ("missions", Needs.Mission);
        }

        /// <summary>The ores of a system (an id), or null when it has none here.</summary>
        public SystemOres OresOf(string system)
        {
            foreach (var s in Ores) if (s.System == system) return s;
            return null;
        }

        public static Topic<ContractTuning> Topic() => new Topic<ContractTuning>("contracts", f => new ContractTuning(f));

        public static ContractTuning Of(DataSet data)
        {
            foreach (var e in data.Get(Topic())) if (e.Id == Default) return e;
            throw new DataException(new[] { "contracts.json: no entry \"default\"" });
        }
    }
}
