using System.Collections.Generic;
using System.Globalization;
using GD.Core.Sim;
using GD.Data;

namespace GD.Features.Missions.Sim
{
    /// <summary>A story mission the game can play, one entry of data/missions.json (the words come from design/story-data.js → missions): a main one, in story order, or one of a side story (<see cref="Side"/>), each paid <see cref="Lode"/>, <see cref="Antimatter"/> and the XP of data/xp.json "mission".
    /// <see cref="Learn"/> is the line it adds to the history page. Its <see cref="Kind"/> is <see cref="Collect"/> (the default: bring <see cref="N"/> of a resource to the dock of a station, at home or in <see cref="StationSystem"/>, a part at a time) or
    /// <see cref="Deliver"/> (load <see cref="Cargo"/> at the station, then fly to <see cref="Goal"/>; no resource, no amount) or <see cref="Find"/> (fly to <see cref="Goal"/>: no cargo, no station) or <see cref="Hunt"/> (destroy <see cref="N"/> ships in the system of <see cref="PlaceSystem"/>: no station, finishes by itself). It may name what it <see cref="Gives"/>.</summary>
    public sealed class MainMission : IEntry, ILinks
    {
        public const string Collect = "collect", Deliver = "deliver", Find = "find", Hunt = "hunt";
        /// <summary>Sell <see cref="N"/> of a resource at any station that takes it; or get away alive (<see cref="Words"/> says how) from a pack that has called the next one.</summary>
        public const string Sell = "sell", Escape = "escape";
        /// <summary>Who a hunt is against, as the screens say it (the Sieve holds only these, so no kill is checked for it).</summary>
        public const string Foe = "Wakeful";

        public string Id { get; }
        public string Arc { get; }
        /// <summary>The galaxy a main mission's story is told in, as the list says it; null for a side one, which is in no chapter.</summary>
        public string Chapter => Side ? null : Arc == "ember" ? "Ember Reach" : Arc == "shroud" ? "Shroud" : Arc == "halo" ? "The Halo" : "Milky Way";
        public string Name { get; }
        public string Kind { get; }
        public string Resource { get; }
        public int N { get; }
        public string Station { get; }
        /// <summary>The system of a collect mission's station when it is not the exchange's (data "stationSystem", an id of data/systems.json); null: it is handed in at home.</summary>
        public string StationSystem { get; }
        /// <summary>A collect mission of salvage or an alien drop (data "salvage": true): it lies with the salvage, not in the hold, so no room is asked for it and no place to mine it is named.</summary>
        public bool Salvaged { get; }
        public int Lode { get; }
        public int Antimatter { get; }
        public string Ask { get; }
        public string Learn { get; }
        /// <summary>What a delivery carries, as the HUD says it ("the parts"); null for a collect mission.</summary>
        public string Cargo { get; }
        /// <summary>Where a delivery goes (null for a collect mission).</summary>
        public Destination Goal { get; }
        /// <summary>The marks of a find that is a trail, in the order they are found (data "trail"; the first is <see cref="Goal"/>); empty for one that has a single place. <see cref="N"/> is how many.</summary>
        public Destination[] Marks { get; } = System.Array.Empty<Destination>();
        /// <summary>A trail to be flown unseen (data "unseen"): from its first mark on the ship's lights are off and enemies see it only from this share of the distance; who is found, or fires, starts again at the first mark. 0: an ordinary trail.</summary>
        public float Unseen { get; }
        /// <summary>A find flown quietly (data "quiet"): nearer than <see cref="QuietFrom"/> cells to its place the ship may fly at most at this share of its top speed, else it is not let in and has to come again. 0: an ordinary find.</summary>
        public float Quiet { get; }
        public float QuietFrom { get; }
        /// <summary>The place of a find is a sound to follow (data "voice": true): the View draws its waves.</summary>
        public bool Voice { get; }
        /// <summary>Where the mission sends the pilot after that much progress: the next mark of a trail, else <see cref="Goal"/>.</summary>
        public Destination To(int progress) => Marks.Length == 0 ? Goal : Marks[System.Math.Max(0, System.Math.Min(progress, Marks.Length - 1))];
        /// <summary>Where a collect mission's resource is found: a star system (an id of data/systems.json) and its name for the HUD ("The Narrows"); null for a mission that sends nowhere.</summary>
        public string PlaceSystem { get; }
        public string PlaceWhere { get; }
        /// <summary>What finishing it gives besides the lode: an id (<see cref="MissionsFeature.GaveOf"/> builds the event type from it) and the name the screen shows; null when it gives nothing.</summary>
        public string Gives { get; }
        public string GivesName { get; }
        /// <summary>Earth cannot know what finishing it gives: the Missions screen shows the technology as ??? while the order is open.</summary>
        public bool Secret { get; }
        /// <summary>The chain that teaches the first minutes (see <see cref="MissionStep"/>); empty for a mission that has none.</summary>
        public MissionStep[] Steps { get; }
        /// <summary>What it asks of the ship and the pilot (data "needs"; <see cref="Needs.None"/> when absent).</summary>
        public Needs Needs { get; }
        /// <summary>The XP it pays (data "xp"; tools/check keeps it equal to data/xp.json, Missions does not read Levels), the level the pilot should have (data "rec", 0 = no advice) and the best ship class for it (data "bestShip", "" = any). Shown only.</summary>
        public int Xp { get; }
        public int Rec { get; }
        public string BestShip { get; }

