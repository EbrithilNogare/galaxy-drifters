using System;
using GD.Core.Sim;

namespace GD.Features.Missions.Sim
{
    /// <summary>How far the first half of a collect order is (the user: picking up and delivering are two steps): the pieces handed in plus those in the hold that are for it. A piece counts for one order only: the tracked
    /// order takes its share of the hold first, then the main mission, then the contracts from the top. Selling the ore takes the count down again.</summary>
    public static class PickedUp
    {
        /// <param name="main">The open main mission (null: none).</param>
        /// <param name="order"><see cref="MissionsFeature.Main"/> or <see cref="MissionsFeature.Contract"/>.</param>
        /// <param name="held">How many of a resource the hold has.</param>
        /// <returns>0 to the order's whole amount; 0 for an order that collects nothing.</returns>
        public static int Of(MainMission main, in Orders o, string order, Func<string, int> held)
        {
            if (!Wants(main, o, order, out var resource, out var done, out var left)) return 0;
            var free = held(resource);
            if (o.Track != order)
            {
                free -= Share(main, o, o.Track, resource);
                for (int i = -1; i < o.Active.Count; i++)
                {
                    var other = i < 0 ? MissionsFeature.Main : MissionsFeature.Contract(i);
                    if (other == order) break;
                    if (other != o.Track) free -= Share(main, o, other, resource);
                }
            }
            return done + Math.Max(0, Math.Min(left, free));
        }

        static int Share(MainMission main, in Orders o, string order, string resource) => Wants(main, o, order, out var its, out _, out var left) && its == resource ? left : 0;

        static bool Wants(MainMission main, in Orders o, string order, out string resource, out int done, out int left)
        {
            resource = null; done = left = 0;
            if (order == MissionsFeature.Main)
            {
                if (main == null || main.Kind != MainMission.Collect) return false;
                resource = main.Resource; done = o.Progress; left = Math.Max(0, main.N - o.Progress);
                return true;
            }
            for (int i = 0; i < o.Active.Count; i++)
            {
                if (MissionsFeature.Contract(i) != order) continue;
                var j = o.Active[i];
                if (j.Delivers || j.Hunts) return false;
                resource = j.Resource; done = j.Done; left = j.Left;
                return true;
            }
            return false;
        }
    }
}
