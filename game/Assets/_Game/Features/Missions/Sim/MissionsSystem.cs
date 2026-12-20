using System;
using System.Collections.Generic;
using System.Globalization;
using GD.Core.Sim;
using GD.Data;

namespace GD.Features.Missions.Sim
{
    /// <summary>Gives every ship its <see cref="Orders"/> on its first tick, makes new contract offers every <see cref="ContractTuning.RefreshMinutes"/> (from their own random numbers, so the world's stay as they were),
    /// then carries out the tick's commands. Handing in takes the pieces out of Core's <see cref="Hold"/>; the pay goes to Core's <see cref="Wallet"/>. A delivery (<see cref="MainMission.Delivers"/>) is loaded with the same
    /// command at the station (<see cref="Orders.Progress"/> 1: aboard, no cargo space, not a resource, so nothing sells it or loses it with the ship) and finishes by itself when the ship is inside its place in the right system.</summary>
    public sealed class MissionsSystem : ISystem, IHasStores, ISaves
    {
        readonly DataSet data;
        readonly string system;   // the star system this Sim plays: a delivery's place is in one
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
            tuning = ContractTuning.Of(data);
            missions = data.Get(MainMission.Topic());
            refreshTicks = Math.Max(1, (int)Math.Round(tuning.RefreshMinutes * 60f * Simulation.TickRate));
        }

        public void AddStores(World world)
        {
            if (orders != null) throw new InvalidOperationException("this MissionsSystem already belongs to a Simulation: make one per Simulation (MissionsFeature.Systems)");
            orders = world.AddStore<Orders>(Orders.Hash, Orders.State);
        }

        /// <summary>A new game's orders: nothing tracked (taking the main mission, <see cref="MissionsFeature.Track"/>, is the chain's first step).</summary>
        static Orders Fresh() => new Orders { MainDone = new List<string>(), Active = new List<Job>(), Offers = new List<Job>() };

        public void Tick(Simulation sim)
        {
            var world = sim.World;
            var markets = world.Find<Market>();
            gave.Clear();
            Regift(sim);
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
                Teach(sim, id, ref o);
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
            if (main == null || !main.Delivers || main.Goal.SystemId != system || !sim.World.Bodies.Has(ship) || !main.Goal.Holds(sim.World.Bodies.Get(ship).Pos)) return;
            Finish(sim, ship, main, ref o);
            o.Message = null; o.Version++;
        }

        /// <summary>Finishes the open step of the chain when its check is met, at most one step a tick; a check that is already true when its step opens finishes it in the next tick.
        /// The events are the ones other features emit earlier in the same tick, named by the step's data (Trade's sale, Fit's change); without those features such a step never finishes (skip still works).</summary>
        void Teach(Simulation sim, int id, ref Orders o)
        {
            var step = MissionsFeature.OpenStep(missions, o);
            if (step == null) return;
            bool met;
            switch (step.Check)
            {
                case MissionStep.Took: met = o.Track == MissionsFeature.Main; break;
                case MissionStep.Hold:
                    met = Hold.Count(sim.World, id, step.Resource) >= step.N;
                    break;
                case MissionStep.Given: met = gave.Contains(id); break;
                case MissionStep.Event: met = Emitted(sim, id, step.EventType) && (step.Command == null || Sent(sim, id, step.Command)); break;
                default: met = false; break;   // no check: the mission's own hand-in finishes it
            }
            if (!met) return;
            o.Step++;
            o.Version++;
        }

        static bool Emitted(Simulation sim, int ship, string type)
        {
            for (int i = 0; i < sim.Events.Count; i++) if (sim.Events.Items[i].Type == type && sim.Events.Items[i].Entity == ship) return true;
            return false;
        }

        static bool Sent(Simulation sim, int ship, string prefix)
        {
            foreach (var c in sim.Commands) if (c.Entity == ship && c.Type.StartsWith(prefix, StringComparison.Ordinal)) return true;
            return false;
        }

