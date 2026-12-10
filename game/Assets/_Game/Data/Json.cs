using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace GD.Data
{
    public enum JsonKind { Null, Bool, Number, String, Array, Object }

    /// <summary>The text is not JSON, is too big or too deep, or a value is not what the caller needs. The message says where.
    /// It is a <see cref="FormatException"/>: code that reads untrusted text catches that and nothing else.</summary>
    public sealed class JsonException : FormatException
    {
        public JsonException(string message) : base(message) { }
    }

    /// <summary>One JSON value: the small tree that saves and data are read from and written through (docs/architecture.md → Data).
    /// No reflection. Parse limits: <see cref="MaxDepth"/>, <see cref="MaxLength"/>, and a number of at most 40 characters.
    /// A number keeps its own text, so it comes back exactly as read; it is checked when asked for (<see cref="AsInt"/>, <see cref="AsFloat"/>).
    /// Objects keep their keys in the order they were added or read, so the same tree always writes the same text. A node has one parent.</summary>
    public sealed class Json
    {
        public const int MaxDepth = 64;
        public const int MaxLength = 1 << 25;

        public JsonKind Kind { get; }

        readonly string text;          // a number's text, or a string's value
        readonly bool flag;            // a bool's value
        readonly List<Json> values;    // an array's items, or an object's values (same order as keys)
        readonly List<string> keys;    // an object's keys
        Dictionary<string, int> index; // key → position, only for big objects
        Json parent;

        Json(JsonKind kind, string text = null, bool flag = false)
        {
            Kind = kind;
            this.text = text;
            this.flag = flag;
            if (kind == JsonKind.Array || kind == JsonKind.Object) values = new List<Json>();
            if (kind == JsonKind.Object) keys = new List<string>();
        }

        // ---- Reading text

        /// <summary>Parses JSON text (one leading byte order mark is skipped). Throws <see cref="JsonException"/> with the line and column.</summary>
        public static Json Parse(string text, int maxDepth = MaxDepth, int maxLength = MaxLength) => JsonParser.Parse(text, maxDepth, maxLength);

        // ---- Making a tree

        public static Json Null() => new Json(JsonKind.Null);
        public static Json Of(bool value) => new Json(JsonKind.Bool, flag: value);
        public static Json Of(string value) => value == null ? Null() : new Json(JsonKind.String, value);
        public static Json Of(int value) => new Json(JsonKind.Number, value.ToString(CultureInfo.InvariantCulture));
        public static Json Obj() => new Json(JsonKind.Object);
        public static Json Arr() => new Json(JsonKind.Array);

        /// <summary>A number from a float: the shortest text that reads back the same, always with a "." or an exponent, the same on every
        /// runtime and in every culture (<see cref="FloatText"/>).</summary>
        public static Json Of(float value)
        {
            if (float.IsNaN(value) || float.IsInfinity(value)) throw new ArgumentException("JSON has no NaN or Infinity: a number in the game went wrong");
            return new Json(JsonKind.Number, FloatText.Of(value));
        }

        internal static Json NumberText(string checkedText) => new Json(JsonKind.Number, checkedText);

        /// <summary>Appends an item to an array.</summary>
        public Json Add(Json item)
        {
            Expect(JsonKind.Array);
            Adopt(item);
            values.Add(item);
            return this;
        }

        /// <summary>Appends a member to an object (the key must be new).</summary>
        public Json Add(string key, Json value)
        {
            Expect(JsonKind.Object);
            if (Has(key)) throw new ArgumentException($"the object already has \"{key}\"");
            Adopt(value);
            index?.Add(key, keys.Count);
            keys.Add(key);
            values.Add(value);
            return this;
        }

        /// <summary>Sets a member of an object: replaces its value, or appends it.</summary>
        public Json Set(string key, Json value)
        {
            Expect(JsonKind.Object);
            int i = IndexOf(key);
            if (i < 0) return Add(key, value);
            Adopt(value);
            values[i].parent = null;
            values[i] = value;
            return this;
        }

        /// <summary>Takes a member out of an object and returns it (null when there is none); it can then be added elsewhere.</summary>
        public Json Remove(string key)
        {
            Expect(JsonKind.Object);
            int i = IndexOf(key);
            if (i < 0) return null;
            var gone = values[i];
            gone.parent = null;
            keys.RemoveAt(i);
            values.RemoveAt(i);
            index = null;
            return gone;
        }

        void Adopt(Json child)
        {
            if (child == null) throw new ArgumentNullException(nameof(child));
            if (child.parent != null || child == this) throw new InvalidOperationException("a JSON value has one parent: Remove it from the first before adding it elsewhere");
            child.parent = this;
        }

        // ---- Reading a tree (every mismatch is a JsonException that names the place)

        /// <summary>Where this value is in the text it came from, like <c>entities[2].body</c>; empty for the top.</summary>
        public string Path
        {
            get
            {
                if (parent == null) return "";
                int i = parent.values.IndexOf(this);
                var up = parent.Path;
                if (parent.Kind == JsonKind.Array) return up + "[" + i + "]";
                return up.Length == 0 ? parent.keys[i] : up + "." + parent.keys[i];
            }
        }

        internal string Where => Path.Length == 0 ? "the top level" : Path;

        /// <summary>The items of an array.</summary>
        public IReadOnlyList<Json> Items { get { Expect(JsonKind.Array); return values; } }

        /// <summary>Items in an array, members in an object.</summary>
        public int Count => values?.Count ?? 0;

        /// <summary>The keys of an object, in order.</summary>
        public IReadOnlyList<string> Keys { get { Expect(JsonKind.Object); return keys; } }

        public bool Has(string key) { Expect(JsonKind.Object); return IndexOf(key) >= 0; }

        /// <summary>A member of an object, null when there is none.</summary>
        public Json this[string key]
        {
            get { Expect(JsonKind.Object); int i = IndexOf(key); return i < 0 ? null : values[i]; }
        }

        /// <summary>A member of an object that must be there.</summary>
        public Json Need(string key) =>
            this[key] ?? throw new JsonException($"{(Path.Length == 0 ? key : Path + "." + key)} is missing");

        public string AsString() { Expect(JsonKind.String); return text; }
        public bool AsBool() { Expect(JsonKind.Bool); return flag; }

        public int AsInt()
        {
            Expect(JsonKind.Number);
            if (!int.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var n))
                throw new JsonException($"{Where}: {text} is not a whole number from -2147483648 to 2147483647");
            return n;
        }

        public float AsFloat()
        {
            Expect(JsonKind.Number);
            if (!FloatText.TryParse(text, out var f))
                throw new JsonException($"{Where}: {text} is too big for a number of the game");
            return f;
        }

        /// <summary>Throws unless this value is of the kind: "entities: expected an array, found an object".</summary>
        public void Expect(JsonKind kind)
        {
            if (Kind != kind) throw new JsonException($"{Where}: expected {Describe(kind)}, found {Describe(Kind)}");
        }

        static string Describe(JsonKind kind) => kind switch
        {
            JsonKind.Null => "null", JsonKind.Bool => "true or false", JsonKind.Number => "a number",
            JsonKind.String => "a string", JsonKind.Array => "an array", _ => "an object",
        };

        int IndexOf(string key)
        {
            if (keys.Count <= 8) return keys.IndexOf(key);   // small objects (nearly all): no dictionary
            if (index == null)
            {
                index = new Dictionary<string, int>(keys.Count * 2, StringComparer.Ordinal);
                for (int i = 0; i < keys.Count; i++) index[keys[i]] = i;
            }
            return index.TryGetValue(key, out var found) ? found : -1;
        }

        // ---- Writing text

        /// <summary>Compact JSON: no spaces, keys in order, control characters escaped, other text as it is.</summary>
        public override string ToString()
        {
            var sb = new StringBuilder();
            Append(sb);
            return sb.ToString();
        }

        void Append(StringBuilder sb)
        {
            switch (Kind)
            {
                case JsonKind.Null: sb.Append("null"); break;
                case JsonKind.Bool: sb.Append(flag ? "true" : "false"); break;
                case JsonKind.Number: sb.Append(text); break;
                case JsonKind.String: AppendString(sb, text); break;
                case JsonKind.Array:
                    sb.Append('[');
                    for (int i = 0; i < values.Count; i++) { if (i > 0) sb.Append(','); values[i].Append(sb); }
                    sb.Append(']');
                    break;
                default:
                    sb.Append('{');
                    for (int i = 0; i < values.Count; i++)
                    {
                        if (i > 0) sb.Append(',');
                        AppendString(sb, keys[i]);
                        sb.Append(':');
                        values[i].Append(sb);
                    }
                    sb.Append('}');
                    break;
            }
        }

        static void AppendString(StringBuilder sb, string s)
        {
            sb.Append('"');
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                switch (c)
                {
                    case '"': sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    case '\b': sb.Append("\\b"); break;
                    case '\f': sb.Append("\\f"); break;
                    default:
                        if (char.IsHighSurrogate(c) && i + 1 < s.Length && char.IsLowSurrogate(s[i + 1])) sb.Append(c).Append(s[++i]);   // a pair is one character: as it is
                        else if (c < ' ' || char.IsSurrogate(c) || c == (char)0x85 || c == (char)0x2028 || c == (char)0x2029) sb.Append("\\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                        else sb.Append(c);
                        break;
                }
            }
            sb.Append('"');
        }
    }
}
