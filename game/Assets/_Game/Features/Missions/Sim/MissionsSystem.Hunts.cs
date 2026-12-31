using System;
using System.Collections.Generic;
using GD.Core.Sim;

namespace GD.Features.Missions.Sim
{
    /// <summary>The Hunt contracts (docs/design/08-progress.md → Contracts): the exchange pays for enemies of one kind destroyed in one star system the pilot has reached. Only the player's own kills count (Combat's
    /// <see cref="MissionsFeature.Killed"/>); with all of them down the contract is handed in at the exchange with the hand-in command, which pays.</summary>
    public sealed partial class MissionsSystem
    {
        readonly List<Prey> grounds = new List<Prey>();   // the prey an offer may name, made again for every offer

        /// <summary>The Hunt offers, after the collect and Deliver ones: <see cref="HuntTuning.Offers"/> of them, each in a system the pilot has surely been to (<see cref="Reached"/>) that has prey, sorted by pay.
        /// Their random numbers are their own, so the other offers stay as they were.</summary>
        void OfferHunt(Simulation sim, int id, ref Orders o)
        {
            var h = tuning.Hunt;
            if (h == null) return;
            grounds.Clear();
            for (int i = 0; Reached(tuning, missions, o, home, system, i, out var at); i++)
                if (at != null && h.In(at.System) is { } prey && !grounds.Contains(prey)) grounds.Add(prey);
            if (grounds.Count == 0) return;
            var rng = new Rng(((ulong)(uint)sim.Tick << 20) ^ ((ulong)(uint)id * 0x9E3779B97F4A7C15UL) ^ 0x48554E54UL ^ ((ulong)(uint)o.ContractsDone * 0xD1B54A32D192ED03UL) ^ ((ulong)(uint)o.Active.Count << 40));   // a load or a jump starts at tick 1 again: the same table until a job is taken or done
            int first = o.Offers.Count;
            for (int i = 0; i < h.Offers; i++)
            {
                var prey = grounds[rng.Next(grounds.Count)];
                var foe = prey.Foes[rng.Next(prey.Foes.Length)];
                var n = h.Counts[rng.Next(h.Counts.Length)];
                o.Offers.Add(new Job { Foe = foe.Foe, FoeSystem = prey.System, N = n, Pay = Perks.Whole(sim.World, id, Perk.Pay, MissionsFeature.HuntPay(prey, foe, n)), Line = rng.Next(h.Lines.Length) });
            }
            o.Offers.Sort(first, o.Offers.Count - first, Comparer<Job>.Create((a, b) => a.Pay.CompareTo(b.Pay)));
        }

        /// <summary>Counts the player's kills of this tick (Missions runs after Combat) on the first unfinished Hunt contract they fit: that enemy, in the system this Sim plays. No kill counts twice, as no piece of ore does. It runs before the tick's commands.</summary>
        void CountHunts(Simulation sim)
        {
            for (int i = 0; i < sim.Events.Count; i++)
            {
                var e = sim.Events.Items[i];
                if (!e.Type.StartsWith(MissionsFeature.Killed, StringComparison.Ordinal) || !orders.Has(e.Entity)) continue;
                ref var o = ref orders.Get(e.Entity);
                var counted = false;
                for (int k = 0; k < o.Active.Count; k++)
                {
                    var job = o.Active[k];
                    if (!job.Hunts || job.Left <= 0 || job.FoeSystem != system || string.CompareOrdinal(e.Type, MissionsFeature.Killed.Length, job.Foe, 0, int.MaxValue) != 0) continue;
                    job.Done++;
                    o.Active[k] = job;
                    counted = true;
                    break;
                }
                if (!counted) continue;
                o.Message = null; o.Version++;
            }
        }
    }
}
