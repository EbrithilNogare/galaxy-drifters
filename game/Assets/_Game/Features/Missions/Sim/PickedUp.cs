using System;
using System.Collections.Generic;
using GD.Core.Sim;

namespace GD.Features.Missions.Sim
{
    /// <summary>How far the first half of a collect order is (the user: picking up and delivering are two steps): the pieces handed in plus those in the hold that are for it. A piece counts for one order only: the tracked
    /// order takes its share of the hold first, then the main mission, then the open side ones, then the contracts from the top. Selling the ore takes the count down again.</summary>
    public static class PickedUp
    {
        /// <param name="main">The open main mission (null: none).</param>
        /// <param name="order"><see cref="MissionsFeature.Main"/>, <see cref="MissionsFeature.SideKey"/> or <see cref="MissionsFeature.Contract"/>.</param>
        /// <param name="held">How many of a resource the hold has.</param>
        /// <param name="story">All the missions, for the side ones' collects (null: none is asked of them).</param>
        /// <returns>0 to the order's whole amount; 0 for an order that collects nothing.</returns>
        public static int Of(MainMission main, in Orders o, string order, Func<string, int> held, IReadOnlyList<MainMission> story = null)
        {
            if (!Wants(main, story, o, order, out var resource, out var done, out var left)) return 0;
            var free = held(resource);
            if (o.Track != order) free -= Share(main, story, o, o.Track, resource) + Before(main, story, o, order, resource);
            return done + Math.Max(0, Math.Min(left, free));
        }

        /// <summary>What the orders that come before <paramref name="order"/> take of the hold (the tracked one is counted apart).</summary>
        static int Before(MainMission main, IReadOnlyList<MainMission> story, in Orders o, string order, string resource)
        {
            if (order == MissionsFeature.Main) return 0;
            var taken = o.Track == MissionsFeature.Main ? 0 : Share(main, story, o, MissionsFeature.Main, resource);
            for (int i = 0; story != null && i < story.Count; i++)
            {
                if (story[i].Kind != MainMission.Collect || !MissionsFeature.IsOpen(story, o, i)) continue;
                var side = MissionsFeature.SideKey(story[i].Id);
                if (side == order) return taken;
                if (side != o.Track) taken += Share(main, story, o, side, resource);
            }
            for (int i = 0; i < o.Active.Count; i++)
            {
                var other = MissionsFeature.Contract(i);
                if (other == order) break;
                if (other != o.Track) taken += Share(main, story, o, other, resource);
            }
            return taken;
        }

        static int Share(MainMission main, IReadOnlyList<MainMission> story, in Orders o, string order, string resource) => Wants(main, story, o, order, out var its, out _, out var left) && its == resource ? left : 0;

        static bool Wants(MainMission main, IReadOnlyList<MainMission> story, in Orders o, string order, out string resource, out int done, out int left)
        {
            resource = null; done = left = 0;
            var mission = order == MissionsFeature.Main ? main : story != null && MissionsFeature.SideId(order) is { } id ? MissionsFeature.Side(story, o, id) : null;
            if (order == MissionsFeature.Main || MissionsFeature.SideId(order) != null)
            {
                if (mission == null || mission.Kind != MainMission.Collect) return false;
                resource = mission.Resource; done = MissionsFeature.ProgressOf(o, mission); left = Math.Max(0, mission.N - done);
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
