using System.Collections.Generic;
using System.Globalization;
using GD.Core.Sim;
using GD.Data;

namespace GD.Features.Missions.Sim
{
    /// <summary>The missions feature (task missions-slice; docs/design/08-progress.md → Contracts, 09-world.md): the main missions of data/missions.json, one after the other (collect ones, handed in from the cargo, and delivery ones: loaded at the station, handed over by flying to their place; what a mission gives is said as an event, <see cref="Gave"/>), the side stories beside them (<see cref="MainMission.Side"/>), and the contracts
    /// Earth Station Control offers (data/contracts.json): collect jobs that pay above the market. Both are handed in at a station's dock from the cargo, a part at a time. Lode go through Core's
    /// <see cref="Wallet"/> (Trade folds them into the purse; without Trade nothing is paid), XP through the events <see cref="ContractDone"/> and <see cref="MissionDone"/> (data/xp.json).
    /// Its lines in App/Sim/FeatureList.cs are <see cref="Topics"/> and <see cref="Systems"/>; its View is MissionsView.</summary>
    public static class MissionsFeature
    {
        /// <summary>Take an offered contract: <c>missions.accept:&lt;offer index&gt;</c> (use <see cref="AcceptOf"/>). Anywhere (orders come by relay), while a slot is free.</summary>
        public const string Accept = "missions.accept";
        /// <summary>Give up an accepted contract, nothing lost but what was handed in: <c>missions.drop:&lt;index&gt;</c>.</summary>
        public const string Drop = "missions.drop";
        /// <summary>Hand in the cargo for the main mission (<c>missions.give:m</c>), a side one (<c>missions.give:s:&lt;id&gt;</c>) or a contract (<c>missions.give:c&lt;index&gt;</c>, use <see cref="GiveOf"/>). Only over its station's dock.</summary>
        public const string Give = "missions.give";
        /// <summary>Show one order on the HUD: <c>missions.track:m</c>, <c>missions.track:c&lt;index&gt;</c>, a bounty's or a side mission's key, or <c>missions.track:-</c> (none).</summary>
        public const string Track = "missions.track";
        /// <summary>A contract was finished: entity = the ship, other = the lode it paid.</summary>
        public const string ContractDone = "contract.done";
        /// <summary>A main mission was finished: entity = the ship, other = the lode it paid.</summary>
        public const string MissionDone = "mission.done";
        /// <summary>Every mission of a side story is done: entity = the ship; the type is <see cref="ThreadDoneOf"/> of the story ("thread.done:wakeful"), so whoever gives something for it (data/paints.json "from") needs to know no mission.
        /// Like <see cref="Gave"/> it is said again in the first tick of a loaded game.</summary>
        public const string ThreadDone = "thread.done";
        public static string ThreadDoneOf(string thread) => ThreadDone + ":" + thread;
        /// <summary>The next mark of a trail was found, not the last: entity = the ship, point = the mark, value = how many now.</summary>
        public const string Marked = "mission.mark";
        /// <summary>Somebody found the ship on a trail it must fly unseen (<see cref="MainMission.Unseen"/>): it starts again at the first mark.</summary>
        public const string Spotted = "mission.spotted";
        /// <summary>The ship came too loud to a place that lets only a quiet one in (<see cref="MainMission.Quiet"/>): it has to leave and come again.</summary>
        public const string TooLoud = "mission.tooloud";
        /// <summary>The player beat the boss of a lair ("lair.beaten:" and the lair's id; Lairs says it): the hunt for it (<see cref="MainMission.Lair"/>) is done.</summary>
        public const string BossBeaten = "lair.beaten:";
        /// <summary>The same with the mission's id in the name, for who waits for one mission (data/skilltuning.json).</summary>
        public static string DoneOf(string mission) => MissionDone + ":" + mission;
        /// <summary>A main mission that gives something was finished (or, in a game loaded after that, is seen to be done): entity = the ship; the type is <see cref="GaveOf"/> of what it gives ("mission.gave:jump-drive"),
        /// so data names who reacts (data/jump.json "giveEvents") and this feature names no other. It is emitted again in the first tick of a loaded game, for every mission done: a gift lost with an old save arrives.</summary>
        public const string Gave = "mission.gave";
        /// <summary>The event Combat emits for a ship lost (the event's type, named here so Missions names no Combat type): its Other is the wreck, 0 for the player's own end, so Other above 0 is a kill.</summary>
        public const string ShipDestroyed = "ship.destroyed";
        /// <summary>Combat's event of an enemy the player's ship destroyed, with the foe's id after it ("enemy.killed:krett_scout"; entity = the player's ship), named here so Missions names no Combat type: what a Hunt contract counts.
        /// Only the player's kills say it, never a ship that fell to another side.</summary>
        public const string Killed = "enemy.killed:";
        /// <summary>Trade's event of cargo sold, "ore.sold:&lt;resource&gt;" (value = pieces), and Combat's of a pack that calls the next, by their names.</summary>
        public const string OreSold = "ore.sold", PackCalled = "pack.called";
        /// <summary>The order key of the main mission (for <see cref="Give"/> and <see cref="Track"/>).</summary>
        public const string Main = "m";

