using System.Collections.Generic;
using UnityEngine;

namespace GD.Features.Settings.View
{
    /// <summary>The words of the Credits section. The build ships copies of docs/credits.md and of the font's UI/Fonts/OFL.txt in Resources/Credits (credits.txt, ofl.txt): those two files are the sources, and a test
    /// (CreditsTests) fails when a copy differs from its source. Of the credits' table a player sees what was made, who made it and the licence's name (up to the first comma; the rest of that cell and the last
    /// column are notes for the builders). The licence is shown whole, its hard-wrapped lines joined into paragraphs so they fill the width of any screen.</summary>
    public static class CreditsText
    {
        public const string Credits = "Credits/credits", Licence = "Credits/ofl";

        public static string Load(string path) => Resources.Load<TextAsset>(path).text;

        public readonly struct Work
        {
            public readonly string What, By, Licence;
            public Work(string what, string by, string licence) { What = what; By = by; Licence = licence; }
        }

        /// <summary>The rows of the table of docs/credits.md, without its header.</summary>
        public static List<Work> Works(string markdown)
        {
            var rows = new List<Work>();
            var table = 0;   // the table's lines so far: the first is the header, the second the rule under it
            foreach (var line in markdown.Split('\n'))
            {
                if (!line.StartsWith("|", System.StringComparison.Ordinal) || table++ < 2) continue;
                var cells = line.Trim().Trim('|').Split('|');
                if (cells.Length >= 3) rows.Add(new Work(Plain(cells[0]), Plain(cells[1]), Plain(cells[2]).Split(',')[0]));
            }
            return rows;
        }

        static string Plain(string cell) => cell.Replace("`", "").Trim();

        /// <summary>A text as its paragraphs, "" for the gap between two. A rule of dashes ends a paragraph and is left out; a short line of capitals that starts a block is a heading and stands alone.</summary>
        public static List<string> Paragraphs(string text)
        {
            var all = new List<string>();
            var open = "";
            var first = true;   // nothing of this block yet
            void End() { if (open.Length > 0) all.Add(open); open = ""; }
            foreach (var raw in text.Split('\n'))
            {
                var line = raw.Trim();
                if (line.Length == 0 || line.Trim('-').Length == 0)
                {
                    End();
                    if (all.Count > 0 && all[all.Count - 1].Length > 0) all.Add("");
                    first = true;
                    continue;
                }
                if (first && line.Length < 40 && line == line.ToUpperInvariant()) { all.Add(line); first = false; continue; }
                open = open.Length == 0 ? line : open + " " + line;
                first = false;
            }
            End();
            while (all.Count > 0 && all[all.Count - 1].Length == 0) all.RemoveAt(all.Count - 1);
            return all;
        }
    }
}
