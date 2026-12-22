using System.Collections.Generic;
using System.Globalization;
using GD.Core.Sim;
using GD.Data;

namespace GD.Features.Missions.Sim
{
    /// <summary>The missions feature (task missions-slice; docs/design/08-progress.md → Contracts, 09-world.md): the main missions of data/missions.json, one after the other (collect ones, handed in from the cargo, and delivery ones: loaded at the station, handed over by flying to their place; what a mission gives is said as an event, <see cref="Gave"/>), and the contracts
    /// Earth Station Control offers (data/contracts.json): collect jobs that pay above the market. Both are handed in at a station's dock from the cargo, a part at a time. Lode go through Core's
    /// <see cref="Wallet"/> (Trade folds them into the purse; without Trade nothing is paid), XP through the events <see cref="ContractDone"/> and <see cref="MissionDone"/> (data/xp.json).
    /// Its lines in App/Sim/FeatureList.cs are <see cref="Topics"/> and <see cref="Systems"/>; its View is MissionsView.</summary>
    public static class MissionsFeature
    {
        /// <summary>Take an offered contract: <c>missions.accept:&lt;offer index&gt;</c> (use <see cref="AcceptOf"/>). Anywhere (orders come by relay), while a slot is free.</summary>
        public const string Accept = "missions.accept";
        /// <summary>Give up an accepted contract, nothing lost but what was handed in: <c>missions.drop:&lt;index&gt;</c>.</summary>
        public const string Drop = "missions.drop";
        /// <summary>Hand in the cargo for the main mission (<c>missions.give:m</c>) or a contract (<c>missions.give:c&lt;index&gt;</c>, use <see cref="GiveOf"/>). Only over its station's dock.</summary>
        public const string Give = "missions.give";
        /// <summary>Show one order on the HUD: <c>missions.track:m</c>, <c>missions.track:c&lt;index&gt;</c> or <c>missions.track:-</c> (none).</summary>
        public const string Track = "missions.track";
        /// <summary>A contract was finished: entity = the ship, other = the lode it paid.</summary>
        public const string ContractDone = "contract.done";
        /// <summary>A main mission was finished: entity = the ship, other = the lode it paid.</summary>
        public const string MissionDone = "mission.done";
        /// <summary>The same with the mission's id in the name, for who waits for one mission (data/skilltuning.json).</summary>
        public static string DoneOf(string mission) => MissionDone + ":" + mission;
        /// <summary>A main mission that gives something was finished (or, in a game loaded after that, is seen to be done): entity = the ship; the type is <see cref="GaveOf"/> of what it gives ("mission.gave:jump-drive"),
        /// so data names who reacts (data/jump.json "giveEvents") and this feature names no other. It is emitted again in the first tick of a loaded game, for every mission done: a gift lost with an old save arrives.</summary>
        public const string Gave = "mission.gave";
        /// <summary>The event Combat emits for a ship lost (the event's type, named here so Missions names no Combat type): its Other is the wreck, 0 for the player's own end, so Other above 0 is a kill.</summary>
        public const string ShipDestroyed = "ship.destroyed";
        /// <summary>The order key of the main mission (for <see cref="Give"/> and <see cref="Track"/>).</summary>
        public const string Main = "m";

        public static string AcceptOf(int offer) => Accept + ":" + offer.ToString(CultureInfo.InvariantCulture);
        public static string DropOf(int contract) => Drop + ":" + contract.ToString(CultureInfo.InvariantCulture);
        public static string Contract(int index) => "c" + index.ToString(CultureInfo.InvariantCulture);
        public static string GiveOf(string order) => Give + ":" + order;
        /// <summary>The event type for a mission that gives <paramref name="gives"/> (its id in data/missions.json).</summary>
        public static string GaveOf(string gives) => Gave + ":" + gives;
        public static string TrackOf(string order) => Track + ":" + (order ?? "-");

        /// <summary>Skip the teaching chain of the main mission: <c>missions.skip</c>. The mission goes on as the plain collect.</summary>
        public const string Skip = "missions.skip";

        public static Topic[] Topics() => new Topic[] { MainMission.Topic(), ContractTuning.Topic(), Technology.Topic(), HoloTuning.Topic() };

