using System;
using System.Collections.Generic;
using System.Globalization;
using GD.Core.Sim;

namespace GD.Features.Missions.Sim
{
    /// <summary>What the pilot has of a resource for a hand-in: ore in the cargo (Core's <see cref="Hold"/>), salvage and alien drops with the salvage (Core's <see cref="Salvage"/>). A resource lies in only one of the two.</summary>
    public static class Held
    {
        public static int Count(World world, int ship, string resource) => Hold.Count(world, ship, resource) + (Salvaged(world, ship)?.Of(resource) ?? 0);

        internal static void Take(World world, int ship, string resource, int n)
        {
            var salvage = Salvaged(world, ship);
            (salvage != null && salvage.Of(resource) > 0 ? salvage : world.Find<Hold>().Get(ship).Items).Add(resource, -n);
        }

        static Stock Salvaged(World world, int ship) => world.Find<Salvage>() is { } store && store.Has(ship) ? store.Get(ship).Items : null;
    }

    /// <summary>Why a hand-in is refused. <see cref="NoOrder"/>: no such mission or contract. <see cref="Hunt"/>: the enemies are not all destroyed (or the main mission counts by itself). <see cref="Station"/>: not over the dock of <see cref="HandIn.Station"/> (or, for goods aboard, not in their system).</summary>
    public enum HandInRefusal { None, NoOrder, Hunt, Fly, Station, Aboard, NoCargo, NoRoom }

    /// <summary>The one rule of <see cref="MissionsFeature.Give"/> (hand in, load, hand over), asked by the Sim before it acts and by the screens before they offer the key. It changes nothing and writes no words.</summary>
    public readonly struct HandIn
    {
        public readonly HandInRefusal Refusal;
        /// <summary>The mission asked about, a main or a side one, or null for a contract.</summary>
        public readonly MainMission Main;
        /// <summary>The contract's place in <see cref="Orders.Active"/>; -1 for a mission.</summary>
        public readonly int Index;
        /// <summary>The station the next press belongs to.</summary>
        public readonly string Station;
        /// <summary>What comes out of the hold; null when nothing does (the goods of a delivery).</summary>
        public readonly string Resource;
        /// <summary>The pieces still wanted, and how many of them the hold gives now.</summary>
        public readonly int Left, Take;

        HandIn(HandInRefusal refusal, MainMission main, int index, string station, string resource, int left, int take)
        {
            Refusal = refusal; Main = main; Index = index; Station = station; Resource = resource; Left = left; Take = take;
        }

        public bool Exists => Refusal != HandInRefusal.NoOrder;
        public bool Ok => Refusal == HandInRefusal.None;

        /// <param name="world">Null asks only what the order wants (station, resource, left): the answer is then never <see cref="Ok"/>.</param>
        /// <param name="system">The star system the ship is in; null when the caller does not know it, and it is then taken as the right one.</param>
        /// <param name="order">"m", "s:&lt;id&gt;" or "c&lt;index&gt;".</param>
        public static HandIn Of(World world, ContractTuning tuning, IReadOnlyList<MainMission> missions, string system, int ship, string order, in Orders o)
        {
            var main = MissionsFeature.Story(missions, o, order);
            var index = -1;
            if (main == null && !(order.Length > 1 && order[0] == 'c' && int.TryParse(order.Substring(1), NumberStyles.None, CultureInfo.InvariantCulture, out index) && index >= 0 && index < o.Active.Count))
                return new HandIn(HandInRefusal.NoOrder, null, -1, null, null, 0, 0);

            string station, resource;
            int left;
            var job = main == null ? o.Active[index] : default;
            DeliverRoute route = null;
            if (main != null)
            {
                station = main.Station; resource = main.Resource; left = main.N - MissionsFeature.ProgressOf(o, main);   // a delivery has no resource: left is 1 until the parts are aboard
            }
            else
            {
                station = tuning.From; resource = job.Resource; left = job.Left;
                if (job.Delivers)   // goods of the exchange: loaded at its dock, handed over at the destination's
                {
                    resource = null;
                    route = tuning.Deliver?.Route(job.To);
                    if (route == null) return new HandIn(HandInRefusal.NoOrder, null, -1, null, null, 0, 0);
                    if (job.Aboard) station = route.Station;
                }
            }

            var take = 0;
            var refusal = HandInRefusal.None;
            if (main != null && main.Counts || main == null && job.Hunts && left > 0) refusal = HandInRefusal.Hunt;
            else if (main != null && main.Delivers && !main.Loads) refusal = HandInRefusal.Fly;
            else if (!Over(world, ship, station) || (job.Delivers && job.Aboard && system != null && system != route.System)) refusal = HandInRefusal.Station;
            else if (main != null && main.Delivers)
            {
                if (o.Progress >= 1) refusal = HandInRefusal.Aboard;
            }
            else if (job.Delivers)
            {
                if (!job.Aboard && Room(world, ship, o) < job.N) refusal = HandInRefusal.NoRoom;
            }
            else if (main != null || !job.Hunts)
            {
                take = Math.Min(Held.Count(world, ship, resource), left);
                if (take <= 0) refusal = HandInRefusal.NoCargo;
            }
            return new HandIn(refusal, main, index, station, resource, left, take);
        }

        static bool Over(World world, int ship, string station) =>
            world != null && world.Bodies.Has(ship) && Dock.At(world, world.Bodies.Get(ship).Pos, out var dock) && dock.Name == station;

        /// <summary>The pieces of room the hold has left after the Deliver goods already aboard (they take no space, but a second load must not count the same room twice); 0 when no feature keeps a hold.</summary>
        static int Room(World world, int ship, in Orders o)
        {
            if (!(world.Find<Hold>() is { } holds) || !holds.Has(ship)) return 0;
            var room = holds.Get(ship).Capacity - holds.Get(ship).Items.Total;
            foreach (var j in o.Active) if (j.Aboard) room -= j.N;
            return room;
        }
    }
}
