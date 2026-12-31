using System;
using System.Collections.Generic;
using System.Globalization;
using GD.Core.Sim;
using GD.Data;

namespace GD.Features.Missions.Sim
{
    /// <summary>Gives every ship its <see cref="Orders"/> on its first tick, makes new contract offers every <see cref="ContractTuning.RefreshMinutes"/> (from their own random numbers, so the world's stay as they were),
    /// then carries out the tick's commands. Handing in takes the pieces out of Core's <see cref="Hold"/>; the pay goes to Core's <see cref="Wallet"/>. A delivery (<see cref="MainMission.Delivers"/>) is loaded with the same
    /// command at the station (<see cref="Orders.Progress"/> 1: aboard, no cargo space, not a resource, so nothing sells it or loses it with the ship) and finishes by itself when the ship is inside its place in the right system; a hunt finishes by itself on its last kill in its system (<see cref="Hunt"/>).</summary>
    public sealed partial class MissionsSystem : ISystem, IHasStores, ISaves, ITallies
    {
        readonly DataSet data;
        readonly string system;   // the star system this Sim plays: a delivery's place is in one
        readonly string home;   // the system Earth Station (the exchange) is in: the start kit's; a Deliver contract starts there and never goes there
        readonly ContractTuning tuning;
        readonly int refreshTicks;
        readonly IReadOnlyList<MainMission> missions;   // read once: a tick looks at the chain of every ship's orders and allocates nothing
        Store<Orders> orders;
        readonly HashSet<int> gave = new HashSet<int>();   // the ships that handed in pieces for the main mission in this tick (the chain's "given")
        readonly List<int> loaded = new List<int>();   // the ships a save was loaded into: their first tick says again what the missions done gave

        public MissionsSystem(DataSet data, string system)
        {
            this.data = data;
            this.system = system;
            home = StartKit.Of(data).SystemId;
            tuning = ContractTuning.Of(data);
            foreach (var s in data.Get(Ships.Topic())) least[s.Id] = Hold.Standard(data, s);
            missions = data.Get(MainMission.Topic());
            refreshTicks = Math.Max(1, Simulation.Ticks(tuning.RefreshMinutes * 60f));
        }

        /// <summary>How many lines of the history page are filled (every main mission done adds one) and how many chapters of the story are finished: a chapter without a mission yet is not.</summary>
        public void Tally(Simulation sim, int player, ITallyBook book)
        {
            if (!orders.Has(player) || orders.Get(player).MainDone is not { } done) return;
            int lines = 0, chapters = 0;
            for (int i = 0; i < missions.Count; i++)
            {
                if (done.Contains(missions[i].Id)) lines++;
                bool first = true, whole = true;
                for (int k = 0; k < missions.Count; k++)
                {
                    if (missions[k].Chapter != missions[i].Chapter) continue;
                    if (k < i) { first = false; break; }
                    whole &= done.Contains(missions[k].Id);
                }
                if (first && whole) chapters++;
            }
            book.Number("learned", lines);
            book.Number("chapters", chapters);
        }

        public void AddStores(World world)
        {
            if (orders != null) throw new InvalidOperationException("this MissionsSystem already belongs to a Simulation: make one per Simulation (MissionsFeature.Systems)");
            orders = world.AddStore<Orders>(Orders.Hash, Orders.State);
            techs = world.AddStore<Techs>(Techs.Hash);
            dark = world.AddStore<LightsOut>(LightsOut.Hash, LightsOut.State);
        }

        /// <summary>A new game's orders: nothing tracked (taking the main mission, <see cref="MissionsFeature.Track"/>, is the chain's first step).</summary>
        static Orders Fresh() => new Orders { MainDone = new List<string>(), Active = new List<Job>(), Offers = new List<Job>() };