        /// <summary>Whether the pilot owns the technology: a mission that gives it is done. Locked until then, in every ship.</summary>
        public static bool Owns(IReadOnlyList<MainMission> missions, in Orders o, string technology)
        {
            if (o.MainDone == null) return false;
            for (int i = 0; i < missions.Count; i++) if (missions[i].Gives == technology && o.MainDone.Contains(missions[i].Id)) return true;
            return false;
        }

        /// <param name="system">The star system this Sim lays out (an id of data/systems.json; none: the start kit's): a delivery is handed over only there. The game's composition root says it, as it gives Jump its arcs.</param>
        public static ISystem[] Systems(DataSet data, string system = null) => new ISystem[] { new MissionsSystem(data, system ?? StartKit.Of(data).SystemId) };

        /// <summary>The main mission the player is on: the first of data/missions.json not done, or null when all are done.</summary>
        public static MainMission Current(DataSet data, in Orders o) => Current(data.Get(MainMission.Topic()), o);

        /// <summary>The same from the list <c>data.Get(MainMission.Topic())</c>, which a caller that asks every tick or frame reads once: this allocates nothing.</summary>
        public static MainMission Current(IReadOnlyList<MainMission> missions, in Orders o)
        {
            for (int i = 0; i < missions.Count; i++) if (o.MainDone == null || !o.MainDone.Contains(missions[i].Id)) return missions[i];
            return null;
        }

        /// <summary>The step of the main mission's chain that is open, or null when there is none (no mission, a mission without steps, or a chain that is finished or skipped).</summary>
        public static MissionStep OpenStep(DataSet data, in Orders o) => OpenStep(data.Get(MainMission.Topic()), o);

        /// <summary>The same from the list of missions (allocation-free, see <see cref="Current(IReadOnlyList{MainMission}, in Orders)"/>).</summary>
        public static MissionStep OpenStep(IReadOnlyList<MainMission> missions, in Orders o)
        {
            var m = Current(missions, o);
            return m != null && o.Step >= 0 && o.Step < m.Steps.Length ? m.Steps[o.Step] : null;
        }

        /// <summary>What <paramref name="n"/> pieces sell for at the market (Core's <see cref="Market"/>, written by Trade).</summary>
        public static int Worth(DataSet data, in Market market, string resource, int n) => (int)System.Math.Round(n * market.Value(Resource.Find(data, resource).Tier));

        /// <summary>The lode a collect contract of <paramref name="n"/> pieces pays: their market price times <see cref="ContractTuning.Collect"/>.</summary>
        public static int Pay(DataSet data, ContractTuning t, in Market market, string resource, int n) =>
            (int)System.Math.Round(n * market.Value(Resource.Find(data, resource).Tier) * t.Collect);

        /// <summary>The words Earth sends with a contract: its line with {n} and {ore} filled in.</summary>
        public static string Line(DataSet data, ContractTuning t, in Job j)
        {
            var route = j.To != null ? t.Deliver?.Route(j.To) : null;
            var lines = route != null ? t.Deliver.Lines : t.Lines;
            var text = lines[j.Line % lines.Length].Replace("{n}", j.N.ToString(CultureInfo.InvariantCulture)).Replace("{ore}", Resource.Find(data, j.Resource).Name);
            return route == null ? text : text.Replace("{to}", route.Name).Replace("{station}", route.Station);
        }

        /// <summary>The lode a Deliver contract of <paramref name="n"/> pieces over <paramref name="jumps"/> jumps pays: pieces x jumps x <see cref="DeliverTuning.Rate"/>.</summary>
        public static int DeliverPay(DeliverTuning d, int n, int jumps) => (int)System.Math.Round((double)n * jumps * d.Rate);

        /// <summary>A contract in the words of a row: "300 Iron", a Deliver one "Deliver 300 Iron".</summary>
        public static string JobName(DataSet data, in Job j) => (j.To != null ? "Deliver " : "") + j.N.ToString(CultureInfo.InvariantCulture) + " " + Resource.Find(data, j.Resource).Name;
    }

    /// <summary>One job: bring <see cref="N"/> pieces of a resource; <see cref="Done"/> are handed in. <see cref="Pay"/> is paid when all are; <see cref="Line"/> picks what Earth says.
    /// A Deliver job has <see cref="To"/>, the star system (an id) whose station takes the goods; <see cref="Aboard"/> says they were loaded at the exchange (no cargo space, never sold, lost with the ship); <see cref="Done"/> stays 0.</summary>
    public struct Job
    {
        public string Resource;
        public int N, Done, Pay, Line;
        public string To;
        public bool Aboard;