        /// <summary>The order key of a side mission (for <see cref="Give"/> and <see cref="Track"/>): "s:&lt;id&gt;".</summary>
        public static string SideKey(string mission) => "s:" + mission;
        /// <summary>The mission's id of such a key, or null when the key is of another kind of order.</summary>
        public static string SideId(string order) => order != null && order.StartsWith("s:", System.StringComparison.Ordinal) ? order.Substring(2) : null;

        /// <summary>Whether the pilot has done the mission of that id, a main one or a side one.</summary>
        public static bool Done(in Orders o, string mission) => o.MainDone != null && o.MainDone.Contains(mission) || o.SideDone != null && o.SideDone.Contains(mission);

        /// <summary>How far an order of the story is: what <see cref="Orders.Progress"/> says of the main mission, the pieces handed in for a side collect (<see cref="Orders.Parts"/>), 0 for every other side one. Allocates nothing.
        /// Every reader asks here; <paramref name="m"/> is the current main mission or a side one.</summary>
        public static int ProgressOf(in Orders o, MainMission m)
        {
            if (!m.Side) return o.Progress;
            for (int i = 0; o.Parts != null && i < o.Parts.Count; i++) if (o.Parts[i].Id == m.Id) return (int)o.Parts[i].N;
            return 0;
        }

        /// <summary>Whether the side mission at <paramref name="i"/> of the list is open: not done, every one before it in its story done (so one of a story at a time), and every mission it comes "after". Allocates nothing.</summary>
        public static bool IsOpen(IReadOnlyList<MainMission> missions, in Orders o, int i)
        {
            var m = missions[i];
            if (!m.Side || o.MainDone == null || Done(o, m.Id)) return false;
            for (int k = 0; k < i; k++) if (missions[k].Side && missions[k].Arc == m.Arc && !Done(o, missions[k].Id)) return false;
            for (int k = 0; k < m.After.Length; k++) if (!Done(o, m.After[k])) return false;
            return true;
        }

        /// <summary>The open side mission of that id, or null.</summary>
        public static MainMission Side(IReadOnlyList<MainMission> missions, in Orders o, string mission)
        {
            for (int i = 0; i < missions.Count; i++) if (missions[i].Id == mission && IsOpen(missions, o, i)) return missions[i];
            return null;
        }

        /// <summary>The mission behind an order's key: the main one the player is on ("m") or an open side one ("s:&lt;id&gt;"); null for every other order.</summary>
        public static MainMission Story(IReadOnlyList<MainMission> missions, in Orders o, string order) =>
            order == Main ? Current(missions, o) : SideId(order) is { } id ? Side(missions, o, id) : null;

        public static string AcceptOf(int offer) => Accept + ":" + offer.ToString(CultureInfo.InvariantCulture);
        public static string DropOf(int contract) => Drop + ":" + contract.ToString(CultureInfo.InvariantCulture);
        public static string Contract(int index) => "c" + index.ToString(CultureInfo.InvariantCulture);
        public static string GiveOf(string order) => Give + ":" + order;
        /// <summary>The event type for a mission that gives <paramref name="gives"/> (its id in data/missions.json).</summary>
        public static string GaveOf(string gives) => Gave + ":" + gives;
        public static string TrackOf(string order) => Track + ":" + (order ?? "-");