        /// <summary>A mission of a side story (data "side": true), of the story <see cref="Arc"/> names (data "thread"): it runs beside the main mission and opens when the one before it in that story and every mission of <see cref="After"/> are done.
        /// It is a find with one place (flown quietly or not) or a hunt for one ship (<see cref="Aimed"/>, <see cref="Drives"/>), which finish by themselves, or a collect, handed in a part at a time like a main one. It may give a technology.</summary>
        public bool Side { get; }
        /// <summary>A side mission after which its story goes on with one the game does not have yet (data "more": true): with the last of the list done the story is not finished, and nothing is given for it.</summary>
        public bool More { get; }
        /// <summary>The ship that stands for a side find on its card (data "model": a model of its story's people, as a hunt's card shows its prey); null: none, and the card has the sign of a find, as a main one's.</summary>
        public string Model { get; }
        /// <summary>The missions, main or side (ids), that must be done before a side one opens (data "after"); empty for a main one, which comes after the one before it in the list.</summary>
        public string[] After { get; } = System.Array.Empty<string>();
        /// <summary>A side hunt for one enemy of its system (data "kill", an id of data/foes.json, with "foe": its name and "to": where it lives): only the player's own kill of it counts. Null otherwise.</summary>
        public string Kill { get; }
        /// <summary>A hunt for one ship at one place: a lair's boss (<see cref="Lair"/>) or one enemy (<see cref="Kill"/>).</summary>
        public bool Aimed => Lair != null || Kill != null;
        /// <summary>The ship an aimed hunt is for, as a sentence says it: "the Listener", or a proper name by itself (data "named": true): "Oru".</summary>
        public string Quarry => named ? Prey : "the " + Prey;
        readonly bool named;

        /// <summary>The mission has a place to go (<see cref="Goal"/>): a delivery or a find.</summary>
        public bool Delivers => Kind == Deliver || Kind == Find;

        /// <summary>The cargo is loaded at the station first (a delivery); a find has nothing to load: fly there and look.</summary>
        public bool Loads => Kind == Deliver;

        /// <summary>A hunt for the boss of one lair (data "lair", an id of data/lairs.json, with "to": where it is) and its name for the screens (data "foe"); null: any ships of its system count, and they are <see cref="Foe"/>.</summary>
        public string Lair { get; }
        public string Prey { get; } = Foe;

        /// <summary>A hunt for ships nobody can kill (data "drives": true, with "foe": the Hush, and "to": where they come from): one that falls apart in that system counts, not a kill.</summary>
        public bool Drives { get; }

        /// <summary>Kills of <see cref="N"/> ships in <see cref="PlaceSystem"/> finish it by itself: no hand-in, no station.</summary>
        public bool Hunts => Kind == Hunt;

