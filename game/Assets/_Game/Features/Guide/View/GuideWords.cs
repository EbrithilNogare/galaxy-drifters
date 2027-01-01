using System;
using System.Collections.Generic;
using GD.Core.Sim;
using GD.Core.View;
using GD.Data;
using GD.Features.Guide.Sim;
using GD.UI;

namespace GD.Features.Guide.View
{
    /// <summary>Writes what the pages leave open, because it depends on the pilot: where an ore was found, what a module gives at the pilot's level, the letters of the keyboard.</summary>
    sealed class GuideWords
    {
        public const string Unmet = "???";

        readonly ViewContext view;
        readonly IMet met;

        public GuideWords(ViewContext view, IMet met) { this.view = view; this.met = met; }

        Simulation Sim => view.Driver.Sim;

        public bool Knows(GuideSheet sheet) => sheet.Topic == null || met.Knows(Sim, view.Player, sheet.Topic, sheet.Entry);

        /// <summary>The line's word and text, ??? for what the pilot has not met; null when there is nothing to say. <paramref name="fits"/>: whether a text has room.</summary>
        public (string word, string text)? Line(GuideSheet sheet, GuideMark mark, Func<string, bool> fits)
        {
            if (mark.Met != null)
            {
                var dot = mark.Met.IndexOf('/');
                if (!met.Knows(Sim, view.Player, mark.Met.Substring(0, dot), mark.Met.Substring(dot + 1))) return (Unmet, "");
            }
            string word = Fill(sheet, mark.Word, fits), text = Fill(sheet, mark.Text, fits);
            return word == null || text == null ? null : (word, text);
        }

        public string Words(string id) => GuideFeature.Words(view.Data, id);

        string Fill(GuideSheet sheet, string text, Func<string, bool> fits)
        {
            for (int start; (start = text.IndexOf('{')) >= 0;)
            {
                var end = text.IndexOf('}', start);
                var said = Say(sheet, text.Substring(start + 1, end - start - 1), fits);
                if (said == null) return null;
                text = text.Substring(0, start) + said + text.Substring(end + 1);
            }
            return text;
        }

        const string Key = "key-";

        string Say(GuideSheet sheet, string token, Func<string, bool> fits)
        {
            if (token.StartsWith(Key, StringComparison.Ordinal)) return view.Hud.LettersOf(token.Substring(Key.Length));
            switch (token)
            {
                case "lode": return UiWords.LD;
                case "systems": return List(met.Systems(Sim, view.Player, sheet.Topic, sheet.Entry).ConvertAll(s => s.Name), fits);
                case "needed": return List(NeededFor(sheet.Entry), fits);
                case "gives": return Gives(ModuleKind.Find(view.Data, sheet.Entry));
                default: throw new InvalidOperationException($"guide.json: {sheet.Id} asks for {{{token}}}, which nobody knows");
            }
        }

        /// <summary>A system of the page's kind the pilot has been in.</summary>
        public string SystemOf(GuideSheet sheet) => met.Systems(Sim, view.Player, sheet.Topic, sheet.Entry)[0].Id;

        /// <summary>The names in one line, as many as fit: "Sol, The Narrows and 3 more"; null when there is none.</summary>
        static string List(List<string> names, Func<string, bool> fits)
        {
            if (names.Count == 0) return null;
            for (var n = names.Count; n > 1; n--)
            {
                var text = string.Join(", ", names.GetRange(0, n)) + More(names.Count - n);
                if (fits(text)) return text;
            }
            return names[0] + More(names.Count - 1);
        }

        static string More(int n) => n == 0 ? "" : " and " + n + " more";

        /// <summary>The modules the pilot knows that cost this ore, each at the first level that does and that a station sells.</summary>
        List<string> NeededFor(string ore)
        {
            var names = new List<string>();
            foreach (var kind in view.Data.Get(ModuleKind.Topic()))
            {
                if (met.MarkOf(Sim, view.Player, kind.Id) == 0) continue;
                foreach (var mark in view.Data.Get(Mark.Topic()))
                {
                    if (!kind.Comes(mark.Number) || !met.Knows(Sim, view.Player, "marks", mark.Number.ToString(System.Globalization.CultureInfo.InvariantCulture)) || !Costs(kind, mark.Number, ore)) continue;
                    names.Add(kind.NameAt(mark.Number));
                    break;
                }
            }
            return names;
        }

        static bool Costs(ModuleKind kind, int mark, string ore)
        {
            foreach (var (resource, _) in kind.Needs(mark)) if (resource == ore) return true;
            return false;
        }

        /// <summary>The level a module is shown at.</summary>
        public int MarkOf(string module) => Math.Max(1, met.MarkOf(Sim, view.Player, module));

        string Gives(ModuleKind kind)
        {
            var number = MarkOf(kind.Id);
            foreach (var pair in kind.Out)
            {
                var words = Words("gives-" + pair.Key);
                if (words == null) continue;
                var n = pair.Value * Mark.Find(view.Data, number).FactorFor(kind);
                words = words.Replace("{n}", Quotes.Number(n)).Replace("{percent}", Quotes.Number(n) + " %").Replace("{share}", Quotes.Number((float)Math.Round(n * 100f)) + " %").Replace("{inverse}", Quotes.Number((float)Math.Round(1f / n, 1)));
                return kind.Level(number) > 0 ? words + " at M" + number : words;
            }
            return null;
        }
    }
}
