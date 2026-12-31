using System;
using System.Collections.Generic;
using GD.Core.Sim;
using GD.Data;

namespace GD.Features.Missions.Sim
{
    /// <summary>Where the open step of each order is, for the Map's flags (<see cref="OrderFlag"/>, Core): one flag per order, in the star system its next step is in (<see cref="TableStops"/> says which). It reads orders and
    /// the hold's count only, so it needs no star system of its own.</summary>
    public static class OrderFlags
    {
        /// <summary>Adds the flags of the main mission, of every open side mission and of every taken contract to <paramref name="into"/>.</summary>
        public static void Of(DataSet data, in Orders o, in Bearings ship, List<OrderFlag> into)
        {
            var none = new List<TableSystem>();   // no chart: a flag needs the system, not the place in it
            var main = MissionsFeature.Current(data, o);
            if (main != null) into.Add(new OrderFlag(Where(data, none, o, MissionsFeature.Main, ship), KindOf(main), MissionsFeature.Main, main.Name, o.Track == MissionsFeature.Main));
            var story = data.Get(MainMission.Topic());
            for (int i = 0; i < story.Count; i++)
            {
                if (!MissionsFeature.IsOpen(story, o, i)) continue;
                var key = MissionsFeature.SideKey(story[i].Id);
                into.Add(new OrderFlag(Where(data, none, o, key, ship), KindOf(story[i]), key, story[i].Name, o.Track == key));
            }
            for (int i = 0; i < o.Active.Count; i++)
            {
                var key = MissionsFeature.Contract(i);
                var j = o.Active[i];
                into.Add(new OrderFlag(Where(data, none, o, key, ship), KindOf(j), key, j.Hunts ? MissionsFeature.JobName(data, j) : MissionsFeature.Num(j.N) + " " + Resource.Find(data, j.Resource).Name, o.Track == key));
            }
            for (int i = 0; ship.Taken != null && i < ship.Taken.Count; i++)
            {
                var b = ship.Taken[i];
                var key = MissionsFeature.BountyKey(b.Id);
                into.Add(new OrderFlag(b.System, FlagKinds.Hunt, key, b.Name, o.Track == key));
            }
        }

        /// <summary>The kind of a contract: collect, deliver or hunt.</summary>
        public static string KindOf(in Job j) => j.Hunts ? FlagKinds.Hunt : j.Delivers ? FlagKinds.Deliver : FlagKinds.Collect;

        static string Where(DataSet data, List<TableSystem> none, in Orders o, string key, in Bearings ship) => TableStops.Of(data, none, o, key, ship, out var next, out _) ? next.System : ship.Home;

        /// <summary>The kind of the main mission: collect, deliver, find or hunt.</summary>
        public static string KindOf(MainMission m) =>
            m.Hunts || m.Kind == MainMission.Escape ? FlagKinds.Hunt : m.Kind == MainMission.Find ? FlagKinds.Find : m.Delivers ? FlagKinds.Deliver : FlagKinds.Collect;

        /// <summary>What Set course does for the order <paramref name="key"/>: the system its flag is in (the Map opens there; null when the order has no flag) and the point to point the ship at, which is only given when the step is in the system
        /// the ship is in (<paramref name="here"/>, null: not known, taken as here): <paramref name="place"/> when the order has one, else <paramref name="dock"/> (its station's dock); none when it has neither.</summary>
        public static (string System, Vec2? MoveTo) Course(List<OrderFlag> flags, string key, string here, Vec2? place, Vec2? dock)
        {
            var system = SystemOf(flags, key);
            var inHere = system == null || here == null || system == here;
            return (system, inHere ? place ?? dock : null);
        }

        /// <summary>The system of the order <paramref name="key"/> ("m", "c0") among flags made by <see cref="Of"/>; null when there is none.</summary>
        public static string SystemOf(List<OrderFlag> flags, string key)
        {
            foreach (var f in flags) if (f.Order == key) return f.System;
            return null;
        }
    }
}
