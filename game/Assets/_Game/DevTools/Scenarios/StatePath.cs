using System.Collections.Generic;
using System.Globalization;
using GD.Data;

namespace GD.DevTools.Scenarios
{
    /// <summary>A path into a state document: members by name joined with dots, array items by number or by a member they hold:
    /// <c>tick</c>, <c>entities[0].pos[0]</c>, <c>entities[id=1].vel[1]</c>. Parsed once when the scenario is read.</summary>
    public sealed class StatePath
    {
        readonly struct Part
        {
            public readonly string Name;   // a member (null for an item)
            public readonly int Index;     // an item by position (-1 when selected by key)
            public readonly string Key, Wanted;
            public Part(string name, int index, string key, string wanted) { Name = name; Index = index; Key = key; Wanted = wanted; }
        }

        readonly List<Part> parts = new List<Part>();
        readonly string text;

        StatePath(string text) { this.text = text; }

        public static StatePath Parse(string text)
        {
            var path = new StatePath(text);
            int i = 0;
            bool first = true;
            while (i < text.Length)
            {
                if (text[i] == '[')
                {
                    int close = text.IndexOf(']', i);
                    if (close < 0) throw Bad(text, "a [ has no ]");
                    var inside = text.Substring(i + 1, close - i - 1);
                    int eq = inside.IndexOf('=');
                    if (eq > 0 && eq < inside.Length - 1) path.parts.Add(new Part(null, -1, inside.Substring(0, eq), inside.Substring(eq + 1)));
                    else if (int.TryParse(inside, NumberStyles.None, CultureInfo.InvariantCulture, out var n)) path.parts.Add(new Part(null, n, null, null));
                    else throw Bad(text, $"[{inside}] is neither a number nor key=value");
                    i = close + 1;
                    first = false;
                    continue;
                }
                if (!first)
                {
                    if (text[i] != '.') throw Bad(text, $"expected . or [ at position {i}");
                    i++;
                }
                int end = i;
                while (end < text.Length && text[end] != '.' && text[end] != '[' && text[end] != ']') end++;
                if (end == i) throw Bad(text, $"a name is missing at position {i}");
                path.parts.Add(new Part(text.Substring(i, end - i), -1, null, null));
                i = end;
                first = false;
            }
            if (path.parts.Count == 0) throw Bad(text, "it is empty");
            return path;
        }

        static ScenarioException Bad(string text, string why) => new ScenarioException($"path \"{text}\": {why}");

        /// <summary>Finds the value in the state; <paramref name="why"/> says where it is missing.</summary>
        public bool TryGet(Json state, out Json found, out string why)
        {
            found = state;
            why = null;
            var at = "the state";
            foreach (var p in parts)
            {
                if (p.Name != null)
                {
                    if (found.Kind != JsonKind.Object || !found.Has(p.Name)) { why = $"{at} has no \"{p.Name}\" (path {text})"; found = null; return false; }
                    found = found[p.Name];
                    at += "." + p.Name;
                }
                else if (found.Kind != JsonKind.Array) { why = $"{at} is not an array (path {text})"; found = null; return false; }
                else if (p.Index >= 0)
                {
                    if (p.Index >= found.Count) { why = $"{at} has {found.Count} item(s), no [{p.Index}] (path {text})"; found = null; return false; }
                    found = found.Items[p.Index];
                    at += $"[{p.Index}]";
                }
                else
                {
                    Json hit = null;
                    foreach (var item in found.Items)
                        if (item.Kind == JsonKind.Object && item[p.Key] != null && Same(item[p.Key], p.Wanted)) { hit = item; break; }
                    if (hit == null) { why = $"{at} has no item with {p.Key}={p.Wanted} (path {text})"; found = null; return false; }
                    found = hit;
                    at += $"[{p.Key}={p.Wanted}]";
                }
            }
            return true;
        }

        static bool Same(Json value, string wanted) =>
            value.Kind == JsonKind.String ? value.AsString() == wanted : value.Kind == JsonKind.Number && value.ToString() == wanted;
    }
}
