using System;
using System.Collections.Generic;
using GD.Core.Sim;

namespace GD.Features.Lairs.Sim
{
    /// <summary>The bosses that are away, in and out of the save (docs/design/12-save.md): the second a boss died is noted once, when it dies (or at the load, made to fit), and written as it is, so an idle game gives the same save again. This system's deaths are in its
    /// <see cref="Lair"/>s, those of other systems stay on the player's ship (<see cref="LairClock"/>) until their time is over.</summary>
    public sealed partial class LairShips : ISaves
    {
        public void Save(Simulation sim, int player, SaveData into, long unixNow) => into.Lairs = Export(sim);

        public void Load(Simulation sim, int player, SaveData from, long unixNow) => Import(sim, player, from.Lairs);

        internal List<LairDeath> Export(Simulation sim)
        {
            var into = new List<LairDeath>();
            var clocks = world.Find<LairClock>();
            for (int id = 1; clocks.Count > 0 && id < world.NextId; id++)
            {
                if (!clocks.Has(id)) continue;
                var c = clocks.Get(id);
                for (int i = 0; i < c.Lairs.Length; i++)
                    if ((lairs.Count == 0 || Array.FindIndex(plans, p => p.Id == c.Lairs[i]) < 0) && Away(sim, PlanOf(c.Lairs[i]), c.Died[i])) into.Add(new LairDeath(c.Lairs[i], c.Died[i]));
            }
            for (int id = 1; id < world.NextId; id++)
                if (lairs.Has(id) && lairs.Get(id).Boss == 0 && lairs.Get(id).Died >= 0 && lairs.Get(id).Back > 0) into.Add(new LairDeath(lairs.Get(id).Id, lairs.Get(id).Died));
            into.Sort((a, b) => string.CompareOrdinal(a.Lair, b.Lair));
            return into;
        }

        internal void Import(Simulation sim, int player, IReadOnlyList<LairDeath> saved)
        {
            if (sim.Tick != 0) throw new InvalidOperationException("the lairs are loaded before the first tick");
            var ids = new List<string>();
            var died = new List<long>();
            if (saved != null)
                foreach (var d in saved)
                {
                    var plan = PlanOf(d.Lair);
                    var at = Math.Min(d.At, WallClock.Second(sim));   // a death in the future: the clock was set back, it counts as one just now
                    if (plan == null || ids.Contains(d.Lair) || !Away(sim, plan, at)) continue;
                    ids.Add(d.Lair); died.Add(at);
                }
            if (ids.Count > 0) world.Find<LairClock>().Set(player, new LairClock { Lairs = ids.ToArray(), Died = died.ToArray() });
        }

        static bool Away(Simulation sim, LairPlan plan, long died) => died * Simulation.TickRate + plan.BackTicks > WallClock.Ticks(sim);

        /// <summary>The second that lair's boss died, from the loaded game; -1: it is at home.</summary>
        long DiedAt(string lair)
        {
            var clocks = world.Find<LairClock>();
            for (int id = 1; clocks.Count > 0 && id < world.NextId; id++)
            {
                if (!clocks.Has(id)) continue;
                var i = Array.IndexOf(clocks.Get(id).Lairs, lair);
                if (i >= 0) return clocks.Get(id).Died[i];
            }
            return -1;
        }

        LairPlan PlanOf(string id)
        {
            foreach (var l in data.Get(LairPlan.Topic())) if (l.Id == id) return l;
            return null;
        }
    }
}