        public readonly int Left => N - Done;
        public readonly bool Delivers => To != null;

        internal static ulong Hash(ulong h, in Job j)
        {
            h = SimHash.Mix(SimHash.Mix(SimHash.Text(h, j.Resource), ((ulong)(uint)j.N << 32) | (uint)j.Done), ((ulong)(uint)j.Pay << 32) | (uint)j.Line);
            return j.To == null ? h : SimHash.Mix(SimHash.Text(h, j.To), j.Aboard ? 1UL : 0UL);   // a collect job hashes as before
        }
    }

    /// <summary>The player's orders, on every ship: the main missions done and the pieces handed in for the current one, the contracts taken and the ones on offer (new ones at <see cref="OffersAt"/>),
    /// how many contracts were finished, the order shown on the HUD (<see cref="Track"/>: "m", "c0".. or null). <see cref="Message"/> says why the last command was refused, <see cref="Version"/> grows with every change.</summary>
    public struct Orders
    {
        public List<string> MainDone;
        public int Progress;
        /// <summary>The step of the current main mission's chain that is open (<see cref="MainMission.Steps"/>); at the chain's length (or past it) the chain is finished.</summary>
        public int Step;
        public List<Job> Active, Offers;
        public int OffersAt, ContractsDone;
        public string Track, Message;
        public int Refused, Version;

        internal static ulong Hash(ulong h, in Orders o)
        {
            foreach (var id in o.MainDone) h = SimHash.Text(h, id);
            h = SimHash.Mix(h, ((ulong)(uint)o.Progress << 32) | (uint)o.ContractsDone);
            h = SimHash.Mix(h, (uint)o.Step);
            foreach (var j in o.Active) h = Job.Hash(h, j);
            foreach (var j in o.Offers) h = Job.Hash(h, j);
            h = SimHash.Text(SimHash.Text(SimHash.Mix(h, (uint)o.OffersAt), o.Track), o.Message);
            return SimHash.Mix(h, ((ulong)(uint)o.Refused << 32) | (uint)o.Version);
        }

        internal static void State(in Orders o, Json e)
        {
            var active = Json.Arr();
            foreach (var j in o.Active)
            {
                var job = Json.Obj().Add("res", Json.Of(j.Resource)).Add("n", Json.Of(j.N)).Add("done", Json.Of(j.Done)).Add("pay", Json.Of(j.Pay));
                active.Add(j.To == null ? job : job.Add("to", Json.Of(j.To)).Add("aboard", Json.Of(j.Aboard)));
            }
            int deliver = 0;
            foreach (var j in o.Offers) if (j.To != null) deliver++;
            // "offers" counts the collect ones, which come first in the list (a player of the Sim takes the last of them); the Deliver ones follow
            var missions = Json.Obj().Add("mainDone", Json.Of(o.MainDone.Count)).Add("progress", Json.Of(o.Progress)).Add("step", Json.Of(o.Step)).Add("contracts", active)
                .Add("offers", Json.Of(o.Offers.Count - deliver)).Add("contractsDone", Json.Of(o.ContractsDone)).Add("track", Json.Of(o.Track ?? "")).Add("refused", Json.Of(o.Refused));
            e.Add("missions", deliver == 0 ? missions : missions.Add("deliverOffers", Json.Of(deliver)));
        }
    }

    /// <summary>A main mission the game can play, one entry of data/missions.json in story order (the words come from design/story-data.js → missions), paid <see cref="Lode"/>, <see cref="Antimatter"/> and the XP of data/xp.json "mission".
    /// <see cref="Learn"/> is the line it adds to the history page. Its <see cref="Kind"/> is <see cref="Collect"/> (the default: bring <see cref="N"/> of a resource to a station's dock, a part at a time) or
    /// <see cref="Deliver"/> (load <see cref="Cargo"/> at the station, then fly to <see cref="Goal"/>; no resource, no amount) or <see cref="Find"/> (fly to <see cref="Goal"/>: no cargo, no station) or <see cref="Hunt"/> (destroy <see cref="N"/> ships in the system of <see cref="PlaceSystem"/>: no station, finishes by itself). It may name what it <see cref="Gives"/>.</summary>
    public sealed class MainMission : IEntry, ILinks
    {
        public const string Collect = "collect", Deliver = "deliver", Find = "find", Hunt = "hunt";
        /// <summary>Who a hunt is against, as the screens say it (the Sieve holds only these, so no kill is checked for it).</summary>
        public const string Foe = "Wakeful";

