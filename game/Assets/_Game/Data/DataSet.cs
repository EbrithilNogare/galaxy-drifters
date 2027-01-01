using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace GD.Data
{
    /// <summary>All game data, loaded and checked: the one parse path (docs/architecture.md → Data). The caller fills a map
    /// of topic name → JSON text (the dotnet runner from data/, Unity from the baked gd-data.json); nothing here reads files.</summary>
    public sealed class DataSet
    {
        readonly Dictionary<string, IReadOnlyList<IEntry>> topics;
        /// <summary>The typed list of each topic asked for, made once (concurrent: tests share one set).</summary>
        readonly ConcurrentDictionary<string, object> typed = new ConcurrentDictionary<string, object>();

        DataSet(Dictionary<string, IReadOnlyList<IEntry>> topics) { this.topics = topics; }

        /// <summary>The entries of a topic, in file order: the same read-only list on every call, so asking copies nothing.</summary>
        public IReadOnlyList<T> Get<T>(Topic<T> topic) where T : IEntry
        {
            if (typed.TryGetValue(topic.Name, out var kept) && kept is IReadOnlyList<T> same) return same;
            var entries = topics[topic.Name];
            var list = new T[entries.Count];
            for (int i = 0; i < list.Length; i++) list[i] = (T)entries[i];
            return (IReadOnlyList<T>)typed.GetOrAdd(topic.Name, new ReadOnlyCollection<T>(list));
        }

        /// <summary>The ids of a topic's entries, in file order (<see cref="RemoteData"/> compares them).</summary>
        public IReadOnlyList<string> Ids(string topic)
        {
            var ids = new List<string>();
            foreach (var e in topics[topic]) ids.Add(e.Id);
            return ids;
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
            var names = new HashSet<string>();
            foreach (var t in known) names.Add(t.Name);
            foreach (var name in files.Keys)
                if (!names.Contains(name)) problems.Add($"{name}.json: no topic of that name (add it to its feature's Topics(), listed in App/Sim/FeatureList.cs, or delete the file)");

            var topics = new Dictionary<string, IReadOnlyList<IEntry>>();
            foreach (var topic in known)
            {
                if (!files.TryGetValue(topic.Name, out var json)) { problems.Add($"{topic.Name}.json is missing"); continue; }
                try { topics[topic.Name] = topic.Parse(Json.Parse(json)); }
                catch (JsonException e) { problems.Add($"{topic.Name}.json: {e.Message}"); continue; }
                CheckIds(topic.Name, topics[topic.Name], problems);
            }
            foreach (var pair in topics)
                foreach (var entry in pair.Value)
                    if (entry is ILinks links) CheckLinks(pair.Key, entry, links, topics, problems);
            FillQuotes(files, topics, problems);
            return new DataSet(topics);
        }

        /// <summary>Gives the entries that quote other topics what they quote (<see cref="IQuotes"/>); a file is parsed for it only when it is quoted.</summary>
        static void FillQuotes(IReadOnlyDictionary<string, string> files, Dictionary<string, IReadOnlyList<IEntry>> topics, List<string> problems)
        {
            var read = new Dictionary<string, Json>();
            var quotes = new Quotes(name => read.TryGetValue(name, out var json) ? json : read[name] = files.TryGetValue(name, out var text) ? Json.Parse(text) : null);
            foreach (var pair in topics)
                foreach (var entry in pair.Value)
                    if (entry is IQuotes quoting)
                        try { quoting.Fill(quotes); }
                        catch (System.FormatException e) { problems.Add($"{pair.Key}.json: {entry.Id}: {e.Message}"); }
        }

        static void CheckLinks(string from, IEntry entry, ILinks links, Dictionary<string, IReadOnlyList<IEntry>> topics, List<string> problems)
        {
            foreach (var (topic, id) in links.Links())
                if (!topics.TryGetValue(topic, out var list) || !HasId(list, id))
                    problems.Add($"{from}.json: {entry.Id} points to {topic} \"{id}\", which does not exist");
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
