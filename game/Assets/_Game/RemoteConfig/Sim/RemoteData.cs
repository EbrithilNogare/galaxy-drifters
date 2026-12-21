using System;
using System.Collections.Generic;
using System.Globalization;
using GD.Data;

namespace GD.RemoteConfig.Sim
{
    /// <summary>What the server's GET /config answers (server/src/config.ts): <see cref="Version"/> the content hash of data/, <see cref="Release"/> the Worker's own version (0.1.N),
    /// <see cref="Files"/> topic name → the text of that topic's file, the form of the game's own bake (<see cref="Bundle"/>). The last good copy kept on the device has the same form
    /// and holds only the topics that differ from the bundled data.</summary>
    public sealed class ServerConfig
    {
        public string Version { get; }
        public string Release { get; }
        public IReadOnlyDictionary<string, string> Files { get; }

        public ServerConfig(string version, string release, IReadOnlyDictionary<string, string> files) { Version = version; Release = release; Files = files; }
    }

    /// <summary>The rules for numbers that come from the server instead of the build (docs/architecture.md → Data → Remote balance config), engine-free so dotnet tests them.
    /// The server may change values, never the shape: an id added or removed (or moved), a topic or field the game does not know, a value of the wrong type refuses the whole
    /// copy. A copy whose release is older than the build's is ignored (a new build always wins over an old server).</summary>
    public static partial class RemoteData
    {
        /// <summary>The most bytes of an answer or stored copy the game reads (data/ is about 50 KB).</summary>
        public const int MaxBytes = 256 * 1024;

        /// <summary>The config text → <see cref="ServerConfig"/>; throws <see cref="DataException"/> when it is not one.</summary>
        public static ServerConfig Parse(string text)
        {
            try
            {
                var tree = Json.Parse(text ?? "", maxLength: MaxBytes);
                tree.Expect(JsonKind.Object);
                var data = tree.Need("data");
                data.Expect(JsonKind.Object);
                var files = new Dictionary<string, string>();
                foreach (var topic in data.Keys) files[topic] = data[topic].AsString();
                return new ServerConfig(tree.Need("version").AsString(), tree.Need("release").AsString(), files);
            }
            catch (JsonException e) { throw new DataException(new[] { "the remote config is not a config: " + e.Message }); }
            catch (ArgumentException e) { throw new DataException(new[] { "the remote config is not a config: " + e.Message }); }
        }

        /// <summary>The config as text (the copy kept on the device); topics in name order.</summary>
        public static string Write(ServerConfig config)
        {
            var names = new List<string>(config.Files.Keys);
            names.Sort(StringComparer.Ordinal);
            var data = Json.Obj();
            foreach (var name in names) data.Add(name, Json.Of(config.Files[name]));
            return Json.Obj().Add("version", Json.Of(config.Version)).Add("release", Json.Of(config.Release)).Add("data", data).ToString();
        }

        /// <summary>"0.1.210" → 0, 1, 210; null when it is not two to four whole numbers joined by dots (a build of the editor says "dev").</summary>
        public static int[] ParseRelease(string release)
        {
            var parts = (release ?? "").Split('.');
            if (parts.Length < 2 || parts.Length > 4) return null;
            var numbers = new int[parts.Length];
            for (int i = 0; i < parts.Length; i++)
                if (parts[i].Length == 0 || parts[i].Length > 6 || !int.TryParse(parts[i], NumberStyles.None, CultureInfo.InvariantCulture, out numbers[i])) return null;
            return numbers;
        }

        /// <summary>True when a config of release <paramref name="remote"/> may be used by the build <paramref name="build"/>: both are releases and the config is not older.
        /// A build that is not a release ("dev") takes none, so the editor and the tests never see a server's numbers.</summary>
        public static bool NotOlder(string remote, string build)
        {
            var r = ParseRelease(remote);
            var b = ParseRelease(build);
            if (r == null || b == null) return false;
            for (int i = 0; i < Math.Max(r.Length, b.Length); i++)
            {
                int x = i < r.Length ? r[i] : 0, y = i < b.Length ? b[i] : 0;
                if (x != y) return x > y;
            }
            return true;
        }

        /// <summary>The bundled files with the remote ones over them: the whole set to load. Throws <see cref="DataException"/> listing every reason the remote files are refused.
        /// <paramref name="fixedTopics"/> keep the bundled text whatever the server says (the server's own address must never come from the server).</summary>
        public static Dictionary<string, string> Merge(IReadOnlyDictionary<string, string> bundled, IReadOnlyDictionary<string, string> remote, IReadOnlyList<Topic> known, ICollection<string> fixedTopics)
        {
            var merged = new Dictionary<string, string>(bundled);
            foreach (var pair in remote)
                if (!fixedTopics.Contains(pair.Key)) merged[pair.Key] = pair.Value;
            var problems = DataSet.Check(merged, known);   // unknown topic, unknown field, wrong type, a link to nothing
            if (problems.Count == 0)
            {
                var before = DataSet.Load(bundled, known);
                var after = DataSet.Load(merged, known);
                foreach (var topic in known) CompareIds(topic.Name, before.Ids(topic.Name), after.Ids(topic.Name), problems);
            }
            if (problems.Count > 0) throw new DataException(problems);
            return merged;
        }

        static void CompareIds(string topic, IReadOnlyList<string> was, IReadOnlyList<string> now, List<string> problems)
        {
            var had = new HashSet<string>(was);
            var has = new HashSet<string>(now);
            var added = new List<string>();
            var removed = new List<string>();
            foreach (var id in now) if (!had.Contains(id)) added.Add(id);
            foreach (var id in was) if (!has.Contains(id)) removed.Add(id);
            if (added.Count > 0) problems.Add($"{topic}.json: the config adds ids ({string.Join(", ", added)}): only values may change");
            if (removed.Count > 0) problems.Add($"{topic}.json: the config removes ids ({string.Join(", ", removed)}): only values may change");
            if (added.Count == 0 && removed.Count == 0 && !SameOrder(was, now)) problems.Add($"{topic}.json: the config moves entries: only values may change");
        }

        static bool SameOrder(IReadOnlyList<string> a, IReadOnlyList<string> b)
        {
            for (int i = 0; i < a.Count; i++) if (a[i] != b[i]) return false;
            return true;
        }
    }
}
