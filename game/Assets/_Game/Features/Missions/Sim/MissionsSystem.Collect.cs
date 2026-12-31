using System;
using System.Collections.Generic;
using GD.Core.Sim;

namespace GD.Features.Missions.Sim
{
    /// <summary>The Collect contracts (docs/design/08-progress.md → Contracts): they grow with the pilot, by the ores of the systems reached and the hold of the ship flown.</summary>
    public sealed partial class MissionsSystem
    {
        readonly Dictionary<string, int> least = new Dictionary<string, int>();   // the hold an offer reckons with at least, by class (Hold.Standard): a ship just bought has no Cargo module yet
        readonly List<string> wanted = new List<string>();                            // the ores an offer may ask, made again for every table

        /// <summary>New offers: <see cref="ContractTuning.Offers"/> collect jobs of a resource and an amount; the old ones go. Of two ores drawn the dearer is asked, so the table follows the pilot outward without forgetting Iron.
        /// The random numbers come from the tick and the ship, never from the world's.</summary>
        void Offer(Simulation sim, int id, ref Orders o, in Market market)
        {
            var rng = new Rng(Seed(sim, id, o, 0x4D495353UL));
            o.Offers.Clear();
            Want(o);
            var hold = Math.Max(least[sim.World.Ships.Get(id).Class], sim.World.Find<Hold>() is { } holds && holds.Has(id) ? holds.Get(id).Capacity : 0);
            for (int i = 0; i < tuning.Offers; i++)
            {
                string res = wanted[rng.Next(wanted.Count)], other = wanted[rng.Next(wanted.Count)];
                if (Resource.Find(data, other).Tier > Resource.Find(data, res).Tier) res = other;
                var n = Amount(tuning, hold, tuning.Loads[rng.Next(tuning.Loads.Length)]);
                o.Offers.Add(new Job { Resource = res, N = n, Pay = Perks.Whole(sim.World, id, Perk.Pay, MissionsFeature.Pay(data, tuning, market, res, n)), Line = rng.Next(tuning.Lines.Length) });
            }
            o.Offers.Sort((a, b) => a.Pay.CompareTo(b.Pay));
            OfferDeliver(sim, id, ref o);
            OfferHunt(sim, id, ref o);
            o.OffersAt = sim.Tick + refreshTicks;
            o.Version++;
        }

        /// <summary>The random numbers of one kind of offer. A load or a jump starts the Sim at tick 1 again, so the contracts done and taken count too: the first table is the same until a job is taken or done, and a reload cannot choose.</summary>
        static ulong Seed(Simulation sim, int id, in Orders o, ulong kind) =>
            ((ulong)(uint)sim.Tick << 20) ^ ((ulong)(uint)id * 0x9E3779B97F4A7C15UL) ^ kind ^ ((ulong)(uint)o.ContractsDone * 0xD1B54A32D192ED03UL) ^ ((ulong)(uint)o.Active.Count << 40);

        /// <summary>So many holds of a ship in pieces, to the next <see cref="ContractTuning.Step"/>.</summary>
        public static int Amount(ContractTuning t, float hold, float loads) => Math.Max(1, (int)Math.Round(hold * loads / t.Step)) * t.Step;

        /// <summary>Fills <see cref="wanted"/> with the ores of the systems the pilot has surely been to (<see cref="Reached"/>).</summary>
        void Want(in Orders o)
        {
            wanted.Clear();
            for (int i = 0; Reached(tuning, missions, o, home, system, i, out var at); i++)
                if (at != null) foreach (var r in at.Resources) if (!wanted.Contains(r)) wanted.Add(r);
            if (wanted.Count == 0) foreach (var r in tuning.Ores[0].Resources) wanted.Add(r);   // a home the data gives no ores
        }

        /// <summary>The systems the pilot has surely been to, one by one: the one the ship is in, the exchange's, then where every finished mission led. False past the last one; null when that one has no ores.</summary>
        static bool Reached(ContractTuning t, IReadOnlyList<MainMission> missions, in Orders o, string home, string here, int i, out SystemOres at)
        {
            at = null;
            if (i >= 2 + 2 * missions.Count) return false;
            var m = i < 2 ? null : missions[(i - 2) / 2];
            if (m == null || MissionsFeature.Done(o, m.Id)) at = t.OresOf(i == 0 ? here : i == 1 ? home : i % 2 == 0 ? m.PlaceSystem : m.Goal?.SystemId);
            return true;
        }

        /// <summary>Where the pilot can mine an ore a contract asks for: the system the ship is in when it has it, else the first reached one that does; null when none does.</summary>
        public static SystemOres Source(ContractTuning t, IReadOnlyList<MainMission> missions, in Orders o, string home, string here, string ore)
        {
            for (int i = 0; Reached(t, missions, o, home, here, i, out var at); i++)
                if (at != null && Array.IndexOf(at.Resources, ore) >= 0) return at;
            return null;
        }
    }
}
