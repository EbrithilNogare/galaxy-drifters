using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using GD.Core.Sim;
using GD.Data;
using GD.Features.Achievements.Sim;
using NUnit.Framework;

namespace GD.App.Sim.Tests
{
    /// <summary>Every number of every topic of the real data/ has a range (docs/architecture.md → Data): a hand edit or a value from the server
    /// (RemoteConfig reuses these loaders) is refused at load, naming topic, id and field, instead of breaking the game. For each number the test
    /// loads a copy with that one value set to -1, then to 1e10 (a whole number's own limit, 2147483647, when 1e10 is refused only as not a whole
    /// number), and to NaN and Infinity as text. A field is named here as "topic.path": entry numbers dropped, array places as [].</summary>
    public class DataLimitsTests
    {
        /// <summary>Fields where -1 is a meaning of the data, not a mistake: refused only far below (-1e10) and above a maximum. One reason each.</summary>
        static readonly Dictionary<string, string> MinusOneIsValid = new Dictionary<string, string>
        {
            ["light.paint.from[]"] = "a direction: right, up, north",
            ["light.paint.rimFrom[]"] = "a direction: right, up, north",
            ["light.paint.stage.from[]"] = "a direction: right, up, north",
            ["light.paint.stage.rimFrom[]"] = "a direction: right, up, north",
            ["light.paint.planets[].axis[]"] = "a direction in the model",
            ["light.paint.planets[].capAt"] = "along the axis: -1 is one pole, 1 the other",
            ["light.paint.stage.rooms[].tubes.across[]"] = "a place in the room: negative is left of its middle",
            ["light.paint.stage.rooms[].tubes.from"] = "a place in the room: negative is before its middle",
            ["heights.rock"] = "a height may be below the plane (-50 to 50 cells)",
            ["heights.wreck"] = "a height may be below the plane (-50 to 50 cells)",
            ["heights.station"] = "a height may be below the plane (-50 to 50 cells)",
            ["heights.dust"] = "the background lies below the plane (-100 to 0 cells)",
            ["light.exposure"] = "a grade in -3 to 3 stops",
            ["skills.at[]"] = "a cell of the honeycomb, -10 to 10 on both axes",
            ["skills.step"] = "minus is less: -50 to 50 percent",
            ["light.contrast"] = "a grade in -100 to 100",
            ["light.saturation"] = "a grade in -100 to 100",
            ["icefields.x"] = "a place on the play plane: negative is left of or above the start",
            ["icefields.y"] = "a place on the play plane: negative is left of or above the start",
            ["books.places[].x"] = "a place on the play plane: negative is left of or above the start",
            ["books.places[].y"] = "a place on the play plane: negative is left of or above the start",
            ["webs.x"] = "a place on the play plane, as in lairs", ["webs.y"] = "a place on the play plane, as in lairs",
            ["hush.stars[].x"] = "a place on the play plane, as in lairs", ["hush.stars[].y"] = "a place on the play plane, as in lairs",
            ["hush.stars[].turn"] = "a turn to either side, -40 to 40 degrees",
            ["lairs.x"] = "a place on the play plane: negative is left of or above the start",
            ["lairs.y"] = "a place on the play plane: negative is left of or above the start",
            ["rocks.x"] = "a place on the play plane: negative is left of or above the start",
            ["rocks.y"] = "a place on the play plane: negative is left of or above the start",
            ["starmap.hex[]"] = "axial hexagon numbers [q, r] run negative to the left and up from [0, 0]",
            ["systems.startX"] = "a place on the play plane: negative is left of or above the start",
            ["systems.startY"] = "a place on the play plane: negative is left of or above the start",
            ["systems.starX"] = "a place on the play plane: negative is left of or above the start",
            ["systems.starY"] = "a place on the play plane: negative is left of or above the start",
            ["systems.homes[].x"] = "a place on the play plane: negative is left of or above the start",
            ["systems.homes[].y"] = "a place on the play plane: negative is left of or above the start",
            ["missions.to.x"] = "a place on the play plane: negative is left of or above the start",
            ["missions.to.y"] = "a place on the play plane: negative is left of or above the start",
            ["missions.trail[][]"] = "a place on the play plane: negative is left of or above the start",
            ["systems.backdrop[].x"] = "a place on the play plane: negative is left of or above the start",
            ["systems.backdrop[].y"] = "a place on the play plane: negative is left of or above the start",
            ["systems.stations[].x"] = "a place on the play plane: negative is left of or above the start",
            ["systems.stations[].y"] = "a place on the play plane: negative is left of or above the start",
            ["systems.landmarks[].x"] = "a place on the play plane: negative is left of or above the start",
            ["systems.landmarks[].y"] = "a place on the play plane: negative is left of or above the start",
            ["intro.camera.from[]"] = "a place on the stage of a shot: negative is left of, below or before its middle",
            ["intro.camera.to[]"] = "a place on the stage of a shot: negative is left of, below or before its middle",
            ["intro.camera.lookFrom[]"] = "a place on the stage of a shot: negative is left of, below or before its middle",
            ["intro.camera.lookTo[]"] = "a place on the stage of a shot: negative is left of, below or before its middle",
            ["intro.lights[].at[]"] = "a place on the stage of a shot: negative is left of, below or before its middle",
            ["intro.things[].at[]"] = "a place on the stage of a shot: negative is left of, below or before its middle",
            ["intro.things[].to[]"] = "a place on the stage of a shot: negative is left of, below or before its middle",
            ["intro.beams[].to[]"] = "a place on the stage of a shot: negative is left of, below or before its middle",
            ["intro.blasts[].at[]"] = "a place on the stage of a shot: negative is left of, below or before its middle",
        };