        /// <summary>What the pilot does counts by itself: a hunt, a sale, an escape. Nothing is handed in.</summary>
        public bool Counts => Kind == Hunt || Kind == Sell || Kind == Escape;

        /// <summary>What an escape asks, in words ("leave before the fifth Krett"); null for the other kinds.</summary>
        public string Words { get; }

        /// <summary>What it pays besides Lode, Antimatter and a technology, in words ("20 pieces of Krett books"; who gives it listens for the mission's own event); null for nothing.</summary>
        public string Extra { get; }

        /// <summary>A counting mission's line in the lists: "Destroy 3 / 5 Wakeful", "Sell 40 / 200 Aurelite"; an escape has no number to show.</summary>
        public string Count(int progress, string resourceName) =>
            Kind == Escape ? char.ToUpperInvariant(Words[0]) + Words.Substring(1)
            : Aimed ? "Destroy " + Quarry
            : (Kind == Sell ? "Sell " : Drives ? "Drive off " : "Destroy ") + progress.ToString(CultureInfo.InvariantCulture) + " / " + N.ToString(CultureInfo.InvariantCulture) + " " + (Kind == Sell ? resourceName : Prey);

        /// <summary>The place's name for the screens ("The Narrows", "The Fence"); null when the mission sends nowhere.</summary>
        public string Where => PlaceWhere ?? Goal?.Where;

        /// <summary>What to do, short and imperative, for the HUD and the screens: "fly to the impossible star", "destroy 5 Wakeful"; a collect says "bring 200 Copper" from <paramref name="resourceName"/>, a delivery "carry the parts to the miners".</summary>
        public string Objective(string resourceName = null) =>
            Kind == Escape ? Words
            : Kind == Sell ? "sell " + N.ToString(CultureInfo.InvariantCulture) + " " + resourceName
            : Aimed ? "destroy " + Quarry
            : Drives ? (N == 1 ? "drive off one of the " : "drive off " + N.ToString(CultureInfo.InvariantCulture) + " ") + Prey
            : Kind == Hunt ? "destroy " + N.ToString(CultureInfo.InvariantCulture) + " " + Foe
            : Kind == Find ? "fly to " + Goal.Who
            : Kind == Deliver ? "carry " + Cargo + " to " + Goal.Who
            : "bring " + N.ToString(CultureInfo.InvariantCulture) + " " + resourceName;

