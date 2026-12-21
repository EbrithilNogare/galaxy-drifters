using System.Collections.Generic;
using GD.Core.Sim;

namespace GD.Features.Map.Sim
{
    /// <summary>One flag of the Galaxy map: a star system (an index into <see cref="MapPlan.Systems"/>), the orders whose open step is there (<see cref="Orders"/>, the first the one the flag shows), how many they are, the kind its icon and colour say
    /// (the tracked order's, else the first's) and whether one of them is tracked (the flag is lit).</summary>
    public sealed class FlagSpot
    {
        public int System;
        public string Kind;
        public bool Tracked;
        public readonly List<OrderFlag> Orders = new List<OrderFlag>();

        public int Count => Orders.Count;
    }

    /// <summary>What the Galaxy map flags: the orders' steps (<see cref="OrderFlag"/>, from Core: the feature that gives orders lists them, the Map has never heard of it) grouped by system, one flag for all the orders of a system,
    /// narrowed by a kind chip (<see cref="All"/> or a <see cref="FlagKinds"/> value).</summary>
    public static class FlagBoard
    {
        public const string All = "All";

        /// <summary>The flags to draw, in the order of the systems of the plan; steps in a system the plan does not know are left out.</summary>
        public static List<FlagSpot> Spots(MapPlan plan, IReadOnlyList<OrderFlag> flags, string filter = All)
        {
            var spots = new List<FlagSpot>();
            var at = new Dictionary<int, FlagSpot>();
            foreach (var f in flags)
            {
                if (filter != All && f.Kind != filter) continue;
                var s = plan.SystemIndex(f.System);
                if (s < 0) continue;
                if (!at.TryGetValue(s, out var spot)) { at[s] = spot = new FlagSpot { System = s, Kind = f.Kind }; spots.Add(spot); }
                if (f.Tracked && !spot.Tracked) { spot.Tracked = true; spot.Kind = f.Kind; spot.Orders.Insert(0, f); }   // the tracked order leads the flag
                else spot.Orders.Add(f);
            }
            spots.Sort((a, b) => a.System.CompareTo(b.System));
            return spots;
        }

        /// <summary>How many orders of this kind there are (<see cref="All"/>: every one); the chips use it to say which kinds have any.</summary>
        public static int Count(IReadOnlyList<OrderFlag> flags, string kind)
        {
            var n = 0;
            foreach (var f in flags) if (kind == All || f.Kind == kind) n++;
            return n;
        }

        /// <summary>The flag of a system, or null.</summary>
        public static FlagSpot At(List<FlagSpot> spots, int system)
        {
            foreach (var s in spots) if (s.System == system) return s;
            return null;
        }
    }
}
