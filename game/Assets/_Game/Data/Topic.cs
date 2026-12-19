using System;
using System.Collections.Generic;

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

        internal abstract IReadOnlyList<IEntry> Parse(Json file);
    }

    /// <summary>A topic whose entries are records of type <typeparamref name="T"/>, read by a function of the feature that owns the topic
    /// (no reflection, so nothing for the build to keep): <c>new Topic&lt;Part&gt;("part", f =&gt; new Part(f.String("id"), f.Int("price"), f.Strings("needs")))</c>.</summary>
    public sealed class Topic<T> : Topic where T : IEntry
    {
        readonly Func<Fields, T> read;

        public Topic(string name, Func<Fields, T> read) : base(name) { this.read = read; }

        internal override IReadOnlyList<IEntry> Parse(Json file)
        {
            var items = file.Items;
            var entries = new List<IEntry>(items.Count);
            foreach (var item in items)
            {
                try { entries.Add(Fields.Map(item, read)); }
                catch (JsonException e) when (item.Kind == JsonKind.Object && item.Has("id") && item["id"].Kind == JsonKind.String)
                {
                    throw new JsonException($"{e.Message} (entry \"{item["id"].AsString()}\")"); // the problem names the entry by its id too, not only its place in the file
                }
            }
            return entries;
        }
    }
}
