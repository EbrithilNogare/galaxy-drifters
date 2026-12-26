using System;
using System.Collections.Generic;
using GD.Core.Sim;
using GD.Data;

namespace GD.Features.Missions.Sim
{
    /// <summary>Where the open step of each order is, for the Map's flags (<see cref="OrderFlag"/>, Core): one flag per order, in the star system its next step is in. A collect order is in the system its ore is mined in while the hold lacks it
    /// (<see cref="MainMission.PlaceSystem"/>), then at the station that takes it (<paramref name="home"/>, the system Earth Station is in); a delivery loads at home, then flies to its place; a find flies to its place; a hunt is in its
    /// system; a contract is handed in at home, a Deliver contract is loaded there and handed over in its destination's system (<see cref="Where(in Job, string)"/>). It reads orders and the hold's count only, so it needs neither the Map nor the HUD.</summary>
    public static class OrderFlags
    {
        /// <summary>Adds the flags of the main mission and of every taken contract to <paramref name="into"/>. <paramref name="held"/>: how many pieces of a resource the hold has.</summary>
        public static void Of(DataSet data, string home, in Orders o, Func<string, int> held, List<OrderFlag> into)
        {
            var main = MissionsFeature.Current(data, o);
            if (main != null) into.Add(new OrderFlag(Where(main, o, home, held), KindOf(main), MissionsFeature.Main, main.Name, o.Track == MissionsFeature.Main));
            for (int i = 0; i < o.Active.Count; i++)
            {
                var key = MissionsFeature.Contract(i);
                var j = o.Active[i];
                into.Add(new OrderFlag(Where(j, home), j.Delivers ? FlagKinds.Deliver : FlagKinds.Collect, key, j.N + " " + Resource.Find(data, j.Resource).Name, o.Track == key));
            }
        }

        /// <summary>The system of a contract's open step: the exchange's (<paramref name="home"/>) for a collect one and for a Deliver one that is not loaded yet, the destination once its goods are aboard.</summary>
        public static string Where(in Job j, string home) => j.Delivers && j.Aboard ? j.To : home;

        /// <summary>The system of the main mission's open step.</summary>
        public static string Where(MainMission m, in Orders o, string home, Func<string, int> held)
        {
            if (m.Counts) return m.PlaceSystem;
            if (m.Delivers) return m.Loads && o.Progress < 1 ? home : m.Goal.SystemId;
            return m.PlaceSystem != null && held(m.Resource) < m.N - o.Progress ? m.PlaceSystem : m.StationSystem ?? home;
        }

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
