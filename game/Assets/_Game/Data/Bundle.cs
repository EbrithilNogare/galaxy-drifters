using System;
using System.Collections.Generic;

namespace GD.Data
{
    /// <summary>All of data/ in one text, the form a player loads: a JSON object of topic name → that topic file's text.
    /// Unity's Editor bake writes it to Generated/Resources/gd-data.json (docs/architecture.md → Data); the game reads it back
    /// and hands the map to <see cref="DataSet.Load"/>.</summary>
    public static class Bundle
    {
        /// <summary>Topics in name order, so the same files always give the same text.</summary>
        public static string Write(IReadOnlyDictionary<string, string> files)
        {
            var names = new List<string>(files.Keys);
            names.Sort(StringComparer.Ordinal);
            var bundle = Json.Obj();
            foreach (var name in names) bundle.Add(name, Json.Of(files[name]));
            return bundle.ToString();
        }

        /// <summary>The map of topic name → JSON text; throws <see cref="DataException"/> when the text is not a bundle.</summary>
        public static Dictionary<string, string> Read(string bundle)
        {
            var files = new Dictionary<string, string>();
            try
            {
                var tree = Json.Parse(bundle ?? "");
                tree.Expect(JsonKind.Object);
                foreach (var topic in tree.Keys)
                {
                    if (tree[topic].Kind != JsonKind.String) throw new DataException(new[] { $"the data bundle's \"{topic}\" is not a file's text" });
                    files[topic] = tree[topic].AsString();
                }
            }
            catch (JsonException e) { throw new DataException(new[] { "the data bundle is not a JSON object: " + e.Message }); }
            return files;
        }
    }
}
