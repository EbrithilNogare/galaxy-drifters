using System;
using GD.Core.Sim;
using GD.Data;

namespace GD.Features.Missions.Sim
{
    /// <summary>What kind of thing stands on the holo table.</summary>
    public enum TableKind { Station, Miners, Rock, Foe, Hidden, Player, Jump }

    /// <summary>One place an order sends the ship: the system, the kind of thing there, its name (a station's dock name, who waits), what to do there in a few words and, for what is not a station, where it is.</summary>
    public struct TableStop
    {
        public string System, Name, Words;
        public TableKind Kind;
        public Vec2 At;
        public string Resource;   // a rock: what it is
        public string Foe;        // a Hunt contract's enemy (an id of data/foes.json); null for a main mission's
        public bool Gather;       // what the order lacks is still to be mined or taken from ships, all over the system
        public string Model;      // a named bounty's ship: its own picture, not the system's enemy
    }

    /// <summary>What the way of an order depends on beside the order: the system Earth Station is in, the one the ship is in (null: not known, taken as home), what the hold has of a resource and whether it is full.</summary>
    public readonly struct Bearings
    {
        public readonly string Home, Here;
        public readonly Func<string, int> Held;
        public readonly bool Full;
        /// <summary>The named bounties the pilot has (null: none).</summary>
        public readonly System.Collections.Generic.IReadOnlyList<Bounty> Taken;

        public Bearings(string home, string here, Func<string, int> held, bool full = false, System.Collections.Generic.IReadOnlyList<Bounty> taken = null) { Home = home; Here = here ?? home; Held = held; Full = full; Taken = taken; }
    }

    /// <summary>The way of one order, the one place that says it (the holo table, the next step in words, the big key and the Map's flags all read it): <see cref="Next"/> is where to go now, <see cref="Final"/> where the
    /// order ends (the same place when nothing follows). A collect order goes to the ore's rock while the hold lacks it and has room, then to the station; a delivery loads at the station, then goes to its place; a hunt goes
    /// to the enemy's home, a named bounty to where its ship flies; a find to the hidden place. While a teaching step is open, the step says where: its rocks, or the station.</summary>
    public static class TableStops
    {
        /// <summary>False when there is no such order.</summary>
        public static bool Of(DataSet data, System.Collections.Generic.List<TableSystem> chart, in Orders o, string key, in Bearings ship, out TableStop next, out TableStop final)
        {
            next = final = default;
            if (key == MissionsFeature.Main)
            {
                var m = MissionsFeature.Current(data, o);
                if (m == null) return false;
                Main(data, chart, m, MissionsFeature.Main, o, ship, out next, out final);
                return true;
            }
            if (MissionsFeature.SideId(key) is { } mission)
            {
                var m = MissionsFeature.Side(data.Get(MainMission.Topic()), o, mission);
                if (m == null) return false;
                Main(data, chart, m, key, o, ship, out next, out final);
                return true;
            }
            if (MissionsFeature.BountyId(key) is { } id)
            {
                for (var b = 0; ship.Taken != null && b < ship.Taken.Count; b++)
                {
                    var wanted = ship.Taken[b];
                    if (wanted.Id != id) continue;
                    next = final = new TableStop { System = wanted.System, Kind = TableKind.Foe, Name = wanted.Name, Words = "Destroy", At = wanted.At, Model = wanted.Model };
                    return true;
                }
                return false;
            }
            if (key == null || key.Length < 2 || !int.TryParse(key.Substring(1), out var i) || i < 0 || i >= o.Active.Count) return false;
            Contract(data, chart, o, key, o.Active[i], ship, out next, out final);
            return true;
        }

