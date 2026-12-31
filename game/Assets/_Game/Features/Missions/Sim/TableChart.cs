using System.Collections.Generic;
using GD.Core.Sim;
using GD.Data;

namespace GD.Features.Missions.Sim
{
    /// <summary>A station of a system, as the holo table shows it: its name (a dock's), its model (an id under Art/Models) and where it is (cells).</summary>
    public sealed class TableStation
    {
        public string Name, Model;
        public Vec2 At;
    }

    /// <summary>One kind of enemy of a system, as the holo table shows it: its id (data/foes.json), its model and the middle of its first home (the first crew's when it has none).</summary>
    public sealed class TableFoe
    {
        public string Id, Model;
        public Vec2 At;
    }

    /// <summary>One lair of a system (data/lairs.json): its id, its boss's model and how long the boss stays away once beaten.</summary>
    public sealed class TableLair
    {
        public string Id, Model;
        public int BackSeconds;
    }

    /// <summary>A star system as the holo table needs it: its star (the middle, its two colours, or a black hole), its stations, the radius of its ore belt round the first station (0: no field) and the home
    /// of its first enemy crew (their ship's model: the class's own, or an alien's of data/crews.json; null: nobody).</summary>
    public sealed class TableSystem
    {
        public string Id, Name, StarCore, StarEdge, FoeClass;
        public bool Hole;
        public Vec2 Star, FoeAt;
        public float BeltRadius;
        public readonly List<TableStation> Stations = new List<TableStation>();
        public readonly List<TableFoe> Foes = new List<TableFoe>();   // every enemy that lives there, each once

        public readonly List<TableLair> Lairs = new List<TableLair>();

        public TableLair LairOf(string id)
        {
            foreach (var l in Lairs) if (l.Id == id) return l;
            return null;
        }

        public TableFoe FoeOf(string id)
        {
            foreach (var f in Foes) if (f.Id == id) return f;
            return null;
        }
    }

    /// <summary>The star systems of data/systems.json (with the star's look of data/sun.json and the belt of data/orefield.json), read from the files' own text: the feature that lays a system out (Sol) owns the records,
    /// and the holo table takes only what it draws from the data itself, so no feature refers to another. A system the data lacks is simply not there.</summary>
    public static class TableChart
    {
        /// <param name="files">The data's files by topic name (the baked bundle, <see cref="Bundle.Read"/>).</param>
        public static List<TableSystem> Read(IReadOnlyDictionary<string, string> files)
        {
            var suns = new Dictionary<string, (string core, string edge)>();
            foreach (var sun in Entries(files, "sun")) suns[Text(sun, "id")] = (Text(sun, "core"), Text(sun, "edge"));
            var belts = new Dictionary<string, float>();
            foreach (var field in Entries(files, "orefield"))
                if (field.Has("beltRadius") && field.Has("system")) belts[Text(field, "system")] = field["beltRadius"].AsFloat();

            var own = new Dictionary<string, string>();   // the model data/crews.json gives a foe (an alien); any other flies its class's
            foreach (var crew in Entries(files, "crews")) if (crew.Has("foe")) own[Text(crew, "foe")] = Text(crew, "model");
            var found = new List<TableSystem>();
            foreach (var s in Entries(files, "systems"))
            {
                var system = new TableSystem { Id = Text(s, "id"), Name = Text(s, "name"), Star = new Vec2(Number(s, "starX"), Number(s, "starY")), Hole = s.Has("hole") };
                system.BeltRadius = belts.TryGetValue(system.Id, out var belt) ? belt : 0f;
                system.StarCore = "#fff2cc"; system.StarEdge = "#ffb060";
                foreach (var b in Items(s, "backdrop"))
                    if (b.Has("sun") && suns.TryGetValue(Text(b, "sun"), out var look)) { system.StarCore = look.core; system.StarEdge = look.edge; break; }
                foreach (var t in Items(s, "stations"))
                    system.Stations.Add(new TableStation { Name = Text(t, "name"), Model = Text(t, "model"), At = new Vec2(Number(t, "x"), Number(t, "y")) });
                Crews(own, s, system);
                foreach (var l in Entries(files, "lairs"))
                {
                    if (Text(l, "system") != system.Id) continue;
                    var boss = l.Need("boss");
                    system.Lairs.Add(new TableLair { Id = Text(l, "id"), Model = boss.Has("model") ? Text(boss, "model") : Text(boss, "class"), BackSeconds = l.Has("backMinutes") ? (int)(Number(l, "backMinutes") * 60f) : 0 });
                }
                found.Add(system);
            }
            return found;
        }

        /// <summary>The enemy crews of a system: the first one's model and home stand for "an enemy of this system", and every kind of them (the lone ones of "encounters" too) is in <see cref="TableSystem.Foes"/>.</summary>
        static void Crews(Dictionary<string, string> own, Json s, TableSystem system)
        {
            foreach (var c in Items(s, "cast"))
            {
                if (Text(c, "kind") != "crew" || !c.Has("home") || !c.Has("class")) continue;
                var home = Text(c, "home");
                foreach (var h in Items(s, "homes"))
                    if (Text(h, "id") == home)
                    {
                        var at = new Vec2(Number(h, "x"), Number(h, "y"));
                        var model = Add(own, c, system, at);
                        if (system.FoeClass == null) { system.FoeClass = model; system.FoeAt = at; }
                        break;
                    }
            }
            foreach (var lone in Items(s, "encounters")) Add(own, lone, system, system.FoeAt);
        }

        /// <summary>Notes the kind of enemy of one entry of "cast" or "encounters" and gives its model.</summary>
        static string Add(Dictionary<string, string> own, Json entry, TableSystem system, Vec2 at)
        {
            var id = entry.Has("foe") ? Text(entry, "foe") : Text(entry, "class");
            var model = own.TryGetValue(id, out var alien) ? alien : Text(entry, "class");
            if (system.FoeOf(id) == null) system.Foes.Add(new TableFoe { Id = id, Model = model, At = at });
            return model;
        }

        /// <summary>The paint the crews that fly a model wear (data/crews.json, "#rrggbb"): the miners' ship on the table is theirs. Nulls when no crew of it has one.</summary>
        public static (string colour, string accent) CrewPaint(IReadOnlyDictionary<string, string> files, string model)
        {
            foreach (var crew in Entries(files, "crews"))
                if (crew.Has("model") && Text(crew, "model") == model && crew.Has("color") && crew.Has("accent")) return (Text(crew, "color"), Text(crew, "accent"));
            return (null, null);
        }

        public static TableSystem Find(List<TableSystem> systems, string id)
        {
            foreach (var s in systems) if (s.Id == id) return s;
            return null;
        }

        static IReadOnlyList<Json> Entries(IReadOnlyDictionary<string, string> files, string topic) =>
            files.TryGetValue(topic, out var text) ? Json.Parse(text).Items : System.Array.Empty<Json>();

        static IReadOnlyList<Json> Items(Json entry, string name) => entry.Has(name) ? entry[name].Items : System.Array.Empty<Json>();
        static string Text(Json entry, string name) => entry.Need(name).AsString();
        static float Number(Json entry, string name) => entry.Need(name).AsFloat();
    }
}
