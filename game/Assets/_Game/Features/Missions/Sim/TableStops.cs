using System;
using System.Globalization;
using GD.Core.Sim;
using GD.Data;

namespace GD.Features.Missions.Sim
{
    /// <summary>What kind of thing stands on the holo table.</summary>
    public enum TableKind { Station, Miners, Rock, Foe, Hidden, Player }

    /// <summary>One place an order sends the ship: the system, the kind of thing there, its name (a station's dock name, who waits), what to do there in a few words and, for what is not a station, where it is.</summary>
    public struct TableStop
    {
        public string System, Name, Words;
        public TableKind Kind;
        public Vec2 At;
        public string Resource;   // a rock: what it is
    }

    /// <summary>The way of one order, for the holo table: <see cref="Next"/> is where to go now (in the system <see cref="OrderFlags.Where"/> says), <see cref="Final"/> where the order ends (the same place when nothing follows).
    /// A collect order goes to the ore's rock while the hold lacks it, then to the station; a delivery loads at the station, then goes to its place; a hunt goes to the enemy's home; a find to the hidden place.</summary>
    public static class TableStops
    {
        /// <summary>False when there is no such order.</summary>
        public static bool Of(DataSet data, System.Collections.Generic.List<TableSystem> chart, in Orders o, string key, string home, Func<string, int> held, out TableStop next, out TableStop final)
        {
            next = final = default;
            if (key == MissionsFeature.Main)
            {
                var m = MissionsFeature.Current(data, o);
                if (m == null) return false;
                Main(data, chart, m, o, home, held, out next, out final);
                return true;
            }
            if (key == null || key.Length < 2 || !int.TryParse(key.Substring(1), out var i) || i < 0 || i >= o.Active.Count) return false;
            Contract(data, chart, o.Active[i], home, held, out next, out final);
            return true;
        }

        static void Main(DataSet data, System.Collections.Generic.List<TableSystem> chart, MainMission m, in Orders o, string home, Func<string, int> held, out TableStop next, out TableStop final)
        {
            var left = Math.Max(0, m.N - o.Progress);
            if (m.Counts)
            {
                next = final = m.Kind == MainMission.Sell ? new TableStop { System = m.PlaceSystem, Kind = TableKind.Station, Name = m.Station, Words = "Sell " + Num(left) } : m.Lair != null ? new TableStop { System = m.PlaceSystem, Kind = TableKind.Foe, Name = "The " + m.Prey, Words = "Destroy", At = m.Goal.At } : m.Drives ? new TableStop { System = m.PlaceSystem, Kind = TableKind.Hidden, Name = "The " + m.Prey, Words = "Drive off " + Num(left), At = m.Goal.At } : m.Hunts ? Foe(chart, m.PlaceSystem, "Destroy " + Num(left)) : Foe(chart, m.PlaceSystem, "Get away", "Pack");
                return;
            }
            if (m.Delivers)
            {
                var place = new TableStop { System = m.Goal.SystemId, Kind = m.Loads ? TableKind.Miners : TableKind.Hidden, Name = Cap(m.Goal.Who), At = m.To(o.Progress).At };
                if (m.Loads && o.Progress < 1)
                {
                    next = new TableStop { System = home, Kind = TableKind.Station, Name = m.Station, Words = "Load " + m.Cargo };
                    place.Words = "Then deliver";
                    final = place;
                    return;
                }
                place.Words = m.Loads ? "Hand over" : m.Marks.Length > 0 ? "Mark " + Num(o.Progress + 1) + " of " + Num(m.N) : "Fly here";
                next = final = place;
                return;
            }
            var station = new TableStop { System = m.StationSystem ?? home, Kind = TableKind.Station, Name = m.Station, Words = "Hand in" };
            Collect(data, chart, m.Resource, left, m.PlaceSystem ?? home, station, held, out next, out final);
        }

        static void Contract(DataSet data, System.Collections.Generic.List<TableSystem> chart, in Job j, string home, Func<string, int> held, out TableStop next, out TableStop final)
        {
            var t = ContractTuning.Of(data);
            if (j.Delivers)
            {
                var route = t.Deliver?.Route(j.To);
                var end = new TableStop { System = j.To, Kind = TableKind.Station, Name = route?.Station, Words = "Then deliver" };
                if (j.Aboard)
                {
                    end.Words = "Hand over";
                    next = final = end;
                    return;
                }
                next = new TableStop { System = home, Kind = TableKind.Station, Name = t.From, Words = "Load " + Num(j.N) + " " + Resource.Find(data, j.Resource).Name };
                final = end;
                return;
            }
            var from = new TableStop { System = home, Kind = TableKind.Station, Name = t.From, Words = "Hand in" };
            Collect(data, chart, j.Resource, j.Left, home, from, held, out next, out final);
        }

        static void Collect(DataSet data, System.Collections.Generic.List<TableSystem> chart, string resource, int left, string ground, TableStop station, Func<string, int> held, out TableStop next, out TableStop final)
        {
            var lack = left - held(resource);
            if (lack <= 0)
            {
                next = final = station;
                return;
            }
            var found = Resource.Find(data, resource);
            var name = found.Name;
            if (found.Src != Resource.Asteroid)   // salvage and drops are taken from ships, not mined: the table shows where they go
            {
                station.Words = "Bring " + Num(lack) + " " + name;
                next = final = station;
                return;
            }
            var system = TableChart.Find(chart, ground);
            next = new TableStop { System = ground, Kind = TableKind.Rock, Name = name + " rocks", Words = "Mine " + Num(lack) + " " + name, Resource = resource, At = Belt(system) };
            station.Words = "Then hand in";
            final = station;
        }

        /// <summary>A point of the ore belt, at the side of the first station away from the star's line (south of it): the rocks are everywhere on the belt, the table shows one.</summary>
        static Vec2 Belt(TableSystem system)
        {
            if (system == null) return default;
            var middle = system.Stations.Count > 0 ? system.Stations[0].At : system.Star;
            var reach = system.BeltRadius > 0f ? system.BeltRadius : 200f;
            return middle + new Vec2(-reach * .35f, -reach * .94f);
        }

        static TableStop Foe(System.Collections.Generic.List<TableSystem> chart, string systemId, string words, string name = MainMission.Foe)
        {
            var system = TableChart.Find(chart, systemId);
            return new TableStop { System = systemId, Kind = TableKind.Foe, Name = name, Words = words, At = system?.FoeAt ?? default };
        }

        static string Cap(string s) => string.IsNullOrEmpty(s) ? s : char.ToUpperInvariant(s[0]) + s.Substring(1);
        static string Num(int n) => n.ToString(CultureInfo.InvariantCulture);
    }
}