        sealed class Leaf
        {
            public Topic Topic;
            public JsonNode Root;
            public int Entry;
            public string Id;
            public object[] Path;      // string = member, int = array place
            public string Field;       // the first member under the entry: the problem must name it
            public string Key;         // topic.path, as in MinusOneIsValid
        }

        static IEnumerable<Leaf> Leaves()
        {
            var files = AppSimTests.RepoFiles();
            foreach (var topic in FeatureList.Topics())
            {
                var root = JsonNode.Parse(files[topic.Name]);
                var entries = root.AsArray();
                for (int i = 0; i < entries.Count; i++)
                {
                    var id = entries[i]["id"] is JsonValue v && v.GetValueKind() == System.Text.Json.JsonValueKind.String ? v.GetValue<string>() : null;
                    foreach (var path in Walk(entries[i], new List<object>()))
                    {
                        var key = topic.Name + "." + string.Join(".", path.Select(p => p is int ? "[]" : (string)p)).Replace(".[]", "[]");
                        yield return new Leaf { Topic = topic, Root = root, Entry = i, Id = id, Path = path.ToArray(), Field = (string)path[0], Key = key };
                    }
                }
            }
        }

        static IEnumerable<List<object>> Walk(JsonNode node, List<object> path)
        {
            if (node is JsonObject obj)
            {
                foreach (var pair in obj)
                    foreach (var p in Walk(pair.Value, new List<object>(path) { pair.Key })) yield return p;
            }
            else if (node is JsonArray arr)
            {
                for (int i = 0; i < arr.Count; i++)
                    foreach (var p in Walk(arr[i], new List<object>(path) { i })) yield return p;
            }
            else if (node is JsonValue v && v.GetValueKind() == System.Text.Json.JsonValueKind.Number) yield return path;
        }

        /// <summary>The topic's file with the number at <paramref name="leaf"/> set to <paramref name="number"/> (JSON text).</summary>
        static string With(Leaf leaf, string number)
        {
            var copy = leaf.Root.DeepClone();
            JsonNode at = copy.AsArray()[leaf.Entry];
            for (int i = 0; i < leaf.Path.Length - 1; i++) at = leaf.Path[i] is int n ? at.AsArray()[n] : at[(string)leaf.Path[i]];
            const string marker = "987654321.5";
            if (leaf.Path[^1] is int last) at.AsArray()[last] = JsonValue.Create(987654321.5);
            else at.AsObject()[(string)leaf.Path[^1]] = JsonValue.Create(987654321.5);
            return copy.ToJsonString().Replace(marker, number);
        }

        static string Original(Leaf leaf)
        {
            JsonNode at = leaf.Root.AsArray()[leaf.Entry];
            foreach (var p in leaf.Path) at = p is int n ? at.AsArray()[n] : at[(string)p];
            return at.ToJsonString();
        }

        /// <summary>The problems the loader reports with this one change that it did not report before (empty: it loaded the change).</summary>
        static List<string> Refusals(Leaf leaf, string number, HashSet<string> before)
        {
            var files = new Dictionary<string, string> { [leaf.Topic.Name] = With(leaf, number) };
            try { DataSet.Load(files, new[] { leaf.Topic }); return new List<string>(); }
            catch (DataException e) { return e.Problems.Where(p => !before.Contains(p)).ToList(); }
        }