        public void Tick(Simulation sim)
        {
            var world = sim.World;
            var markets = world.Find<Market>();
            gave.Clear();
            Regift(sim);
            LoseGoods(sim);
            for (int id = 1; id < world.NextId; id++)
            {
                if (world.Ships.Has(id) && !orders.Has(id)) orders.Set(id, Fresh());
                if (!orders.Has(id)) continue;
                ref var o = ref orders.Get(id);
                if (sim.Tick < o.OffersAt) continue;
                if (markets == null || !markets.Has(id)) continue;   // no market (no Trade): nothing to price, nothing offered
                Offer(sim, id, ref o, markets.Get(id));
            }
            foreach (var c in sim.Commands)
            {
                if (!c.Type.StartsWith("missions.", StringComparison.Ordinal) || !world.Alive(c.Entity) || !orders.Has(c.Entity)) continue;
                ref var o = ref orders.Get(c.Entity);
                var no = Do(sim, c, ref o);
                if (no == null) { o.Message = null; o.Version++; }
                else { o.Message = no; o.Refused++; }
            }
            for (int id = 1; id < world.NextId; id++)
            {
                if (!orders.Has(id)) continue;
                ref var o = ref orders.Get(id);
                Arrive(sim, id, ref o);
                Darken(sim, id, ref o);
                Hunt(sim, ref o, id);
                Counted(sim, ref o, id);
                Know(id, o);
                Teach(sim, id, ref o);
                CountGoods(world, id, o);
            }
        }

        /// <summary>The first tick after a load: says again, as events, what every mission done gave (<see cref="MissionsFeature.Gave"/>). A save made before the mission gave anything (or by a game that did not know the gift) has the mission done and
        /// the gift missing; whoever reacts to the event (data/jump.json) gives it again, and a gift that is already owned stays as it is.</summary>
        void Regift(Simulation sim)
        {
            if (loaded.Count == 0) return;
            foreach (var id in loaded)
            {
                if (!orders.Has(id)) continue;
                var o = orders.Get(id);
                foreach (var m in missions) if (m.Gives != null && o.MainDone.Contains(m.Id)) sim.Emit(new Event(MissionsFeature.GaveOf(m.Gives), id));
            }
            loaded.Clear();
        }

        /// <summary>A loaded delivery (or a find, which needs no load) that is inside its place, in its system, finishes: no command, and nothing about who waits there (a crew there may be shot, gone or far: the place is a point).</summary>
        void Arrive(Simulation sim, int ship, ref Orders o)
        {
            var main = MissionsFeature.Current(missions, o);
            if (main != null && main.Loads && o.Progress < 1) return;
            if (main == null || !main.Delivers || main.Goal.SystemId != system || !sim.World.Bodies.Has(ship) || !LetsIn(sim, ship, main) || !main.To(o.Progress).Holds(sim.World.Bodies.Get(ship).Pos)) return;
            if (main.Unseen > 0f && Found(sim, ship)) return;   // not with somebody on its tail
            if (o.Progress < main.Marks.Length - 1)   // a mark of a trail: it lights the next
            {
                sim.Emit(new Event(MissionsFeature.Marked, ship, point: main.To(o.Progress).At, value: o.Progress + 1));
                o.Progress++; o.Version++;
                return;
            }
            Finish(sim, ship, main, ref o);
            o.Message = null; o.Version++;
        }

        string Do(Simulation sim, in Command c, ref Orders o)
        {
            var colon = c.Type.IndexOf(':');
            var arg = colon > 0 ? c.Type.Substring(colon + 1) : "";
            var kind = colon > 0 ? c.Type.Substring(0, colon) : c.Type;
            switch (kind)
            {
                case MissionsFeature.Accept:
                    if (!Index(arg, o.Offers.Count, out var offer)) return "That offer is gone.";
                    if (o.Active.Count >= tuning.Slots) return "All " + tuning.Slots + " contract slots are taken.";
                    o.Active.Add(o.Offers[offer]);
                    o.Offers.RemoveAt(offer);
                    if (o.Track == null) o.Track = MissionsFeature.Contract(o.Active.Count - 1);
                    return null;
                case MissionsFeature.Drop:
                    if (!Index(arg, o.Active.Count, out var drop)) return "No such contract.";
                    Remove(ref o, drop);
                    return null;
                case MissionsFeature.Track:
                    if (arg == "-") { o.Track = null; return null; }
                    if (arg == MissionsFeature.Main ? MissionsFeature.Current(missions, o) == null : !(arg.Length > 1 && arg[0] == 'c' && Index(arg.Substring(1), o.Active.Count, out _))) return "Nothing to track.";
                    o.Track = arg;
                    return null;
                case MissionsFeature.Give:
                    return Give(sim, c.Entity, arg, ref o);
                case MissionsFeature.Skip:
                    if (MissionsFeature.OpenStep(missions, o) == null) return "Nothing to skip.";
                    o.Step = MissionsFeature.Current(missions, o).Steps.Length;
                    if (o.Track == null) o.Track = MissionsFeature.Main;   // a skipped "take" still leaves the order on the HUD
                    return null;
                default:
                    return "Unknown order.";
            }
        }

