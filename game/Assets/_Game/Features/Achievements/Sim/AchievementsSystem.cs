using System;
using System.Collections.Generic;
using GD.Core.Sim;
using GD.Data;

namespace GD.Features.Achievements.Sim
{
    /// <summary>Gives every ship an <see cref="Achieved"/> on its first tick, adds the events of this tick to the counters (data/achcounts.json) and earns every achievement whose counter has reached its goal
    /// (data/achievements.json). Runs after Levels, so it sees the events of every feature before it. Emits <see cref="AchievementsFeature.Unlocked"/> once per achievement earned. What the systems own instead of saying it with
    /// an event is read once a second (AchievementsSystem.Tallies.cs).</summary>
    public sealed partial class AchievementsSystem : ISystem, IHasStores, ISaves
    {
        readonly Counter[] counters;
        readonly Achievement[] list;
        readonly string[] counterIds;
        readonly int[] counterOf;   // the counter's place for each achievement
        readonly string[] kinds;
        readonly int[] kindOf;      // the kind's place for each achievement
        readonly int[][] sums;      // the counters a sum adds up (null: no sum)
        Store<Achieved> stores;

        public AchievementsSystem(DataSet data)
        {
            var all = data.Get(Counter.Topic());
            counters = new Counter[all.Count];
            counterIds = new string[all.Count];
            for (int i = 0; i < counters.Length; i++) { counters[i] = all[i]; counterIds[i] = all[i].Id; }
            sums = new int[counters.Length][];
            for (int i = 0; i < counters.Length; i++) if (counters[i].Sum.Length > 0) sums[i] = Array.ConvertAll(counters[i].Sum, s => Array.IndexOf(counterIds, s));
            var kindList = data.Get(AchievementKind.Topic());
            kinds = new string[kindList.Count];
            for (int i = 0; i < kinds.Length; i++) kinds[i] = kindList[i].Id;
            ores = Ores(data);
            var items = data.Get(Achievement.Topic());
            list = new Achievement[items.Count];
            counterOf = new int[items.Count];
            kindOf = new int[items.Count];
            for (int i = 0; i < list.Length; i++) { list[i] = items[i]; counterOf[i] = Array.IndexOf(counterIds, items[i].Counter); kindOf[i] = Array.IndexOf(kinds, items[i].Kind); }
        }

        public void AddStores(World world)
        {
            if (stores != null) throw new InvalidOperationException("this AchievementsSystem already belongs to a Simulation: make one per Simulation (AchievementsFeature.Systems)");
            stores = world.AddStore<Achieved>(Achieved.Hash, Achieved.State);
        }

        Achieved Fresh() => new Achieved { Counts = new int[counters.Length], Sets = new int[counters.Length], Got = new bool[list.Length], Full = new bool[kinds.Length], Last = -1, Touched = -1, Ids = counterIds };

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
                    var place = Array.IndexOf(counters[c].Events, e.Type);
                    if (place < 0) continue;
                    if (counters[c].Set) { if (stores.Has(e.Entity)) See(ref stores.Get(e.Entity), c, place); continue; }
                    var n = counters[c].Amount == Counter.One ? 1L : counters[c].Amount == Counter.Value ? (long)e.Value : e.Other;
                    if (n <= 0) continue;
                    if (counters[c].Who == Counter.Self) { if (stores.Has(e.Entity)) Add(ref stores.Get(e.Entity), c, n); }
                    else if (!stores.Has(e.Entity)) for (int id = 1; id < world.NextId; id++) if (stores.Has(id)) Add(ref stores.Get(id), c, n);
                }
            }
            for (int id = 1; id < world.NextId; id++)
                if (stores.Has(id)) { if (sim.Tick % TallyTicks == 1) Read(sim, id); Earn(sim, id, ref stores.Get(id)); }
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
            for (int k = 0; k < kinds.Length; k++)
            {
                if (a.Full[k] || !AllOf(a, k)) continue;
                a.Full[k] = true;
                sim.Emit(new Event(AchievementsFeature.Of(AchievementsFeature.All(kinds[k])), id));
            }
        }

        bool AllOf(in Achieved a, int kind)
        {
            var any = false;
            for (int i = 0; i < list.Length; i++) if (kindOf[i] == kind) { if (!a.Got[i]) return false; any = true; }
            return any;
        }

        /// <summary>The save's achievements and counted numbers, in the order of the data.</summary>
        public void Save(Simulation sim, int player, SaveData into, long unixNow)
        {
            if (!stores.Has(player)) return;
            ref var a = ref stores.Get(player);
            var save = new AchievementsSave();
            for (int i = 0; i < list.Length; i++) if (a.Got[i]) save.Got.Add(list[i].Id);
            for (int k = 0; k < kinds.Length; k++) if (a.Full[k]) save.Got.Add(AchievementsFeature.All(kinds[k]));
            for (int c = 0; c < counters.Length; c++)
            {
                var n = counters[c].Set ? a.Sets[c] : sums[c] != null ? 0 : a.Counts[c];   // a set as its bits; a sum is worked out again
                if (n > 0) save.Counts.Add(new SavedCount(counterIds[c], n));
            }
            if (into.Achievements is { } before)   // what this version does not know is carried on
            {
                GameSave.KeepUnknown(save.Got, before.Got, id => Array.Exists(list, x => x.Id == id) || Array.Exists(kinds, k => AchievementsFeature.All(k) == id), AchievementsSave.MaxGot);
                foreach (var n in before.Counts)
                    if (save.Counts.Count < AchievementsSave.MaxCounts && Array.IndexOf(counterIds, n.Id) < 0) save.Counts.Add(n);
            }
            into.Achievements = save;
        }

        /// <summary>What the save holds that today's data still knows; the rest is dropped.</summary>
        public void Load(Simulation sim, int player, SaveData from, long unixNow)
        {
            var a = Fresh();
            var saved = from.Achievements ?? new AchievementsSave();
            foreach (var n in saved.Counts) { var c = Array.IndexOf(counterIds, n.Id); if (c < 0) continue; if (counters[c].Set) { a.Sets[c] = Math.Max(0, n.N); a.Counts[c] = Bits(a.Sets[c]); } else if (sums[c] == null) a.Counts[c] = Math.Max(0, n.N); }
            AddUp(ref a);
            for (int k = 0; k < kinds.Length; k++) a.Full[k] = saved.Got.Contains(AchievementsFeature.All(kinds[k]));
            for (int i = 0; i < list.Length; i++) if (saved.Got.Contains(list[i].Id)) { a.Got[i] = true; a.Total++; a.Last = i; }
            stores.Set(player, a);
        }
    }
}
