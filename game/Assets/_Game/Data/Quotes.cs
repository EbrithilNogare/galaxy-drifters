using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace GD.Data
{
    /// <summary>An entry whose texts quote other topics ("rests {combat.default.shieldPause} seconds"), so that no number is typed twice. The loader calls <see cref="Fill"/> once, when every file is there;
    /// a quote of something that does not exist is a problem of the data like any other (a <see cref="JsonException"/>).</summary>
    public interface IQuotes
    {
        void Fill(Quotes from);
    }

    /// <summary>What a text quotes is not in this game: the topic's file went with its feature, or the entry has no such field. Whoever fills the text leaves that page out; a wrong path inside a topic that is there is a plain problem.</summary>
    public sealed class NotInGameException : FormatException
    {
        public NotInGameException(string message) : base(message) { }
    }

    /// <summary>Looks up what a text quotes. A quote stands in braces and is a path: topic, entry id, then fields; in a list the next step is the place (0 first) or the id of the element. It may hold another quote, which is looked up
    /// first. "{.field}" is a field of the entry the text is about. A "%" at the end writes a share as percent. Braces with no dot in them are not the data's: they stay, for who shows the text.</summary>
    public sealed class Quotes
    {
        const char Open = '\u0001', Close = '\u0002';   // braces that stay

        readonly Func<string, Json> file;

        internal Quotes(Func<string, Json> file) { this.file = file; }

        /// <summary>The ids of a topic's entries, in file order; <paramref name="only"/>: "field=value", just those with that value.</summary>
        public List<string> Ids(string topic, string only = null)
        {
            var ids = new List<string>();
            var at = only?.IndexOf('=') ?? -1;
            if (only != null && at < 1) throw new JsonException($"\"{only}\" must be field=value");
            foreach (var entry in Topic(topic).Items)
                if (only == null || entry.Has(only.Substring(0, at)) && Words(entry[only.Substring(0, at)], false, only) == only.Substring(at + 1)) ids.Add(entry.Need("id").AsString());
            return ids;
        }

        /// <summary>The text with its quotes looked up; <paramref name="topic"/> and <paramref name="id"/>: the entry it is about (none: null).</summary>
        public string Fill(string text, string topic = null, string id = null)
        {
            if (text == null) return null;
            for (int end; (end = text.IndexOf('}')) >= 0;)
            {
                var start = text.LastIndexOf('{', end);
                if (start < 0) throw new JsonException($"\"{text}\" has a }} without its {{");
                var key = text.Substring(start + 1, end - start - 1);
                text = text.Substring(0, start) + (key.IndexOf('.') < 0 ? Open + key + Close : Find(key, topic, id)) + text.Substring(end + 1);
            }
            if (text.IndexOf('{') >= 0) throw new JsonException($"\"{text}\" has a {{ without its }}");
            return text.Replace(Open, '{').Replace(Close, '}');
        }

        string Find(string key, string topic, string id)
        {
            var percent = key[key.Length - 1] == '%';
            var path = percent ? key.Substring(0, key.Length - 1) : key;
            if (path[0] == '.')
            {
                if (topic == null) throw new JsonException($"{{{key}}}: this text is about no entry");
                path = topic + "." + id + path;
            }
            var steps = path.Split('.');
            var at = Topic(steps[0]);
            for (var i = 1; i < steps.Length; i++)
            {
                var next = Step(at, steps[i]);
                if (next == null)
                {
                    var why = $"{{{key}}}: there is no \"{steps[i]}\" in {string.Join(".", steps, 0, i)}";
                    throw key[0] == '.' ? new NotInGameException(why) : new JsonException(why);
                }
                at = next;
            }
            return Words(at, percent, key);
        }

        static Json Step(Json at, string step)
        {
            if (at.Kind == JsonKind.Object) return at.Has(step) ? at[step] : null;
            if (at.Kind != JsonKind.Array) return null;
            if (int.TryParse(step, NumberStyles.None, CultureInfo.InvariantCulture, out var place)) return place < at.Items.Count ? at.Items[place] : null;
            foreach (var e in at.Items) if (e.Kind == JsonKind.Object && e.Has("id") && e["id"].AsString() == step) return e;
            return null;
        }

        static string Words(Json value, bool percent, string key)
        {
            switch (value.Kind)
            {
                case JsonKind.String: return value.AsString();
                case JsonKind.Bool: return value.AsBool() ? "true" : "false";
                case JsonKind.Number: return percent ? Number(value.AsFloat() * 100f) + " %" : Number(value.AsFloat());
                default: throw new JsonException($"{{{key}}} is no number and no word");
            }
        }

        /// <summary>A number as a player reads it: at most two places, a space between thousands.</summary>
        public static string Number(float n)
        {
            var text = new StringBuilder(Math.Round(n, 2).ToString("0.##", CultureInfo.InvariantCulture));
            var end = text.ToString().IndexOf('.');
            for (var i = (end < 0 ? text.Length : end) - 3; i > (n < 0 ? 1 : 0); i -= 3) text.Insert(i, ' ');
            return text.ToString();
        }

        Json Topic(string name) => file(name) ?? throw new NotInGameException($"there is no data/{name}.json");
    }
}
