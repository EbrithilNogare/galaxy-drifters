using System;
using System.Collections.Generic;
using System.Text;
using GD.Core.Sim;
using GD.Data;

namespace GD.Features.Missions.Sim
{
    /// <summary>A thing on the holo table: what it is, its name, the model that stands for it (null: a mark drawn in code), where it is in the system (cells) and on the disc (<see cref="Disc"/>, shares of the radius,
    /// x east, y north) and the orders that go there (their keys, the main one first).</summary>
    public sealed class TableThing
    {
        public TableKind Kind;
        public string Name, Model, Resource, Colour, Accent;   // Colour, Accent: a rock's ore, a miners' paint ("#rrggbb")
        public Vec2 At, Disc;
        public readonly List<string> Orders = new List<string>(2);
    }

    /// <summary>What the holo table shows: a star system with its star and the things on its disc. <see cref="Next"/>, <see cref="Final"/> and <see cref="Player"/> are places in <see cref="Things"/> (-1: not there).</summary>
    public sealed class TableScene
    {
        public string System, SystemName, StarCore, StarEdge, Chosen, NextWords, FinalWords;
        public bool Hole, Here, Charted;   // Here: the player is in the system; Charted: the data has it
        public string Missing;             // the station of the next step when the system has none of that name
        public int Next = -1, Final = -1, Player = -1;
        public readonly List<TableThing> Things = new List<TableThing>();

        /// <summary>What makes two scenes another hologram (not where the player stands): the screen builds the hologram again when it changes.</summary>
        public string Shape()
        {
            var s = new StringBuilder().Append(System).Append('|').Append(Chosen).Append('|').Append(Next).Append('|').Append(Final).Append('|').Append(Missing);
            foreach (var t in Things) if (t.Kind != TableKind.Player) s.Append('|').Append((int)t.Kind).Append(t.Name).Append(t.Model);
            return s.ToString();
        }
    }

    /// <summary>Reads the orders into a <see cref="TableScene"/>: the system of the chosen order's open step, its stations, the places the chosen order goes and those of the other taken orders (at most
    /// <see cref="HoloTuning.Things"/> things) and the player while in it. With no order: the system the player is in.</summary>
    public static class TablePlan
    {
        /// <param name="home">The system Earth Station is in (<c>StartKit.SystemId</c>).</param>
        /// <param name="playerSystem">The system the player is in (null: taken as <paramref name="home"/>).</param>
        public static TableScene Build(DataSet data, List<TableSystem> chart, in Orders o, string chosen, string home, string playerSystem, Vec2? playerAt, Func<string, int> held, bool full = false, IReadOnlyList<Bounty> taken = null)
        {
            var t = HoloTuning.Of(data);
            playerSystem = playerSystem ?? home;
            var ship = new Bearings(home, playerSystem, held, full, taken);
            var has = chosen != null && TableStops.Of(data, chart, o, chosen, ship, out var next, out var final);
            TableStop n = default, f = default;
            if (has) TableStops.Of(data, chart, o, chosen, ship, out n, out f);
            var id = has ? n.System : playerSystem;
            var system = TableChart.Find(chart, id);
            var scene = new TableScene { System = id, SystemName = system?.Name ?? id, Chosen = has ? chosen : null, Charted = system != null, Here = id == playerSystem };
            if (system == null) return scene;
            scene.Hole = system.Hole; scene.StarCore = system.StarCore; scene.StarEdge = system.StarEdge;
            var stations = new List<TableThing>();
            foreach (var s in system.Stations) stations.Add(new TableThing { Kind = TableKind.Station, Name = s.Name, Model = s.Model, At = s.At });

            TableThing Station(string name) => stations.Find(x => x.Name == name);
            TableThing Place(in TableStop stop, TableSystem s)
            {
                if (stop.Kind == TableKind.Station) return Station(stop.Name);
                foreach (var x in scene.Things) if (x.Kind == stop.Kind && x.Name == stop.Name) return x;
                return Thing(data, t, stop, s);
            }
            void Add(TableThing thing, string key)
            {
                if (!scene.Things.Contains(thing)) scene.Things.Add(thing);
                if (!thing.Orders.Contains(key)) thing.Orders.Add(key);
            }

            if (has)
            {
                var first = Place(n, system);
                if (first != null)
                {
                    Add(first, chosen);
                    scene.Next = scene.Things.IndexOf(first); scene.NextWords = n.Words;
                }
                else if (n.Kind == TableKind.Station) scene.Missing = n.Name;
                if (f.System == id && (f.Kind != n.Kind || f.Name != n.Name) && Place(f, system) is { } last)
                {
                    Add(last, chosen);
                    scene.Final = scene.Things.IndexOf(last); scene.FinalWords = f.Words;
                }
            }
            if (scene.Here && playerAt.HasValue)
            {
                scene.Player = scene.Things.Count;
                scene.Things.Add(new TableThing { Kind = TableKind.Player, Name = "You", At = playerAt.Value });
            }
            foreach (var s in stations)
                if (!scene.Things.Contains(s) && scene.Things.Count < t.Things) scene.Things.Add(s);

            // where the other taken orders go
            var keys = new List<string>();
            if (MissionsFeature.Current(data, o) != null) keys.Add(MissionsFeature.Main);
            var story = data.Get(MainMission.Topic());
            for (var i = 0; i < story.Count; i++) if (MissionsFeature.IsOpen(story, o, i)) keys.Add(MissionsFeature.SideKey(story[i].Id));
            for (var i = 0; i < o.Active.Count; i++) keys.Add(MissionsFeature.Contract(i));
            for (var i = 0; taken != null && i < taken.Count; i++) keys.Add(MissionsFeature.BountyKey(taken[i].Id));
            foreach (var key in keys)
            {
                if (key == chosen || !TableStops.Of(data, chart, o, key, ship, out var a, out var b)) continue;
                for (var k = 0; k < 2; k++)
                {
                    var stop = k == 0 ? a : b;
                    if (stop.System != id || Place(stop, system) is not { } thing) continue;
                    if (!scene.Things.Contains(thing) && scene.Things.Count >= t.Things) continue;
                    Add(thing, key);
                }
            }
            foreach (var thing in scene.Things) thing.Orders.Sort((x, y) => string.CompareOrdinal(x == MissionsFeature.Main ? "" : x, y == MissionsFeature.Main ? "" : y));
            TableLayout.Place(scene.Things, system.Star, t);
            return scene;
        }

