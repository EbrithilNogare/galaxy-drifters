using System;
using System.Collections.Generic;
using GD.Core.Sim;
using GD.Data;

namespace GD.Features.Missions.Sim
{
    /// <summary>The Deliver contracts (docs/design/08-progress.md → Contracts): the exchange's goods are loaded at its station with the same command as the main mission's delivery (<see cref="MissionsFeature.Give"/>, "Load"), carried to the station of another
    /// star system and handed over there with the same command, which pays. Loaded goods take no cargo space once aboard (like Past Mars' parts), are never sold, are lost with the ship, and keep the ship and its hold as they are (<see cref="Hold.Goods"/>).</summary>
    public sealed partial class MissionsSystem
    {
        readonly List<DeliverRoute> routes = new List<DeliverRoute>();   // the routes an offer may take, made again for every offer

        /// <summary>The Deliver offers, after the collect ones: <see cref="DeliverTuning.Offers"/> of them, each to a station in a system that is neither the exchange's nor the one this Sim plays, sorted by pay. Their random numbers are their own,
        /// so the collect offers stay as they were.</summary>
        void OfferDeliver(Simulation sim, int id, ref Orders o)
        {
            var d = tuning.Deliver;
            if (d == null) return;
            if (d.Technology != null && !MissionsFeature.Owns(missions, o, d.Technology)) return;   // they come with the technology (the jump drive)
            routes.Clear();
            foreach (var r in d.Routes) if (r.System != home && r.System != system) routes.Add(r);
            if (routes.Count == 0) return;
            var rng = new Rng(((ulong)(uint)sim.Tick << 20) ^ ((ulong)(uint)id * 0x9E3779B97F4A7C15UL) ^ 0x44454C56UL);
            int first = o.Offers.Count;
            for (int i = 0; i < d.Offers; i++)
            {
                var route = routes[rng.Next(routes.Count)];
                var res = d.Resources[rng.Next(d.Resources.Length)];
                var n = d.Amounts[rng.Next(d.Amounts.Length)];
                o.Offers.Add(new Job { Resource = res, N = n, Pay = Perks.Whole(sim.World, id, Perk.Pay, MissionsFeature.DeliverPay(d, n, route.Jumps)), Line = rng.Next(d.Lines.Length), To = route.System });
            }
            var level = Rank.LevelOf(sim.World, id);
            foreach (var haul in d.Hauls)   // the jobs only a Transporter has the grid for, one of each size at its levels
            {
                if (!haul.At(level)) continue;
                var route = routes[rng.Next(routes.Count)];
                o.Offers.Add(new Job { Resource = d.Resources[rng.Next(d.Resources.Length)], N = haul.N, Pay = Perks.Whole(sim.World, id, Perk.Pay, MissionsFeature.DeliverPay(d, haul.N, route.Jumps)), Line = rng.Next(d.HaulLines.Length), To = route.System });
            }
            o.Offers.Sort(first, o.Offers.Count - first, Comparer<Job>.Create((a, b) => a.Pay.CompareTo(b.Pay)));
        }

        /// <summary>Tells the hold how many pieces of contract goods are aboard (<see cref="Hold.Goods"/>).</summary>
        static void CountGoods(World world, int ship, in Orders o)
        {
            if (!(world.Find<Hold>() is { } holds) || !holds.Has(ship)) return;
            var n = 0;
            foreach (var j in o.Active) if (j.Aboard) n += j.N;
            holds.Get(ship).Goods = n;
        }

        /// <summary>The press on a Deliver contract that <see cref="HandIn.Of"/> allows: not aboard, it loads the goods at the exchange; aboard, it hands them over at the destination and pays.</summary>
        string GiveDeliver(Simulation sim, int ship, int index, ref Orders o)
        {
            var world = sim.World;
            var job = o.Active[index];
            if (!job.Aboard)
            {
                job.Aboard = true;
                o.Active[index] = job;
                return null;
            }
            Remove(ref o, index);
            o.ContractsDone = Math.Min(o.ContractsDone + 1, GD.Core.Sim.Save.MaxSingle);
            var wallets = world.Find<Wallet>();
            if (wallets != null && wallets.Has(ship)) wallets.Get(ship).Earn(job.Pay);
            sim.Emit(new Event(MissionsFeature.ContractDone, ship, job.Pay));
            return null;
        }

        /// <summary>The words for a refused hand-in (<see cref="HandIn.Refusal"/>).</summary>
        string Why(in HandIn hand, string order, in Orders o)
        {
            var main = hand.Main;
            var job = main == null && hand.Index >= 0 ? o.Active[hand.Index] : default;
            var goods = job.Delivers ? MissionsFeature.Num(job.N) + " " + Resource.Find(data, job.Resource).Name : null;
            switch (hand.Refusal)
            {
                case HandInRefusal.NoOrder: return order == MissionsFeature.Main ? "No mission to hand in." : "No such contract.";
                case HandInRefusal.Hunt: return "Nothing to hand in: " + (main.Drives ? main.Objective() + " in " + main.PlaceWhere : main.Hunts ? "destroy " + (main.Lair != null ? "the " : "") + main.Prey + " in " + main.PlaceWhere : main.Objective(main.Resource == null ? null : Resource.Find(data, main.Resource).Name)) + ".";
                case HandInRefusal.Fly: return "Nothing to hand in: fly to " + main.Goal.Who + ".";
                case HandInRefusal.Station:
                    if (main != null) return main.Delivers ? "Load " + main.Cargo + " at " + hand.Station + "." : "Hand it in at " + hand.Station + ".";
                    if (!job.Delivers) return "Hand it in at " + hand.Station + ".";
                    return job.Aboard ? "Hand it over at " + hand.Station + " in " + tuning.Deliver.Route(job.To).Name + "." : "Load the " + goods + " at " + hand.Station + ".";
                case HandInRefusal.Aboard: return "Already aboard.";
                case HandInRefusal.NoCargo: return "No " + Resource.Find(data, hand.Resource).Name + (main != null && main.Salvaged ? " in your salvage." : " in the hold.");
                case HandInRefusal.NoRoom: return "No room for " + goods + ": make " + MissionsFeature.Num(job.N) + " pieces of room in the hold.";
                default: return null;
            }
        }

        /// <summary>A ship lost takes the Deliver goods aboard with it: those contracts end, nothing paid.</summary>
        void LoseGoods(Simulation sim)
        {
            for (int i = 0; i < sim.Events.Count; i++)
            {
                var e = sim.Events.Items[i];
                if (e.Type != ShipEvents.Lost || !orders.Has(e.Entity)) continue;
                ref var o = ref orders.Get(e.Entity);
                bool lost = false;
                for (int k = o.Active.Count - 1; k >= 0; k--)
                    if (o.Active[k].Aboard) { Remove(ref o, k); lost = true; }
                if (!lost) continue;
                o.Message = "The cargo of a contract was lost with the ship.";
                o.Version++;
            }
        }
    }
}
