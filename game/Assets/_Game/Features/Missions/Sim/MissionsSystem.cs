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

        /// <summary>How many lines of the history page are filled (every mission done adds one, main or side) and how many chapters of the story are finished (main missions only): a chapter without a mission yet is not.</summary>
        public void Tally(Simulation sim, int player, ITallyBook book)
        {
            if (!orders.Has(player) || orders.Get(player).MainDone is not { } done) return;
            int lines = 0, chapters = 0;
            var o = orders.Get(player);
            for (int i = 0; i < missions.Count; i++)
            {
                if (MissionsFeature.Done(o, missions[i].Id)) lines++;
                if (missions[i].Side) continue;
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
            logs = world.AddStore<BountyLog>(BountyLog.Hash, BountyLog.State);
            fallen = world.AddStore<Fallen>(Fallen.Hash);
        }

        /// <summary>A new game's orders: nothing tracked (taking the main mission, <see cref="MissionsFeature.Track"/>, is the chain's first step).</summary>
        static Orders Fresh() => new Orders { MainDone = new List<string>(), SideDone = new List<string>(), Parts = new List<SavedFind>(), Active = new List<Job>(), Offers = new List<Job>() };

        public void Tick(Simulation sim)
        {
            var world = sim.World;
            var markets = world.Find<Market>();
            gave.Clear();
            Regift(sim);
            LoseGoods(sim);
            CountHunts(sim);   // before the commands: a kill never counts for a job taken in the same tick
            WonBounties(sim);
            NoteFallen(sim);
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
                Sides(sim, id, ref o);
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
                foreach (var m in missions) if (m.Gives != null && MissionsFeature.Done(o, m.Id)) sim.Emit(new Event(MissionsFeature.GaveOf(m.Gives), id));
                SayThreads(sim, id, o);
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
                    if (MissionsFeature.BountyId(arg) is { } bounty ? !Has(c.Entity, bounty) : MissionsFeature.SideId(arg) is { } side ? MissionsFeature.Side(missions, o, side) == null : arg == MissionsFeature.Main ? MissionsFeature.Current(missions, o) == null : !(arg.Length > 1 && arg[0] == 'c' && Index(arg.Substring(1), o.Active.Count, out _))) return "Nothing to track.";
                    o.Track = arg;
                    return null;
                case MissionsFeature.TakeBounty:
                    return Take(sim, c.Entity, arg, ref o);
                case MissionsFeature.DropBounty:
                    return GiveBack(c.Entity, arg, ref o);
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
            if (main == null && o.Active[index].Hunts) return Settle(sim, ship, index, ref o);
            if (main != null && main.Delivers)
            {
                o.Progress = 1;   // aboard: Core's Hold is not touched
                return null;
            }
            var take = hand.Take;
            Held.Take(world, ship, hand.Resource, take);
            if (main != null && main.Side) return GiveSide(sim, ship, main, take, ref o);
            if (main != null)
            {
                gave.Add(ship);
                o.Progress += take;
                if (o.Progress < main.N) return null;
                Finish(sim, ship, main, ref o);
                return null;
            }
            var job = o.Active[index];
            job.Done += take;
            o.Active[index] = job;
            return job.Left > 0 ? null : Settle(sim, ship, index, ref o);
        }

        /// <summary>A contract is finished: it leaves the list, pays its lode and says so.</summary>
        string Settle(Simulation sim, int ship, int index, ref Orders o)
        {
            var pay = o.Active[index].Pay;
            Remove(ref o, index);
            o.ContractsDone = Math.Min(o.ContractsDone + 1, GD.Core.Sim.Save.MaxSingle);
            var wallets = sim.World.Find<Wallet>();
            if (wallets != null && wallets.Has(ship)) wallets.Get(ship).Earn(pay);
            sim.Emit(new Event(MissionsFeature.ContractDone, ship, pay));
            return null;
        }

        /// <summary>What a finished mission pays and gives, main or side, and the events that say so (<see cref="MissionsFeature.MissionDone"/>, and <see cref="MissionsFeature.GaveOf"/> of what it gives, in this tick: a system that runs later in it sees both).</summary>
        void Reward(Simulation sim, int ship, MainMission done, ref Orders o)
        {
            var wallets = sim.World.Find<Wallet>();
            if (wallets != null && wallets.Has(ship)) wallets.Get(ship).Earn(done.Lode);
            Antimatter.Give(sim.World, ship, done.Antimatter);
            sim.Emit(new Event(MissionsFeature.MissionDone, ship, done.Lode));
            sim.Emit(new Event(MissionsFeature.DoneOf(done.Id), ship));
            if (done.Gives != null) sim.Emit(new Event(MissionsFeature.GaveOf(done.Gives), ship));
            if (done.Gives != null && done.Gives == tuning.Deliver?.Technology) o.OffersAt = 0;   // the Deliver contracts are offered at once
        }

        /// <summary>The main mission is done: it is written down and rewarded. The next mission starts at its first step; the HUD keeps showing the main order when it was shown, which is now the next one.</summary>
        void Finish(Simulation sim, int ship, MainMission main, ref Orders o)
        {
            o.MainDone.Add(main.Id);
            o.Progress = 0;
            o.Step = 0;   // the next mission's chain, if it has one
            Reward(sim, ship, main, ref o);
            if (o.Track == MissionsFeature.Main && MissionsFeature.Current(missions, o) == null) o.Track = o.Active.Count > 0 ? MissionsFeature.Contract(0) : null;
        }
    }
}
