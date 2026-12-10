using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace GD.Data
{
    /// <summary>All game data, loaded and checked: the one parse path (docs/architecture.md → Data). The caller fills a map
    /// of topic name → JSON text (the dotnet runner from data/, Unity from the baked gd-data.json); nothing here reads files.</summary>
    public sealed class DataSet
    {
        readonly Dictionary<string, IReadOnlyList<IEntry>> topics;

        DataSet(Dictionary<string, IReadOnlyList<IEntry>> topics) { this.topics = topics; }

        /// <summary>The entries of a topic, in file order.</summary>
        public IReadOnlyList<T> Get<T>(Topic<T> topic) where T : IEntry
        {
            var list = new List<T>();
            foreach (var e in topics[topic.Name]) list.Add((T)e);
            return list;
        }

        /// <summary>Loads and checks every topic; throws <see cref="DataException"/> listing every problem found.</summary>
        public static DataSet Load(IReadOnlyDictionary<string, string> files, IReadOnlyList<Topic> known)
        {
            var problems = new List<string>();
            var set = Read(files, known, problems);
            if (problems.Count > 0) throw new DataException(problems);
            return set;
        }

        /// <summary>Every problem of the data, one line each; empty when it is fine.</summary>
        public static List<string> Check(IReadOnlyDictionary<string, string> files, IReadOnlyList<Topic> known)
        {
            var problems = new List<string>();
            Read(files, known, problems);
            return problems;
        }

        static DataSet Read(IReadOnlyDictionary<string, string> files, IReadOnlyList<Topic> known, List<string> problems)
        {
            var settings = new JsonSerializerSettings
            {
                MissingMemberHandling = MissingMemberHandling.Error,   // a misspelt field is an error, not silently ignored
                TypeNameHandling = TypeNameHandling.None,
                MetadataPropertyHandling = MetadataPropertyHandling.Ignore,
                DateParseHandling = DateParseHandling.None,
                CheckAdditionalContent = true,
            };
            var names = new HashSet<string>();
            foreach (var t in known) names.Add(t.Name);
            foreach (var name in files.Keys)
                if (!names.Contains(name)) problems.Add($"{name}.json: no topic of that name (add it to its feature's Topics(), listed in App/Sim/FeatureList.cs, or delete the file)");

            var topics = new Dictionary<string, IReadOnlyList<IEntry>>();
            foreach (var topic in known)
            {
                if (!files.TryGetValue(topic.Name, out var json)) { problems.Add($"{topic.Name}.json is missing"); continue; }
                try { topics[topic.Name] = topic.Parse(json, settings); }
                catch (JsonException e) { problems.Add($"{topic.Name}.json: {e.Message}"); continue; }
                CheckIds(topic.Name, topics[topic.Name], problems);
            }
            foreach (var pair in topics)
                foreach (var entry in pair.Value)
                    if (entry is ILinks links) CheckLinks(pair.Key, entry, links, topics, problems);
            return new DataSet(topics);
        }

        static void CheckLinks(string from, IEntry entry, ILinks links, Dictionary<string, IReadOnlyList<IEntry>> topics, List<string> problems)
        {
            try
            {
                foreach (var (topic, id) in links.Links())
                    if (!topics.TryGetValue(topic, out var list) || !HasId(list, id))
                        problems.Add($"{from}.json: {entry.Id} points to {topic} \"{id}\", which does not exist");
            }
            catch (Exception e) when (e is NullReferenceException || e is ArgumentNullException) { problems.Add($"{from}.json: {entry.Id} lacks a field its links need"); }
        }

        static void CheckIds(string topic, IReadOnlyList<IEntry> entries, List<string> problems)
        {
            var seen = new HashSet<string>();
            for (int i = 0; i < entries.Count; i++)
            {
                var id = entries[i]?.Id;
                if (string.IsNullOrEmpty(id)) problems.Add($"{topic}.json: entry {i} has no id");
                else if (!seen.Add(id)) problems.Add($"{topic}.json: two entries have the id \"{id}\"");
            }
        }

        static bool HasId(IReadOnlyList<IEntry> list, string id)
        {
            foreach (var e in list) if (e != null && e.Id == id) return true;
            return false;
        }
    }

    /// <summary>The data has problems; <see cref="Problems"/> lists every one.</summary>
    public sealed class DataException : Exception
    {
        public IReadOnlyList<string> Problems { get; }

        public DataException(IReadOnlyList<string> problems) : base("game data has problems:\n- " + string.Join("\n- ", problems))
        {
            Problems = problems;
        }
    }
}