        public MainMission(Fields f)
        {
            Id = f.String("id"); Arc = f.String("thread"); Name = f.String("name");
            Kind = f.Has("kind") ? f.String("kind") : Collect;
            Side = f.Has("side") && f.Bool("side");
            More = f.Has("more") && f.Bool("more");
            Model = f.Has("model") ? f.String("model") : null;
            if (f.Has("after")) After = f.Strings("after");
            named = f.Has("named") && f.Bool("named");
            Station = (Kind == Find || Counts) && !f.Has("station") ? "" : f.String("station");
            Lode = f.Int("lode"); Ask = f.String("ask"); Learn = f.String("learn");
            if (Kind != Collect && Kind != Deliver && Kind != Find && !Counts) throw f.Bad("kind", $"is \"{Kind}\", must be \"{Collect}\", \"{Deliver}\", \"{Find}\", \"{Hunt}\", \"{Sell}\" or \"{Escape}\"");
            if (Kind == Sell && Station.Length == 0) throw f.Bad("station", $"is missing: a sale names a station that surely takes it");
            Extra = f.Has("extra") ? f.String("extra") : null;
            if (Extra != null && (Extra.Length < 1 || Extra.Length > 32)) throw f.Bad("extra", $"has {Extra.Length} characters, must be 1 to 32");
            if (Kind == Collect || Counts)
            {
                if (Kind == Collect || Kind == Sell) Resource = f.String("resource");
                if (Kind == Escape)
                {
                    Words = f.String("goal");
                    if (Words.Length < 1 || Words.Length > 40) throw f.Bad("goal", $"has {Words.Length} characters, must be 1 to 40");
                }
                N = Kind == Escape ? 2 : f.Int("n");   // an escape: 1 once the pack has called, 2 when the pilot got away
                if (N < 1 || N > 100000) throw f.Bad("n", $"is {N}, must be 1 to 100000");
                if (f.Has("place"))
                {
                    var place = f.Object("place", g => (g.String("system"), g.String("where")));
                    (PlaceSystem, PlaceWhere) = place;
                    if (PlaceSystem.Length == 0 || PlaceSystem.Length > 32) throw f.Bad("place", $"system is \"{PlaceSystem}\", must be 1 to 32 characters");
                    if (PlaceWhere.Length == 0 || PlaceWhere.Length > 24) throw f.Bad("place", $"where has {PlaceWhere.Length} characters, must be 1 to 24");
                }
                else if (Kind == Hunt && (f.Has("lair") || Side && f.Has("kill")))
                {
                    if (f.Has("lair")) Lair = f.String("lair"); else Kill = f.String("kill");
                    Prey = f.String("foe"); Goal = f.Object("to", g => new Destination(g));
                    PlaceSystem = Goal.SystemId; PlaceWhere = Goal.Where;
                    if (Lair != null && (Lair.Length < 1 || Lair.Length > 32 || Lair.IndexOf(':') >= 0)) throw f.Bad("lair", $"is \"{Lair}\", must be 1 to 32 characters without a colon");
                    if (Prey.Length < 1 || Prey.Length > 24) throw f.Bad("foe", $"has {Prey.Length} characters, must be 1 to 24");
                    if (N != 1) throw f.Bad("n", $"is {N}: a lair has one boss, a side hunt one ship");
                }
                else if (Kind == Hunt && f.Has("drives") && f.Bool("drives"))
                {
                    Drives = true; Prey = f.String("foe"); Goal = f.Object("to", g => new Destination(g));
                    PlaceSystem = Goal.SystemId; PlaceWhere = Goal.Where;
                    if (Prey.Length < 1 || Prey.Length > 24) throw f.Bad("foe", $"has {Prey.Length} characters, must be 1 to 24");
                }
                else if (Counts) throw f.Bad("place", $"is missing: a {Kind} names its system");
                if (Kind == Collect && f.Has("salvage")) Salvaged = f.Bool("salvage");
                if (Kind == Collect && f.Has("stationSystem"))
                {
                    StationSystem = f.String("stationSystem");
                    if (StationSystem.Length == 0 || StationSystem.Length > 32) throw f.Bad("stationSystem", $"is \"{StationSystem}\", must be 1 to 32 characters");
                }
            }
            else
            {
                N = 1;   // the save's progress is 0 (not loaded) or 1 (aboard)
                if (Kind == Deliver)
                {
                    Cargo = f.String("cargo");
                    if (Cargo.Length == 0 || Cargo.Length > 24) throw f.Bad("cargo", $"has {Cargo.Length} characters, must be 1 to 24");
                }
                Goal = f.Object("to", g => new Destination(g));
                if (f.Has("voice")) Voice = f.Bool("voice");
                if (f.Has("quiet"))
                {
                    (Quiet, QuietFrom) = f.Object("quiet", q => (q.Float("throttle"), q.Float("from")));
                    if (Kind != Find || f.Has("trail")) throw f.Bad("quiet", $"is on a {Kind} or a trail: only a find with one place is flown quietly");
                    if (!(Quiet >= 0.1f && Quiet < 1f)) throw f.Bad("quiet", $"throttle is {Quiet}, must be 0.1 to less than 1");
                    if (!(QuietFrom > Goal.Radius && QuietFrom <= 1000f)) throw f.Bad("quiet", $"from is {QuietFrom}, must be more than the place's radius {Goal.Radius}");
                }
                if (f.Has("trail"))
                {
                    var way = f.Pairs("trail");
                    if (Kind != Find || way.Length < 2 || way.Length > 12) throw f.Bad("trail", $"has {way.Length} marks, must be 2 to 12, on a find");
                    foreach (var (x, y) in way) if (System.Math.Abs((long)x) > 100000 || System.Math.Abs((long)y) > 100000) throw f.Bad("trail", $"{x}, {y} is not a place on the play plane");
                    if (way[0].a != Goal.At.X || way[0].b != Goal.At.Y) throw f.Bad("trail", $"begins at {way[0].a}, {way[0].b}, must begin at the place \"to\" names");
                    Marks = System.Array.ConvertAll(way, p => Goal.Moved(new Vec2(p.a, p.b)));
                    N = Marks.Length;
                    if (f.Has("unseen"))
                    {
                        Unseen = f.Float("unseen");
                        if (!(Unseen >= 0.05f && Unseen < 1f)) throw f.Bad("unseen", $"is {Unseen}, must be 0.05 to less than 1");
                    }
                }
            }
            if (f.Has("gives"))
            {
                Gives = f.String("gives"); GivesName = f.String("givesName");
                if (Gives.Length < 1 || Gives.Length > 32 || Gives.IndexOf(':') >= 0) throw f.Bad("gives", $"is \"{Gives}\", must be 1 to 32 characters without a colon");
                if (GivesName.Length < 1 || GivesName.Length > 24) throw f.Bad("givesName", $"has {GivesName.Length} characters, must be 1 to 24");
            }
            Secret = f.Has("secret") && f.Bool("secret");
            Xp = f.Int("xp"); Rec = f.Has("rec") ? f.Int("rec") : 0; BestShip = f.Has("bestShip") ? f.String("bestShip") : "";
            if (Xp < 0 || Xp > 100000) throw f.Bad("xp", $"is {Xp}, must be 0 to 100000");
            if (Rec < 0 || Rec > 500) throw f.Bad("rec", $"is {Rec}, must be 0 to 500");
            if (BestShip.Length > 24) throw f.Bad("bestShip", $"has {BestShip.Length} characters, must be at most 24");
            Needs = Needs.Read(f);
            Steps = f.Has("steps") ? f.Records("steps", g => new MissionStep(g)) : System.Array.Empty<MissionStep>();
            if (Lode < 0 || Lode > 10000000) throw f.Bad("lode", $"is {Lode}, must be 0 to 10000000");
            if (f.Has("antimatter")) Antimatter = f.Int("antimatter");
            if (Antimatter < 0 || Antimatter > 100000) throw f.Bad("antimatter", $"is {Antimatter}, must be 0 to 100000");
            if (Steps.Length > 16) throw f.Bad("steps", $"has {Steps.Length}, must be at most 16");
            if (!Side && After.Length > 0) throw f.Bad("after", $"is on a main mission: those come in the order of the list");
            if (Side && (After.Length < 1 || After.Length > 4)) throw f.Bad("after", $"has {After.Length} missions, a side mission names 1 to 4");
            if (Side && (Arc.Length == 0 || Arc.Length > 24)) throw f.Bad("thread", $"has {Arc.Length} characters, must be 1 to 24");
            if (Side && !(Kind == Collect || Kind == Find && Marks.Length == 0 || Kind == Hunt && (Aimed || Drives && N == 1))) throw f.Bad("kind", $"is \"{Kind}\": a side mission is a collect, a find with one place (no trail), or a hunt with \"lair\", \"kill\" or \"drives\" (one ship)");
            if (Side && Steps.Length > 0) throw f.Bad("steps", $"are on a side mission: only a main one teaches");
            if (Model != null && (!Side || Kind != Find || Model.Length < 1 || Model.Length > 32)) throw f.Bad("model", $"is \"{Model}\": the ship on the card of a side find, 1 to 32 characters");
            if (!Side && More) throw f.Bad("more", $"is on a main mission: it says of a side story that it goes on");
            var seen = new HashSet<string>();
            foreach (var s in Steps) if (!seen.Add(s.Id)) throw f.Bad("steps", $"has the id \"{s.Id}\" twice");
        }

        public IEnumerable<(string Topic, string Id)> Links()
        {
            if (Resource != null) yield return ("resources", Resource);
            if (Needs.Mission != null) yield return ("missions", Needs.Mission);
            foreach (var after in After) yield return ("missions", after);
            if (Kill != null) yield return ("foes", Kill);
            if (Gives != null) yield return ("technologies", Gives);
            foreach (var s in Steps) foreach (var l in s.Links()) yield return l;
        }

        public static Topic<MainMission> Topic() => new Topic<MainMission>("missions", f => new MainMission(f));
    }
}
