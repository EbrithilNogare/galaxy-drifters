using System;
using System.Collections.Generic;
using GD.Core.Sim;
using GD.Data;

namespace GD.Features.Missions.Sim
{
    /// <summary>The Deliver contracts (docs/design/08-progress.md → Contracts): the exchange's goods are loaded at its station with the same command as the main mission's delivery (<see cref="MissionsFeature.Give"/>, "Load"), carried to the station of another
    /// star system and handed over there with the same command, which pays. Loaded goods take no cargo space once aboard (like Past Mars' parts), are never sold, and are lost with the ship.</summary>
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
            o.Offers.Sort(first, o.Offers.Count - first, Comparer<Job>.Create((a, b) => a.Pay.CompareTo(b.Pay)));
        }

        /// <summary>The pieces of room the hold has left after the Deliver goods already aboard (they take no space, but a second load must not count the same room twice); 0 when no feature keeps a hold.</summary>
        int Room(World world, int ship, in Orders o)
        {
            if (!(world.Find<Hold>() is { } holds) || !holds.Has(ship)) return 0;
            var room = holds.Get(ship).Capacity - holds.Get(ship).Items.Total;
            foreach (var j in o.Active) if (j.Aboard) room -= j.N;
            return room;
        }

        /// <summary>The press on a Deliver contract: at the exchange's dock it loads the goods (when the hold has room for all of them), at the dock of the destination station, in that star system, it hands them over and pays.</summary>
        string GiveDeliver(Simulation sim, int ship, int index, ref Orders o)
        {
            var world = sim.World;
            var job = o.Active[index];
            var route = tuning.Deliver?.Route(job.To);
            if (route == null) return "No such contract.";
            var at = world.Bodies.Has(ship) && Dock.At(world, world.Bodies.Get(ship).Pos, out var dock) ? dock.Name : null;   // the station the ship is over
            var goods = job.N.ToString(System.Globalization.CultureInfo.InvariantCulture) + " " + Resource.Find(data, job.Resource).Name;
            if (!job.Aboard)
            {
                if (at != tuning.From) return "Load the " + goods + " at " + tuning.From + ".";
                if (Room(world, ship, o) < job.N) return "No room for " + goods + ": make " + job.N + " pieces of room in the hold.";
                job.Aboard = true;
                o.Active[index] = job;
                return null;
            }
            if (system != route.System || at != route.Station) return "Hand it over at " + route.Station + " in " + route.Name + ".";
            Remove(ref o, index);
            o.ContractsDone = Math.Min(o.ContractsDone + 1, GD.Core.Sim.Save.MaxSingle);
            var wallets = world.Find<Wallet>();
            if (wallets != null && wallets.Has(ship)) wallets.Get(ship).Earn(job.Pay);
            sim.Emit(new Event(MissionsFeature.ContractDone, ship, job.Pay));
            return null;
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