        static bool Names(Leaf leaf, string problem) =>
            problem.StartsWith($"{leaf.Topic.Name}.json: [{leaf.Entry}].", StringComparison.Ordinal)
            && (leaf.Id == null || problem.Contains($"(entry \"{leaf.Id}\")"));

        [Test]
        public void EveryNumberOfTheRealDataHasARange()
        {
            var files = AppSimTests.RepoFiles();
            var before = new Dictionary<string, HashSet<string>>();
            foreach (var topic in FeatureList.Topics())
                before[topic.Name] = new HashSet<string>(DataSet.Check(new Dictionary<string, string> { [topic.Name] = files[topic.Name] }, new[] { topic }));

            var failures = new SortedDictionary<string, List<string>>();   // field → what was accepted or badly named
            var minusOneAccepted = new HashSet<string>();
            int numbers = 0;
            foreach (var leaf in Leaves())
            {
                numbers++;
                var known = before[leaf.Topic.Name];
                var allowed = MinusOneIsValid.ContainsKey(leaf.Key);
                var low = allowed ? Refusals(leaf, "-10000000000", known) : Refusals(leaf, "-1", known);
                if (allowed)
                {
                    if (Original(leaf) == "-1" || Refusals(leaf, "-1", known).Count == 0) minusOneAccepted.Add(leaf.Key);
                    if (low.Count == 0) Fail(failures, leaf, "-1e10 is accepted (no lower limit)");
                    else if (!low.Any(p => Names(leaf, p))) Fail(failures, leaf, "-1e10 is refused without naming entry, id and field: " + low[0]);
                }
                else if (low.Count == 0) Fail(failures, leaf, "-1 is accepted");
                else if (!low.Any(p => Names(leaf, p))) Fail(failures, leaf, "-1 is refused without naming entry, id and field: " + low[0]);

                var high = Refusals(leaf, "10000000000", known);
                if (high.Any(p => p.Contains("is not a whole number from"))) high = Refusals(leaf, "2147483647", known);   // a whole number: its own top
                if (high.Count == 0) Fail(failures, leaf, "1e10 is accepted (no upper limit)");
                else if (!high.Any(p => Names(leaf, p))) Fail(failures, leaf, "1e10 is refused without naming entry, id and field: " + high[0]);

                foreach (var text in new[] { "NaN", "Infinity", "-Infinity", "1e999" })
                    if (Refusals(leaf, text, known).Count == 0) Fail(failures, leaf, text + " is accepted");
            }

            foreach (var key in MinusOneIsValid.Keys)
                if (!minusOneAccepted.Contains(key)) failures[key] = new List<string> { "is in MinusOneIsValid but -1 is refused (or the field does not exist): delete the line" };
            Assert.That(numbers, Is.GreaterThan(500), "the walk found the numbers of data/");
            if (failures.Count > 0)
                Assert.Fail($"{failures.Count} fields without a proper range:\n" + string.Join("\n", failures.Select(f => $"{f.Key}  ({f.Value.Count}x)  {string.Join(" | ", f.Value.Distinct())}")));
        }

        static void Fail(SortedDictionary<string, List<string>> failures, Leaf leaf, string what)
        {
            if (!failures.TryGetValue(leaf.Key, out var list)) failures[leaf.Key] = list = new List<string>();
            list.Add(what);
        }

        /// <summary>An id a save refuses would stop the game from saving the moment it is earned.</summary>
        [Test]
        public void EveryAchievementCounterPaintAndMissionOfTheDataCanBeSaved()
        {
            var data = AppSimTests.RepoData();
            var save = new SaveData { Paints = data.Get(GD.Features.Paints.Sim.Paint.Topic()).Select(p => p.Id).ToList() };
            save.Missions.Done = data.Get(GD.Features.Missions.Sim.MainMission.Topic()).Select(m => m.Id).ToList();
            save.Achievements.Got.AddRange(data.Get(Achievement.Topic()).Select(a => a.Id).Concat(data.Get(AchievementKind.Topic()).Select(k => AchievementsFeature.All(k.Id))));
            save.Achievements.Counts.AddRange(data.Get(Counter.Topic()).Select(c => new SavedCount(c.Id, 1)));
            Assert.DoesNotThrow(() => Save.Write(save, GameSave.Rules(data)));
        }
    }
}