        static bool Index(string text, int count, out int index) =>
            int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out index) && index >= 0 && index < count;

        /// <summary>Takes contract <paramref name="index"/> off the list; the HUD keeps tracking the same order (or the main mission, when it was this one).</summary>
        void Remove(ref Orders o, int index)
        {
            o.Active.RemoveAt(index);
            if (o.Track == null || o.Track == MissionsFeature.Main || !Index(o.Track.Substring(1), int.MaxValue, out var t)) return;
            if (t == index) o.Track = MissionsFeature.Current(missions, o) != null ? MissionsFeature.Main : (o.Active.Count > 0 ? MissionsFeature.Contract(0) : null);
            else if (t > index) o.Track = MissionsFeature.Contract(t - 1);
        }

        /// <summary>Hands in what the pilot has of the order's resource (<see cref="Held"/>), at most what is still wanted; finishing it pays its lode and emits its event. Whether it may is <see cref="HandIn.Of"/>.</summary>
        string Give(Simulation sim, int ship, string order, ref Orders o)
        {
            var world = sim.World;
            var hand = HandIn.Of(world, tuning, missions, system, ship, order, o);
            if (!hand.Ok) return Why(hand, order, o);
            var main = hand.Main;
            var index = hand.Index;
            if (main == null && o.Active[index].Delivers) return GiveDeliver(sim, ship, index, ref o);
            if (main != null && main.Delivers)
            {
                o.Progress = 1;   // aboard: Core's Hold is not touched
                return null;
            }
            var take = hand.Take;
            Held.Take(world, ship, hand.Resource, take);
            if (main != null)
            {
                gave.Add(ship);
                o.Progress += take;
                if (o.Progress < main.N) return null;
                Finish(sim, ship, main, ref o);
                return null;
            }
            var wallets = world.Find<Wallet>();
            var job = o.Active[index];
            job.Done += take;
            o.Active[index] = job;
            if (job.Left > 0) return null;
            Remove(ref o, index);
            o.ContractsDone = Math.Min(o.ContractsDone + 1, GD.Core.Sim.Save.MaxSingle);
            if (wallets != null && wallets.Has(ship)) wallets.Get(ship).Earn(job.Pay);
            sim.Emit(new Event(MissionsFeature.ContractDone, ship, job.Pay));
            return null;
        }

        /// <summary>The main mission is done: it is written down, pays its lode and Antimatter and says so (<see cref="MissionsFeature.MissionDone"/>, and <see cref="MissionsFeature.GaveOf"/> of what it gives, in this tick: a system that runs later in it
        /// sees both). The next mission starts at its first step; the HUD keeps showing the main order when it was shown, which is now the next one.</summary>
        void Finish(Simulation sim, int ship, MainMission main, ref Orders o)
        {
            var wallets = sim.World.Find<Wallet>();
            o.MainDone.Add(main.Id);
            o.Progress = 0;
            o.Step = 0;   // the next mission's chain, if it has one
            if (wallets != null && wallets.Has(ship)) wallets.Get(ship).Earn(main.Lode);
            Antimatter.Give(sim.World, ship, main.Antimatter);
            sim.Emit(new Event(MissionsFeature.MissionDone, ship, main.Lode));
            sim.Emit(new Event(MissionsFeature.DoneOf(main.Id), ship));
            if (main.Gives != null) sim.Emit(new Event(MissionsFeature.GaveOf(main.Gives), ship));
            if (main.Gives != null && main.Gives == tuning.Deliver?.Technology) o.OffersAt = 0;   // the Deliver contracts are offered at once
            if (o.Track == MissionsFeature.Main && MissionsFeature.Current(missions, o) == null) o.Track = o.Active.Count > 0 ? MissionsFeature.Contract(0) : null;
        }