        /// <summary>The thing of a stop that is no station; null for an enemy of a system that has none.</summary>
        static TableThing Thing(DataSet data, HoloTuning t, in TableStop stop, TableSystem s)
        {
            if (stop.Kind == TableKind.Foe && stop.Model == null && s?.FoeClass == null) return null;
            var model = stop.Model != null ? stop.Model : stop.Kind == TableKind.Miners ? t.Miner : stop.Kind == TableKind.Foe ? s.FoeOf(stop.Foe)?.Model ?? s.FoeClass : stop.Kind == TableKind.Rock ? "ore_" + Look(data, stop.Resource) + "_" + t.OreCells : null;
            var ore = stop.Kind == TableKind.Rock ? Resource.Find(data, stop.Resource).Color : null;
            return new TableThing { Kind = stop.Kind, Name = stop.Name, Model = model, At = stop.At, Resource = stop.Resource, Colour = ore };
        }

        /// <summary>What stands for an order in its small picture: the ore's rock of a collect order, else where the order ends (the miners, the enemy, the station); of a side find a ship of its story's people (<see cref="MainMission.Model"/>). Null when nothing has a model (a hidden place): its icon shows then.</summary>
        public static TableThing Sign(DataSet data, List<TableSystem> chart, in Orders o, string key, string home, IReadOnlyList<Bounty> taken = null)
        {
            if (MissionsFeature.SideId(key) is { } id && MissionsFeature.Side(data.Get(MainMission.Topic()), o, id) is { Model: not null } find) return new TableThing { Kind = TableKind.Foe, Name = find.Goal.Who, Model = find.Model };   // on the table its place stays a place
            if (!TableStops.Of(data, chart, o, key, new Bearings(home, null, _ => 0, false, taken), out var next, out var final)) return null;
            var stop = next.Kind == TableKind.Rock || next.Kind == TableKind.Foe ? next : final;
            var system = TableChart.Find(chart, stop.System);
            if (stop.Kind != TableKind.Station) return Thing(data, HoloTuning.Of(data), stop, system) is { Model: not null } thing ? thing : null;
            foreach (var s in system?.Stations ?? new List<TableStation>()) if (s.Name == stop.Name) return new TableThing { Kind = TableKind.Station, Name = s.Name, Model = s.Model, At = s.At };
            return null;
        }

        static string Look(DataSet data, string resource) => Resource.Find(data, resource).Look ?? "boulder";
    }
}