        /// <summary>Skip the teaching chain of the main mission: <c>missions.skip</c>. The mission goes on as the plain collect.</summary>
        public const string Skip = "missions.skip";

        /// <summary>Take a named bounty (Core's <see cref="Bounty"/>): <c>missions.bounty:&lt;id&gt;</c> (use <see cref="TakeOf"/>). Only over a dock of its race that trades with the pilot, from its level; it takes no contract slot.</summary>
        public const string TakeBounty = "missions.bounty";
        /// <summary>Give a bounty back, to be taken again: <c>missions.dropbounty:&lt;id&gt;</c> (use <see cref="DropBountyOf"/>).</summary>
        public const string DropBounty = "missions.dropbounty";
        public static string TakeOf(string bounty) => TakeBounty + ":" + bounty;
        public static string DropBountyOf(string bounty) => DropBounty + ":" + bounty;
        /// <summary>The order key of a taken bounty (for <see cref="Track"/>): "b:&lt;id&gt;".</summary>
        public static string BountyKey(string bounty) => "b:" + bounty;
        /// <summary>The bounty's id of such a key, or null when the key is of another kind of order.</summary>
        public static string BountyId(string order) => order != null && order.StartsWith("b:", System.StringComparison.Ordinal) ? order.Substring(2) : null;

        public static Topic[] Topics() => new Topic[] { MainMission.Topic(), ContractTuning.Topic(), Technology.Topic(), HoloTuning.Topic(), Era.Topic() };

        /// <summary>Whether the pilot owns the technology: a mission that gives it, main or side, is done. Locked until then, in every ship.</summary>
        public static bool Owns(IReadOnlyList<MainMission> missions, in Orders o, string technology)
        {
            for (int i = 0; i < missions.Count; i++) if (missions[i].Gives == technology && Done(o, missions[i].Id)) return true;
            return false;
        }

        /// <param name="system">The star system this Sim lays out (an id of data/systems.json; none: the start kit's): a delivery is handed over only there. The game's composition root says it, as it gives Jump its arcs.</param>
        public static ISystem[] Systems(DataSet data, string system = null) => new ISystem[] { new MissionsSystem(data, system ?? StartKit.Of(data).SystemId) };

        /// <summary>The main mission the player is on: the first main one of data/missions.json not done, or null when all are done. Side missions are not in its way.</summary>
        public static MainMission Current(DataSet data, in Orders o) => Current(data.Get(MainMission.Topic()), o);