        /// <summary>New offers: <see cref="ContractTuning.Offers"/> collect jobs of a random resource and amount; the old ones go. The random numbers come from the tick and the ship, never from the world's.</summary>
        void Offer(Simulation sim, int id, ref Orders o, in Market market)
        {
            var rng = new Rng(((ulong)(uint)sim.Tick << 20) ^ ((ulong)(uint)id * 0x9E3779B97F4A7C15UL) ^ 0x4D495353UL);
            o.Offers.Clear();
            int steps = (tuning.Max - tuning.Min) / tuning.Step + 1;
            for (int i = 0; i < tuning.Offers; i++)
            {
                var res = tuning.Resources[rng.Next(tuning.Resources.Length)];
                var n = tuning.Min + rng.Next(steps) * tuning.Step;
                o.Offers.Add(new Job { Resource = res, N = n, Pay = MissionsFeature.Pay(data, tuning, market, res, n), Line = rng.Next(tuning.Lines.Length) });
            }
            o.Offers.Sort((a, b) => a.Pay.CompareTo(b.Pay));
            o.OffersAt = sim.Tick + refreshTicks;
            o.Version++;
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

        /// <summary>Hands in what the hold has of the order's resource, at most what is still wanted; finishing it pays its lode and emits its event.</summary>
        string Give(Simulation sim, int ship, string order, ref Orders o)
        {
            var world = sim.World;
            var main = order == MissionsFeature.Main ? MissionsFeature.Current(missions, o) : null;
            int index = -1;
            if (main == null && !(order.Length > 1 && order[0] == 'c' && Index(order.Substring(1), o.Active.Count, out index))) return order == MissionsFeature.Main ? "No mission to hand in." : "No such contract.";
            var station = main != null ? main.Station : tuning.From;
            if (main != null && !main.Loads && main.Delivers) return "Nothing to hand in: fly to " + main.Goal.Who + ".";
            if (!world.Bodies.Has(ship) || !Dock.At(world, world.Bodies.Get(ship).Pos, out var dock) || dock.Name != station) return main != null && main.Delivers ? "Load " + main.Cargo + " at " + station + "." : "Hand it in at " + station + ".";
            if (main != null && main.Delivers)
            {
                if (o.Progress >= 1) return "Already aboard.";
                o.Progress = 1;   // aboard: Core's Hold is not touched
                return null;
            }
            var resource = main != null ? main.Resource : o.Active[index].Resource;
            var left = main != null ? main.N - o.Progress : o.Active[index].Left;
            var take = Math.Min(Hold.Count(world, ship, resource), left);
            if (take <= 0) return "No " + Resource.Find(data, resource).Name + " in the hold.";
            world.Find<Hold>().Get(ship).Items.Add(resource, -take);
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

        /// <summary>The main mission is done: it is written down, pays its lode and says so (<see cref="MissionsFeature.MissionDone"/>, and <see cref="MissionsFeature.GaveOf"/> of what it gives, in this tick: a system that runs later in it
        /// sees both). The next mission starts at its first step; the HUD keeps showing the main order when it was shown, which is now the next one.</summary>
        void Finish(Simulation sim, int ship, MainMission main, ref Orders o)
        {
            var wallets = sim.World.Find<Wallet>();
            o.MainDone.Add(main.Id);
            o.Progress = 0;
            o.Step = 0;   // the next mission's chain, if it has one
            if (wallets != null && wallets.Has(ship)) wallets.Get(ship).Earn(main.Lode);
            sim.Emit(new Event(MissionsFeature.MissionDone, ship, main.Lode));
            if (main.Gives != null) sim.Emit(new Event(MissionsFeature.GaveOf(main.Gives), ship));
            if (o.Track == MissionsFeature.Main && MissionsFeature.Current(missions, o) == null) o.Track = o.Active.Count > 0 ? MissionsFeature.Contract(0) : null;
        }

        /// <summary>The save's missions: the main missions done, the pieces handed in for the current one, the contracts taken, how many were finished and what the HUD tracks. Offers are not saved: a loaded game gets new ones.</summary>
        public void Save(Simulation sim, int player, SaveData into, long unixNow)
        {
            if (!orders.Has(player)) return;
            var o = orders.Get(player);
            var m = new MissionsSave { Done = new List<string>(o.MainDone), Progress = o.Progress, ContractsDone = o.ContractsDone, Track = o.Track ?? "", Step = o.Step };
            foreach (var j in o.Active) m.Contracts.Add(new SavedJob(j.Resource, j.N, j.Done, j.Pay, j.Line));
            into.Missions = m;
        }

        /// <summary>Loads them made to fit today's data: an unknown mission or resource is dropped, progress and amounts stay inside what the order wants, at most <see cref="ContractTuning.Slots"/> contracts.</summary>
        public void Load(Simulation sim, int player, SaveData from, long unixNow)
        {
            var o = Fresh();
            var m = from.Missions ?? new MissionsSave();
            var known = new HashSet<string>();
            foreach (var mission in data.Get(MainMission.Topic())) known.Add(mission.Id);
            foreach (var id in m.Done) if (known.Contains(id) && !o.MainDone.Contains(id)) o.MainDone.Add(id);
            var current = MissionsFeature.Current(missions, o);
            o.Progress = current == null ? 0 : Math.Max(0, Math.Min(m.Progress, current.Delivers ? 1 : current.N - 1));   // a delivery: 0 not loaded, 1 aboard
            o.Step = current == null ? 0 : Math.Max(0, Math.Min(m.Step, current.Steps.Length));   // past the chain's end (an old save's "done") = finished
            foreach (var j in m.Contracts)
            {
                if (o.Active.Count >= tuning.Slots || !Known(j.Resource) || j.N < 1) continue;
                o.Active.Add(new Job { Resource = j.Resource, N = j.N, Done = Math.Max(0, Math.Min(j.Done, j.N - 1)), Pay = Math.Max(0, j.Pay), Line = Math.Max(0, j.Line) });
            }
            o.ContractsDone = Math.Max(0, m.ContractsDone);
            o.Track = m.Track == "" ? null : m.Track;
            if (o.Track == MissionsFeature.Main ? current == null : o.Track != null && !(o.Track.Length > 1 && o.Track[0] == 'c' && Index(o.Track.Substring(1), o.Active.Count, out _)))
                o.Track = current != null ? MissionsFeature.Main : null;
            orders.Set(player, o);
            loaded.Add(player);
        }

        bool Known(string resource)
        {
            foreach (var r in data.Get(Resource.Topic())) if (r.Id == resource) return true;
            return false;
        }
    }
}
