using System;
using System.Collections.Generic;
using GD.Core.Sim;
using GD.Data;

namespace GD.Features.Achievements.Sim
{
    /// <summary>What the player has instead of what happened: once a second every system that is <see cref="ITallies"/> says its numbers, and what lies in Core (the hold, the locker, the languages) is read here. A number only grows:
    /// a module sold again was still owned.</summary>
    public sealed partial class AchievementsSystem : ITallyBook
    {
        const int TallyTicks = Simulation.TickRate;
        /// <summary>The counters read from Core (their ids in data/achcounts.json).</summary>
        const string FullHold = "fullhold", Minerals = "minerals", BestMarks = "m4", Languages = "languages";
        const int Best = 4;   // the highest mark

        readonly string[] ores;   // the minerals of rocks, in the order of data/resources.json
        int reading;

        static string[] Ores(DataSet data)
        {
            var found = new List<string>();
            foreach (var r in data.Get(Resource.Topic())) if (r.Src == Resource.Asteroid) found.Add(r.Id);
            return found.ToArray();
        }

        void Read(Simulation sim, int player)
        {
            reading = player;
            foreach (var system in sim.Systems) if (system is ITallies owner) owner.Tally(sim, player, this);
            FromCore(sim.World, player);
            AddUp(ref stores.Get(player));
        }

        void FromCore(World world, int player)
        {
            if (world.Find<Hold>() is { } holds && holds.Has(player) && holds.Get(player) is var hold && hold.Capacity > 0 && hold.Items.Total == hold.Capacity) Number(FullHold, 1);   // to the last piece: more than fits is no work of yours (what a vault saved of a lost ship)
            for (int i = 0; i < ores.Length; i++) if (Hold.Count(world, player, ores[i]) > 0) Member(Minerals, i);
            if (world.Lockers.Has(player))
            {
                var items = world.Lockers.Get(player).Items;
                int n = 0;
                for (int i = 0; i < items.Entries; i++) if (items.At(i).Mark == Best) n += items.At(i).Count;
                Number(BestMarks, n);
            }
            if (world.Find<Tongues>() is { } tongues && tongues.Has(player))
            {
                var t = tongues.Get(player);
                int n = 0;
                foreach (var how in t.How) if (how == Tongue.Known) n++;
                Number(Languages, n);
            }
        }

        public void Number(string counter, int n)
        {
            var c = Array.IndexOf(counterIds, counter);
            if (c < 0) return;
            ref var a = ref stores.Get(reading);
            if (n > a.Counts[c]) a.Counts[c] = n;
        }

        public void Member(string counter, int place)
        {
            var c = Array.IndexOf(counterIds, counter);
            if (c >= 0) See(ref stores.Get(reading), c, place);
        }

        static void See(ref Achieved a, int counter, int place)
        {
            if (place < 0 || place >= Counter.MostOfSet || (a.Sets[counter] & (1 << place)) != 0) return;
            a.Sets[counter] |= 1 << place;
            a.Counts[counter] = Bits(a.Sets[counter]);
        }

        static int Bits(int set) { int n = 0; for (; set != 0; set &= set - 1) n++; return n; }

        void AddUp(ref Achieved a)
        {
            for (int c = 0; c < sums.Length; c++)
            {
                if (sums[c] == null) continue;
                a.Counts[c] = 0;
                foreach (var part in sums[c]) a.Counts[c] += a.Counts[part];
            }
        }
    }
}
