using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace GD.Data
{
    /// <summary>One entry of a topic (a ship, a module...): every entry has an id, unique in its topic.</summary>
    public interface IEntry
    {
        string Id { get; }
    }

    /// <summary>An entry that names entries of other topics (a module needs resources...): the loader checks each one exists.</summary>
    public interface ILinks
    {
        IEnumerable<(string Topic, string Id)> Links();
    }

    /// <summary>A topic is one file <c>data/&lt;name&gt;.json</c>: a JSON array of entries.</summary>
    public abstract class Topic
    {
        public string Name { get; }

        protected Topic(string name) { Name = name; }

        /// <summary>The record type of an entry (the build keeps it, and the records it holds, under IL2CPP stripping: Editor/DataLinks).</summary>
        public abstract Type EntryType { get; }

        internal abstract IReadOnlyList<IEntry> Parse(string json, JsonSerializerSettings settings);
    }

    /// <summary>A topic whose entries are records of type <typeparamref name="T"/> (positional records; JSON names match
    /// the record's members, any case).</summary>
    public sealed class Topic<T> : Topic where T : IEntry
    {
        public Topic(string name) : base(name) { }

        public override Type EntryType => typeof(T);

        internal override IReadOnlyList<IEntry> Parse(string json, JsonSerializerSettings settings)
        {
            var list = JsonConvert.DeserializeObject<List<T>>(json, settings) ?? throw new JsonSerializationException("the file is empty or null, it needs a JSON array");
            var entries = new List<IEntry>(list.Count);
            foreach (var e in list) entries.Add(e);
            return entries;
        }
    }
}