        /// <summary>The same from the list <c>data.Get(MainMission.Topic())</c>, which a caller that asks every tick or frame reads once: this allocates nothing.</summary>
        public static MainMission Current(IReadOnlyList<MainMission> missions, in Orders o)
        {
            for (int i = 0; i < missions.Count; i++) if (!missions[i].Side && (o.MainDone == null || !o.MainDone.Contains(missions[i].Id))) return missions[i];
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
        public static int Worth(DataSet data, in Market market, string resource, int n) => market.Worth(Resource.Find(data, resource).Tier, n);

        /// <summary>The lode a collect contract of <paramref name="n"/> pieces pays: their market price times <see cref="ContractTuning.Collect"/>.</summary>
        public static int Pay(DataSet data, ContractTuning t, in Market market, string resource, int n) =>
            market.Worth(Resource.Find(data, resource).Tier, n, t.Collect);

        /// <summary>The words Earth sends with a contract: its line with {n} and {ore} filled in.</summary>
        public static string Line(DataSet data, ContractTuning t, in Job j)
        {
            if (j.Hunts) return t.Hunt.Lines[j.Line % t.Hunt.Lines.Length].Replace("{n}", Num(j.N)).Replace("{ship}", FoeName(t, j)).Replace("{place}", FoePlace(t, j));
            var route = j.To != null ? t.Deliver?.Route(j.To) : null;
            var lines = route != null ? t.Deliver.IsHaul(j.N) ? t.Deliver.HaulLines : t.Deliver.Lines : t.Lines;
            var text = lines[j.Line % lines.Length].Replace("{n}", Num(j.N)).Replace("{ore}", Resource.Find(data, j.Resource).Name);
            return route == null ? text : text.Replace("{to}", route.Name).Replace("{station}", route.Station);
        }

        /// <summary>The seconds the relay needs to a system (data/contracts.json ores "relay"); one the exchange does not know, or none: home's.</summary>
        public static float Relay(ContractTuning t, string system) => (t.OresOf(system) ?? t.Ores[0]).Relay;

        /// <summary>Where a main mission leads: the station that wants its goods, its place, or its goal; null when it stays at home.</summary>
        public static string Leads(MainMission m) => m.StationSystem ?? m.PlaceSystem ?? m.Goal?.SystemId;

        /// <summary>A relay delay in words: "0.4 s", "25 min", "7 h", "2 days".</summary>
        public static string Delay(float seconds) =>
            seconds < 10f ? seconds.ToString("0.#", CultureInfo.InvariantCulture) + " s" : seconds < 60f ? Whole(seconds, 1f) + " s" : seconds < 5400f ? Whole(seconds, 60f) + " min" : seconds < 172800f ? Whole(seconds, 3600f) + " h" : Whole(seconds, 86400f) + " days";

        static string Whole(float seconds, float unit) => ((int)System.Math.Round(seconds / unit)).ToString(CultureInfo.InvariantCulture);

        /// <summary>The lode a Deliver contract of <paramref name="n"/> pieces over <paramref name="jumps"/> jumps pays: pieces x jumps x <see cref="DeliverTuning.Rate"/>.</summary>
        public static int DeliverPay(DeliverTuning d, int n, int jumps) => (int)System.Math.Round((double)n * jumps * d.Rate);
        /// <summary>What a big job pays: as any other, or by its own rate.</summary>
        public static int HaulPay(DeliverTuning d, Haul haul, int jumps) => haul.Rate > 0f ? (int)System.Math.Round((double)haul.N * jumps * haul.Rate) : DeliverPay(d, haul.N, jumps);

        /// <summary>A count as the player reads it, with a space between thousands: "60 000".</summary>
        public static string Num(int n) => n.ToString("#,0", CultureInfo.InvariantCulture).Replace(',', ' ');

        /// <summary>A contract in the words of a row: "300 Iron", a Deliver one "Deliver 300 Iron", a Hunt one "Destroy 5 Krett scouts".</summary>
        public static string JobName(DataSet data, in Job j) => j.Hunts ? "Destroy " + Num(j.N) + " " + FoeName(ContractTuning.Of(data), j) : (j.To != null ? "Deliver " : "") + Num(j.N) + " " + Resource.Find(data, j.Resource).Name;

        /// <summary>The enemies of a Hunt contract, in the plural ("Krett scouts"), and the star system they are in ("Trikk").</summary>
        public static string FoeName(ContractTuning t, in Job j) => t.Hunt?.In(j.FoeSystem)?.Of(j.Foe)?.Name ?? j.Foe;
        public static string FoePlace(ContractTuning t, in Job j) => t.OresOf(j.FoeSystem)?.Name ?? j.FoeSystem;

        /// <summary>The lode a Hunt contract of <paramref name="n"/> kills pays: the way there and back (<see cref="Prey.Way"/>) and so much for each enemy.</summary>
        public static int HuntPay(Prey prey, PreyFoe foe, int n) => prey.Way + n * foe.Pay;
    }

    /// <summary>One job: bring <see cref="N"/> pieces of a resource; <see cref="Done"/> are handed in. <see cref="Pay"/> is paid when all are; <see cref="Line"/> picks what Earth says.
    /// A Deliver job has <see cref="To"/>, the star system (an id) whose station takes the goods; <see cref="Aboard"/> says they were loaded at the exchange (no cargo space, never sold, lost with the ship); <see cref="Done"/> stays 0.
    /// A Hunt job has no resource: <see cref="N"/> enemies of <see cref="Foe"/> (an id of data/foes.json) to destroy in <see cref="FoeSystem"/>; <see cref="Done"/> are down, and with all of them it waits for the hand-in at the exchange.</summary>
    public struct Job
    {
        public string Resource;
        public int N, Done, Pay, Line;
        public string To;
        public bool Aboard;
        public string Foe, FoeSystem;