        static void Main(DataSet data, System.Collections.Generic.List<TableSystem> chart, MainMission m, string key, in Orders o, in Bearings ship, out TableStop next, out TableStop final)
        {
            var progress = MissionsFeature.ProgressOf(o, m);
            var left = Math.Max(0, m.N - progress);
            if (m.Counts)
            {
                next = final = m.Kind == MainMission.Sell ? new TableStop { System = m.PlaceSystem, Kind = TableKind.Station, Name = m.Station, Words = "Sell " + Num(left) } : m.Aimed ? new TableStop { System = m.PlaceSystem, Kind = TableKind.Foe, Name = Cap(m.Quarry), Words = "Destroy", At = m.Goal.At, Foe = m.Kill, Model = m.Side && m.Lair != null ? TableChart.Find(chart, m.PlaceSystem)?.LairOf(m.Lair)?.Model : null } : m.Drives ? new TableStop { System = m.PlaceSystem, Kind = TableKind.Hidden, Name = "The " + m.Prey, Words = "Drive off " + Num(left), At = m.Goal.At } : m.Hunts ? Foe(chart, m.PlaceSystem, "Destroy " + Num(left)) : Foe(chart, m.PlaceSystem, "Get away", "Pack");
                return;
            }
            if (m.Delivers)
            {
                var place = new TableStop { System = m.Goal.SystemId, Kind = m.Loads ? TableKind.Miners : TableKind.Hidden, Name = Cap(m.Goal.Who), At = m.To(progress).At };
                if (m.Loads && progress < 1)
                {
                    next = new TableStop { System = ship.Home, Kind = TableKind.Station, Name = m.Station, Words = "Load " + m.Cargo };
                    place.Words = "Then deliver";
                    final = place;
                    return;
                }
                place.Words = m.Loads ? "Hand over" : m.Marks.Length > 0 ? "Mark " + Num(progress + 1) + " of " + Num(m.N) : "Fly here";
                next = final = place;
                return;
            }
            var station = new TableStop { System = m.StationSystem ?? ship.Home, Kind = TableKind.Station, Name = m.Station, Words = "Hand in" };
            var picked = PickedUp.Of(MissionsFeature.Current(data, o), o, key, ship.Held, data.Get(MainMission.Topic()));
            Collect(data, chart, m.Resource, m.N - picked, picked - progress, m.PlaceSystem ?? ship.Home, station, ship, m.Side ? null : MissionsFeature.OpenStep(data, o), out next, out final);   // the lessons are the main mission's
        }

        static void Contract(DataSet data, System.Collections.Generic.List<TableSystem> chart, in Orders o, string key, in Job j, in Bearings ship, out TableStop next, out TableStop final)
        {
            var t = ContractTuning.Of(data);
            if (j.Hunts)
            {
                var home = new TableStop { System = ship.Home, Kind = TableKind.Station, Name = t.From, Words = "Report" };
                if (j.Left <= 0)
                {
                    next = final = home;
                    return;
                }
                next = Foe(chart, j.FoeSystem, "Destroy " + Num(j.Left), MissionsFeature.FoeName(t, j));
                next.Foe = j.Foe;
                if (TableChart.Find(chart, j.FoeSystem)?.FoeOf(j.Foe) is { } prey) next.At = prey.At;
                home.Words = "Then report";
                final = home;
                return;
            }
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
                next = new TableStop { System = ship.Home, Kind = TableKind.Station, Name = t.From, Words = "Load " + Num(j.N) + " " + Resource.Find(data, j.Resource).Name };
                final = end;
                return;
            }
            var from = new TableStop { System = ship.Home, Kind = TableKind.Station, Name = t.From, Words = "Hand in" };
            var picked = PickedUp.Of(MissionsFeature.Current(data, o), o, key, ship.Held, data.Get(MainMission.Topic()));
            var ground = MissionsSystem.Source(t, data.Get(MainMission.Topic()), o, ship.Home, ship.Here, j.Resource)?.System ?? ship.Home;
            Collect(data, chart, j.Resource, j.N - picked, picked - j.Done, ground, from, ship, null, out next, out final);
        }

        /// <param name="lack">What is neither handed in nor in the hold for this order; <paramref name="aboard"/>: what is in the hold for it.</param>
        /// <param name="lesson">The teaching step that is open, or null.</param>
        static void Collect(DataSet data, System.Collections.Generic.List<TableSystem> chart, string resource, int lack, int aboard, string ground, TableStop station, in Bearings ship, MissionStep lesson, out TableStop next, out TableStop final)
        {
            var gather = lesson?.Check switch
            {
                MissionStep.Hold => true,
                MissionStep.Given => aboard <= 0,
                MissionStep.Event => !lesson.Dock && aboard <= 0,   // sell: something to sell first; buy and fit: at the station
                _ => lack > 0 && !(aboard > 0 && ship.Full),
            };
            if (!gather)
            {
                if (lesson is { Check: MissionStep.Event }) station.Words = "Trade here";
                next = final = station;
                return;
            }
            if (lesson is { Check: MissionStep.Hold }) lack = Math.Max(1, lesson.N - ship.Held(lesson.Resource));
            var found = Resource.Find(data, resource);
            var name = found.Name;
            if (found.Src != Resource.Asteroid)   // salvage and drops are taken from ships, not mined: the table shows where they go
            {
                station.Words = "Bring " + Num(lack) + " " + name;
                station.Gather = true;
                next = final = station;
                return;
            }
            var system = TableChart.Find(chart, ground);
            next = new TableStop { System = ground, Kind = TableKind.Rock, Name = name + " rocks", Words = "Mine " + Num(lack) + " " + name, Resource = resource, Gather = true, At = Belt(system) };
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
        static string Num(int n) => MissionsFeature.Num(n);
    }
}
