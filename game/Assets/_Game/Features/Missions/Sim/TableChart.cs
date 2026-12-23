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

    /// <summary>A star system as the holo table needs it: its star (the middle, its two colours, or a black hole), its stations, the radius of its ore belt round the first station (0: no field) and the home
    /// of its first enemy crew (their ship's model: the class's own, or an alien's of data/crews.json; null: nobody).</summary>
    public sealed class TableSystem
    {
        public string Id, Name, StarCore, StarEdge, FoeClass;
        public bool Hole;
        public Vec2 Star, FoeAt;
        public float BeltRadius;
        public readonly List<TableStation> Stations = new List<TableStation>();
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
                Foe(files, s, system);
                found.Add(system);
            }
            return found;
        }

        static void Foe(IReadOnlyDictionary<string, string> files, Json s, TableSystem system)
        {
            foreach (var c in Items(s, "cast"))
            {
                if (Text(c, "kind") != "crew" || !c.Has("home") || !c.Has("class")) continue;
                var home = Text(c, "home");
                foreach (var h in Items(s, "homes"))
                    if (Text(h, "id") == home) { system.FoeClass = c.Has("foe") && OwnModel(files, Text(c, "foe")) is { } own ? own : Text(c, "class"); system.FoeAt = new Vec2(Number(h, "x"), Number(h, "y")); return; }
            }
        }

        /// <summary>The model data/crews.json gives that foe (an alien), or null: it flies its class's.</summary>
        static string OwnModel(IReadOnlyDictionary<string, string> files, string foe)
        {
            foreach (var crew in Entries(files, "crews")) if (crew.Has("foe") && Text(crew, "foe") == foe) return Text(crew, "model");
            return null;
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