        public readonly int Left => N - Done;
        public readonly bool Delivers => To != null;
        public readonly bool Hunts => Foe != null;

        internal static ulong Hash(ulong h, in Job j)
        {
            h = SimHash.Mix(SimHash.Mix(SimHash.Text(h, j.Resource), ((ulong)(uint)j.N << 32) | (uint)j.Done), ((ulong)(uint)j.Pay << 32) | (uint)j.Line);
            if (j.Foe != null) return SimHash.Text(SimHash.Text(h, j.Foe), j.FoeSystem);
            return j.To == null ? h : SimHash.Mix(SimHash.Text(h, j.To), j.Aboard ? 1UL : 0UL);   // a collect job hashes as before
        }
    }

    /// <summary>The player's orders, on every ship: the main missions done and the pieces handed in for the current one, the side missions done (in the order done) and the pieces handed in for the open side collects, the contracts taken and the ones on offer (new ones at <see cref="OffersAt"/>),
    /// how many contracts were finished, the order shown on the HUD (<see cref="Track"/>: "m", "c0".., a bounty as "b:id", a side mission as "s:id", or null). <see cref="Message"/> says why the last command was refused, <see cref="Version"/> grows with every change.</summary>
    public struct Orders
    {
        public List<string> MainDone, SideDone;
        public int Progress;
        /// <summary>The pieces handed in for side collects, by mission id: only those with some and not done. Read it through <see cref="MissionsFeature.ProgressOf"/>.</summary>
        public List<SavedFind> Parts;
        /// <summary>The step of the current main mission's chain that is open (<see cref="MainMission.Steps"/>); at the chain's length (or past it) the chain is finished.</summary>
        public int Step;
        public List<Job> Active, Offers;
        public int OffersAt, ContractsDone;
        public string Track, Message;
        public int Refused, Version;

        internal static ulong Hash(ulong h, in Orders o)
        {
            foreach (var id in o.MainDone) h = SimHash.Text(h, id);
            if (o.SideDone is { Count: > 0 }) foreach (var id in o.SideDone) h = SimHash.Text(h, id);   // without one done, as before
            if (o.Parts is { Count: > 0 }) foreach (var p in o.Parts) h = SimHash.Mix(SimHash.Text(h, p.Id), (ulong)p.N);   // without one, as before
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
                var job = Json.Obj().Add("res", Json.Of(j.Resource ?? "")).Add("n", Json.Of(j.N)).Add("done", Json.Of(j.Done)).Add("pay", Json.Of(j.Pay));
                active.Add(j.Hunts ? job.Add("foe", Json.Of(j.Foe)).Add("in", Json.Of(j.FoeSystem)) : j.To == null ? job : job.Add("to", Json.Of(j.To)).Add("aboard", Json.Of(j.Aboard)));
            }
            int deliver = 0, hunt = 0;
            foreach (var j in o.Offers) { if (j.To != null) deliver++; else if (j.Foe != null) hunt++; }
            // "offers" counts the collect ones, which come first in the list (a player of the Sim takes the last of them); the Deliver ones follow, then the Hunt ones
            var missions = Json.Obj().Add("mainDone", Json.Of(o.MainDone.Count)).Add("progress", Json.Of(o.Progress)).Add("step", Json.Of(o.Step)).Add("contracts", active)
                .Add("offers", Json.Of(o.Offers.Count - deliver - hunt)).Add("contractsDone", Json.Of(o.ContractsDone)).Add("track", Json.Of(o.Track ?? "")).Add("refused", Json.Of(o.Refused));
            if (o.SideDone is { Count: > 0 }) missions.Add("sideDone", Json.Of(o.SideDone.Count));
            if (o.Parts is { Count: > 0 })
            {
                var parts = Json.Obj();
                foreach (var p in o.Parts) parts.Add(p.Id, Json.Of((int)p.N));
                missions.Add("parts", parts);
            }
            if (deliver > 0) missions.Add("deliverOffers", Json.Of(deliver));
            if (hunt > 0) missions.Add("huntOffers", Json.Of(hunt));
            e.Add("missions", missions);
        }
    }
}