        public string Id { get; }
        public string Arc { get; }
        public string Name { get; }
        public string Kind { get; }
        public string Resource { get; }
        public int N { get; }
        public string Station { get; }
        public int Lode { get; }
        public int Antimatter { get; }
        public string Ask { get; }
        public string Learn { get; }
        /// <summary>What a delivery carries, as the HUD says it ("the parts"); null for a collect mission.</summary>
        public string Cargo { get; }
        /// <summary>Where a delivery goes (null for a collect mission).</summary>
        public Destination Goal { get; }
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

        /// <summary>The mission has a place to go (<see cref="Goal"/>): a delivery or a find.</summary>
        public bool Delivers => Kind == Deliver || Kind == Find;

        /// <summary>The cargo is loaded at the station first (a delivery); a find has nothing to load: fly there and look.</summary>
        public bool Loads => Kind == Deliver;

        /// <summary>Kills of <see cref="N"/> ships in <see cref="PlaceSystem"/> finish it by itself: no hand-in, no station.</summary>
        public bool Hunts => Kind == Hunt;

        /// <summary>The place's name for the screens ("The Narrows", "The Fence"); null when the mission sends nowhere.</summary>
        public string Where => PlaceWhere ?? Goal?.Where;

        /// <summary>What to do, short and imperative, for the HUD and the screens: "fly to the impossible star", "destroy 5 Wakeful"; a collect says "bring 200 Copper" from <paramref name="resourceName"/>, a delivery "carry the parts to the miners".</summary>
        public string Objective(string resourceName = null) =>
            Kind == Hunt ? "destroy " + N.ToString(CultureInfo.InvariantCulture) + " " + Foe
            : Kind == Find ? "fly to " + Goal.Who
            : Kind == Deliver ? "carry " + Cargo + " to " + Goal.Who
            : "bring " + N.ToString(CultureInfo.InvariantCulture) + " " + resourceName;

        public MainMission(Fields f)
        {
            Id = f.String("id"); Arc = f.String("thread"); Name = f.String("name");
            Kind = f.Has("kind") ? f.String("kind") : Collect;
            Station = (Kind == Find || Kind == Hunt) && !f.Has("station") ? "" : f.String("station");
            Lode = f.Int("lode"); Ask = f.String("ask"); Learn = f.String("learn");
            if (Kind != Collect && Kind != Deliver && Kind != Find && Kind != Hunt) throw f.Bad("kind", $"is \"{Kind}\", must be \"{Collect}\", \"{Deliver}\", \"{Find}\" or \"{Hunt}\"");
            if (Kind == Collect || Kind == Hunt)
            {
                if (Kind == Collect) Resource = f.String("resource");
                N = f.Int("n");
                if (N < 1 || N > 100000) throw f.Bad("n", $"is {N}, must be 1 to 100000");
                if (f.Has("place"))
                {
                    var place = f.Object("place", g => (g.String("system"), g.String("where")));
                    (PlaceSystem, PlaceWhere) = place;
                    if (PlaceSystem.Length == 0 || PlaceSystem.Length > 32) throw f.Bad("place", $"system is \"{PlaceSystem}\", must be 1 to 32 characters");
                    if (PlaceWhere.Length == 0 || PlaceWhere.Length > 24) throw f.Bad("place", $"where has {PlaceWhere.Length} characters, must be 1 to 24");
                }
                else if (Kind == Hunt) throw f.Bad("place", $"is missing: a hunt is in one system");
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
            var seen = new HashSet<string>();
            foreach (var s in Steps) if (!seen.Add(s.Id)) throw f.Bad("steps", $"has the id \"{s.Id}\" twice");
        }

        public IEnumerable<(string Topic, string Id)> Links()
        {
            if (Resource != null) yield return ("resources", Resource);
            if (Needs.Mission != null) yield return ("missions", Needs.Mission);
            if (Gives != null) yield return ("technologies", Gives);
            foreach (var s in Steps) foreach (var l in s.Links()) yield return l;
        }

        public static Topic<MainMission> Topic() => new Topic<MainMission>("missions", f => new MainMission(f));
    }
}
