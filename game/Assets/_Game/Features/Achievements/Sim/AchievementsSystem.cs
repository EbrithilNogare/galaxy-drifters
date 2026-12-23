using System;
using System.Collections.Generic;
using GD.Core.Sim;
using GD.Data;

namespace GD.Features.Achievements.Sim
{
    /// <summary>Gives every ship an <see cref="Achieved"/> on its first tick, adds the events of this tick to the counters (data/achcounts.json) and earns every achievement whose counter has reached its goal
    /// (data/achievements.json). Runs after Levels, so it sees the events of every feature before it. Emits <see cref="AchievementsFeature.Unlocked"/> once per achievement earned.</summary>
    public sealed class AchievementsSystem : ISystem, IHasStores, ISaves
    {
        readonly Counter[] counters;
        readonly Achievement[] list;
        readonly string[] counterIds;
        readonly int[] counterOf;   // the counter's place for each achievement
        Store<Achieved> stores;

        public AchievementsSystem(DataSet data)
        {
            var all = data.Get(Counter.Topic());
            counters = new Counter[all.Count];
            counterIds = new string[all.Count];
            for (int i = 0; i < counters.Length; i++) { counters[i] = all[i]; counterIds[i] = all[i].Id; }
            var items = data.Get(Achievement.Topic());
            list = new Achievement[items.Count];
            counterOf = new int[items.Count];
            for (int i = 0; i < list.Length; i++) { list[i] = items[i]; counterOf[i] = Array.IndexOf(counterIds, items[i].Counter); }
        }

        public void AddStores(World world)
        {
            if (stores != null) throw new InvalidOperationException("this AchievementsSystem already belongs to a Simulation: make one per Simulation (AchievementsFeature.Systems)");
            stores = world.AddStore<Achieved>(Achieved.Hash, Achieved.State);
        }

        Achieved Fresh() => new Achieved { Counts = new int[counters.Length], Got = new bool[list.Length], Last = -1, Touched = -1, Ids = counterIds };

        public void Tick(Simulation sim)
        {
            var world = sim.World;
            for (int id = 1; id < world.NextId; id++)
                if (world.Ships.Has(id) && !stores.Has(id)) stores.Set(id, Fresh());
            var count = sim.Events.Count;   // our own event is added below: do not read it back
            for (int i = 0; i < count; i++)
            {
                var e = sim.Events.Items[i];
                for (int c = 0; c < counters.Length; c++)
                {
                    if (Array.IndexOf(counters[c].Events, e.Type) < 0) continue;
                    var n = counters[c].Amount == Counter.One ? 1L : counters[c].Amount == Counter.Value ? (long)e.Value : e.Other;
                    if (n <= 0) continue;
                    if (counters[c].Who == Counter.Self) { if (stores.Has(e.Entity)) Add(ref stores.Get(e.Entity), c, n); }
                    else if (!stores.Has(e.Entity)) for (int id = 1; id < world.NextId; id++) if (stores.Has(id)) Add(ref stores.Get(id), c, n);
                }
            }
            for (int id = 1; id < world.NextId; id++)
                if (stores.Has(id)) Earn(sim, id, ref stores.Get(id));
        }

        void Add(ref Achieved a, int counter, long n) { a.Counts[counter] = (int)Math.Min(GD.Core.Sim.Save.MaxSingle, a.Counts[counter] + n); if (Array.IndexOf(counterOf, counter) >= 0) a.Touched = counter; }

        void Earn(Simulation sim, int id, ref Achieved a)
        {
            for (int i = 0; i < list.Length; i++)
            {
                if (a.Got[i] || counterOf[i] < 0 || a.Counts[counterOf[i]] < list[i].Goal) continue;
                a.Got[i] = true; a.Total++; a.Last = i;
                sim.Emit(new Event(AchievementsFeature.Unlocked, id, i, value: a.Total));
                sim.Emit(new Event(AchievementsFeature.Of(list[i].Id), id));
            }
        }

        /// <summary>The save's achievements and counted numbers, in the order of the data.</summary>
        public void Save(Simulation sim, int player, SaveData into, long unixNow)
        {
            if (!stores.Has(player)) return;
            ref var a = ref stores.Get(player);
            var save = new AchievementsSave();
            for (int i = 0; i < list.Length; i++) if (a.Got[i]) save.Got.Add(list[i].Id);
            for (int c = 0; c < counters.Length; c++) if (a.Counts[c] > 0) save.Counts.Add(new SavedCount(counterIds[c], a.Counts[c]));
            into.Achievements = save;
        }

        /// <summary>What the save holds that today's data still knows; the rest is dropped.</summary>
        public void Load(Simulation sim, int player, SaveData from, long unixNow)
        {
            var a = Fresh();
            var saved = from.Achievements ?? new AchievementsSave();
            foreach (var n in saved.Counts) { var c = Array.IndexOf(counterIds, n.Id); if (c >= 0) a.Counts[c] = Math.Max(0, n.N); }
            for (int i = 0; i < list.Length; i++) if (saved.Got.Contains(list[i].Id)) { a.Got[i] = true; a.Total++; a.Last = i; }
            stores.Set(player, a);
        }
    }
}
