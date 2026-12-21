using System;
using System.Globalization;
using GD.Core.Sim;
using GD.Data;

namespace GD.Features.Daily.Sim
{
    /// <summary>Carries out the daily reward's commands (<see cref="DailyFeature.Day"/>, <see cref="DailyFeature.Take"/>, the two Debug ones), watches for the event that unlocks it (data/daily.json) and keeps the save's <c>daily</c>.
    /// The rules are in <see cref="Report"/> and <see cref="TakeReward"/>; nothing here reads a clock. It runs after the features whose events it reads (the first main mission's), before Motion.</summary>
    public sealed class DailySystem : ISystem, IHasStores, ISaves
    {
        const string DayPrefix = DailyFeature.Day + ":";

        readonly DailyTuning tuning;
        readonly bool noWait;   // data/daily.json unlockEvent is empty: no first mission to wait for
        Store<DailyState> states;

        public DailySystem(DataSet data) { tuning = DailyTuning.Of(data); noWait = tuning.UnlockEvent.Length == 0; }

        public void AddStores(World world)
        {
            if (states != null) throw new InvalidOperationException("this DailySystem already belongs to a Simulation: make one per Simulation (DailyFeature.Systems)");
            states = world.AddStore<DailyState>(DailyState.Hash, DailyState.State);
        }

        public void Tick(Simulation sim)
        {
            var world = sim.World;
            var events = sim.Events;
            for (int i = 0; i < events.Count; i++)
            {
                var e = events.Items[i];
                if (noWait || e.Type != tuning.UnlockEvent || !world.Ships.Has(e.Entity)) continue;
                if (!states.Has(e.Entity)) states.Set(e.Entity, default);
                states.Get(e.Entity).Unlocked = true;
            }
            foreach (var c in sim.Commands)
            {
                bool day = c.Type.StartsWith(DayPrefix, StringComparison.Ordinal);
                if (!day && c.Type != DailyFeature.Take && c.Type != DailyFeature.DebugNextDay && c.Type != DailyFeature.DebugReset) continue;
                if (!world.Alive(c.Entity) || !world.Ships.Has(c.Entity)) continue;
                if (!states.Has(c.Entity)) states.Set(c.Entity, default);
                ref var s = ref states.Get(c.Entity);
                if (day)
                {
                    if (int.TryParse(c.Type.AsSpan(DayPrefix.Length), NumberStyles.None, CultureInfo.InvariantCulture, out var n) && n >= 1 && n <= DailySave.MaxDay - 1000) Report(ref s, n);
                }
                else if (c.Type == DailyFeature.Take) TakeReward(sim, c.Entity, ref s);
                else if (c.Type == DailyFeature.DebugNextDay)
                {
                    if (s.Real == 0) s.Real = s.Seen;
                    s.Skew++;
                    s.Unlocked = true;
                    Apply(ref s, Math.Min(s.Real + s.Skew, DailySave.MaxDay));
                }
                else s = new DailyState { Real = s.Real, Unlocked = s.Unlocked };
            }
        }

        /// <summary>The View reports the calendar day it is (days since 1970, the player's own clock). The first report ever is the day the game began: no reward that day. A day before the latest seen (the clock was set back) changes nothing.</summary>
        void Report(ref DailyState s, int reported)
        {
            int day = Math.Min(reported + s.Skew, DailySave.MaxDay);
            if (day < s.Seen) return;
            s.Real = reported;
            Apply(ref s, day);
        }

        void Apply(ref DailyState s, int day)
        {
            if (s.Born == 0) { s.Born = s.Seen = day; return; }
            if (day < s.Seen) return;
            s.Seen = day;
            s.Waiting = (s.Unlocked || noWait) && day > s.Born && day > s.Taken;   // a reward not taken on its day is gone: today's is worked out afresh from the last one taken
        }

        void TakeReward(Simulation sim, int ship, ref DailyState s)
        {
            if (!s.Waiting) return;
            int place = s.Next, amount = tuning.AmountOf(place);
            if (!Antimatter.Give(sim.World, ship, amount)) return;   // nobody keeps the currency: the reward stays
            s.Taken = s.Seen; s.Streak = place; s.Waiting = false;
            sim.Emit(new Event(DailyFeature.Taken, ship, amount, value: place));
        }

        public void Save(Simulation sim, int player, SaveData into, long unixNow)
        {
            if (!states.Has(player)) return;
            var s = states.Get(player);
            into.Daily = new DailySave { Born = s.Born, Seen = s.Seen, Taken = s.Taken, Streak = s.Streak, Waiting = s.Waiting, Unlocked = s.Unlocked };
        }

        public void Load(Simulation sim, int player, SaveData from, long unixNow)
        {
            var d = from.Daily ?? new DailySave();   // made to fit, never refused: no day later than the latest seen, a reward waits only once unlocked
            states.Set(player, new DailyState { Born = Math.Min(d.Born, d.Seen), Seen = d.Seen, Taken = Math.Min(d.Taken, d.Seen), Streak = d.Streak, Waiting = d.Waiting && (d.Unlocked || noWait), Unlocked = d.Unlocked });
        }
    }
}
