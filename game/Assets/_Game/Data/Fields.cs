using System;
using System.Collections.Generic;

namespace GD.Data
{
    /// <summary>One entry of a data file, read field by field by the topic's own function (no reflection). A field read twice is fine;
    /// an optional one is asked for with <see cref="Has"/> first. When the function returns, a field it never read is an error, so a
    /// misspelt field is never silently ignored. Every mismatch is a <see cref="JsonException"/> that names the entry and the field.</summary>
    public sealed class Fields
    {
        readonly Json entry;
        readonly HashSet<string> read = new HashSet<string>();

        Fields(Json entry)
        {
            entry.Expect(JsonKind.Object);
            this.entry = entry;
        }

        /// <summary>Reads an object into a record with <paramref name="map"/>, then checks that every field of it was read.</summary>
        internal static T Map<T>(Json json, Func<Fields, T> map)
        {
            var fields = new Fields(json);
            var record = map(fields);
            foreach (var key in json.Keys)
                if (!fields.read.Contains(key)) throw new JsonException($"{json.Where}: unknown field \"{key}\" (misspelt?)");
            return record;
        }

        public bool Has(string name) => entry.Has(name);

        /// <summary>The error for a field whose value the topic refuses (out of range...), naming the entry and the field: throw it.
        /// <paramref name="why"/> is an interpolated string, formatted invariantly: 1.5 stays "1.5" on a machine set to Czech.</summary>
        public JsonException Bad(string name, FormattableString why) => new JsonException($"{entry.Where}.{name}: {FormattableString.Invariant(why)}");

        public string String(string name) => Take(name).AsString();
        public int Int(string name) => Take(name).AsInt();
        public float Float(string name) => Take(name).AsFloat();
        public bool Bool(string name) => Take(name).AsBool();

        /// <summary>An array of strings.</summary>
        public string[] Strings(string name)
        {
            var items = Take(name).Items;
            var result = new string[items.Count];
            for (int i = 0; i < result.Length; i++) result[i] = items[i].AsString();
            return result;
        }

        /// <summary>An array of whole numbers.</summary>
        public int[] Ints(string name)
        {
            var items = Take(name).Items;
            var result = new int[items.Count];
            for (int i = 0; i < result.Length; i++) result[i] = items[i].AsInt();
            return result;
        }

        /// <summary>An array of pairs of whole numbers: <c>[[0, 0], [0, 1]]</c>.</summary>
        public (int a, int b)[] Pairs(string name)
        {
            var items = Take(name).Items;
            var result = new (int, int)[items.Count];
            for (int i = 0; i < result.Length; i++)
            {
                var pair = items[i].Items;
                if (pair.Count != 2) throw Bad(name, $"item {i} has {pair.Count} numbers, must be 2");
                result[i] = (pair[0].AsInt(), pair[1].AsInt());
            }
            return result;
        }

        /// <summary>An array of numbers.</summary>
        public float[] Floats(string name)
        {
            var items = Take(name).Items;
            var result = new float[items.Count];
            for (int i = 0; i < result.Length; i++) result[i] = items[i].AsFloat();
            return result;
        }

        /// <summary>An object whose members are all numbers (a module's output: <c>{"dps": 20}</c>), by name.</summary>
        public Dictionary<string, float> Numbers(string name)
        {
            var obj = Take(name);
            obj.Expect(JsonKind.Object);
            var result = new Dictionary<string, float>();
            foreach (var key in obj.Keys) result[key] = obj[key].AsFloat();
            return result;
        }

        /// <summary>An object of objects whose members are all numbers (a module's costs by mark: <c>{"3": {"titanium": 200}}</c>), by the outer name and then the inner one.</summary>
        public Dictionary<string, Dictionary<string, float>> NumberMaps(string name)
        {
            var obj = Take(name);
            obj.Expect(JsonKind.Object);
            var result = new Dictionary<string, Dictionary<string, float>>();
            foreach (var key in obj.Keys)
            {
                var inner = obj[key];
                inner.Expect(JsonKind.Object);
                var map = new Dictionary<string, float>();
                foreach (var k in inner.Keys) map[k] = inner[k].AsFloat();
                result[key] = map;
            }
            return result;
        }

        /// <summary>Marks a field as read without reading it: for a field only other tools use (the design pages and their checks); it must exist.</summary>
        public void Skip(string name) => Take(name);

        /// <summary>A nested object, read into a record by <paramref name="map"/> (same rules as an entry: a field it does not read is an error).</summary>
        public T Object<T>(string name, Func<Fields, T> map) => Map(Take(name), map);

        /// <summary>An array of objects, each read into a record by <paramref name="map"/> (same rules as an entry).</summary>
        public T[] Records<T>(string name, Func<Fields, T> map)
        {
            var items = Take(name).Items;
            var result = new T[items.Count];
            for (int i = 0; i < result.Length; i++) result[i] = Map(items[i], map);
            return result;
        }

        Json Take(string name)
        {
            var value = entry.Need(name);
            read.Add(name);
            return value;
        }
    }
}