        /// <summary>The save's missions: the main missions done, the pieces handed in for the current one, the contracts taken, how many were finished and what the HUD tracks. Offers are not saved: a loaded game gets new ones.</summary>
        public void Save(Simulation sim, int player, SaveData into, long unixNow)
        {
            if (!orders.Has(player)) return;
            var o = orders.Get(player);
            var m = new MissionsSave { Done = new List<string>(o.MainDone), Progress = o.Progress, ContractsDone = o.ContractsDone, Track = o.Track ?? "", Step = o.Step };
            foreach (var j in o.Active) m.Contracts.Add(new SavedJob(j.Resource, j.N, j.Done, j.Pay, j.Line, j.To, j.Aboard));
            if (into.Missions is { } before) GameSave.KeepUnknown(m.Done, before.Done, Ids().Contains, MissionsSave.MaxMissions);
            into.Missions = m;
        }

        /// <summary>Loads them made to fit today's data: an unknown resource is dropped, an unknown finished mission only stays in the save, progress and amounts stay inside what the order wants, at most <see cref="ContractTuning.Slots"/> contracts.</summary>
        public void Load(Simulation sim, int player, SaveData from, long unixNow)
        {
            var o = Fresh();
            var m = from.Missions ?? new MissionsSave();
            var known = Ids();
            foreach (var id in m.Done) if (known.Contains(id) && !o.MainDone.Contains(id)) o.MainDone.Add(id);
            var current = MissionsFeature.Current(missions, o);
            o.Progress = current == null ? 0 : current.Kind == MainMission.Escape ? 0 : Math.Max(0, Math.Min(m.Progress, current.Loads ? 1 : current.N - 1));   // a delivery: 0 not loaded, 1 aboard
            o.Step = current == null ? 0 : Math.Max(0, Math.Min(m.Step, current.Steps.Length));   // past the chain's end (an old save's "done") = finished
            foreach (var j in m.Contracts)
            {
                if (o.Active.Count >= tuning.Slots || !Known(j.Resource) || j.N < 1) continue;
                if (j.To != null)   // a Deliver contract: its destination must still be one the exchange sends to; nothing is handed in a part at a time
                {
                    if (tuning.Deliver?.Route(j.To) == null) continue;
                    o.Active.Add(new Job { Resource = j.Resource, N = j.N, Pay = Math.Max(0, j.Pay), Line = Math.Max(0, j.Line), To = j.To, Aboard = j.Aboard });
                    continue;
                }
                o.Active.Add(new Job { Resource = j.Resource, N = j.N, Done = Math.Max(0, Math.Min(j.Done, j.N - 1)), Pay = Math.Max(0, j.Pay), Line = Math.Max(0, j.Line) });
            }
            o.ContractsDone = Math.Max(0, m.ContractsDone);
            o.Track = m.Track == "" ? null : m.Track;
            if (o.Track == MissionsFeature.Main ? current == null : o.Track != null && !(o.Track.Length > 1 && o.Track[0] == 'c' && Index(o.Track.Substring(1), o.Active.Count, out _)))
                o.Track = current != null ? MissionsFeature.Main : null;
            orders.Set(player, o);
            loaded.Add(player);
        }

        HashSet<string> Ids()
        {
            var ids = new HashSet<string>();
            foreach (var mission in data.Get(MainMission.Topic())) ids.Add(mission.Id);
            return ids;
        }

        bool Known(string resource)
        {
            foreach (var r in data.Get(Resource.Topic())) if (r.Id == resource) return true;
            return false;
        }
    }
}
