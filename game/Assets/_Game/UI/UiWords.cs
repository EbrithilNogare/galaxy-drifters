using System.Collections.Generic;
using System.Globalization;

namespace GD.UI
{
    /// <summary>How the GUI writes numbers and breaks text into lines: the one place each is done, so a screen never keeps its own copy (docs/design-system.md → Letters).</summary>
    public static class UiWords
    {
        /// <summary>Lode and Antimatter after an amount: a space and a mark that <see cref="UiText"/> draws as the currency's icon (never the letters LD or AM).</summary>
        public const char LodeMark = '\uE000', AmMark = '\uE001';
        public const string LD = " \uE000", AM = " \uE001";

        /// <summary>A number with a space between thousands (1 000 000), a negative number is written as it is: the lode, prices, counts.</summary>
        public static string Spaced(long n)
        {
            var s = n.ToString(CultureInfo.InvariantCulture);
            for (var i = s.Length - 3; i > 0 && s[0] != '-'; i -= 3) s = s.Insert(i, " ");
            return s;
        }

        /// <summary>The words of a text, as a line's end may part them: a number in groups of three ("10 000") is one word, and a currency's mark or a "%" stays with its number.</summary>
        static List<string> Words(string text)
        {
            var words = new List<string>();
            foreach (var word in text.Split(' '))
            {
                if (word.Length == 0) continue;
                var last = words.Count - 1;
                if (last >= 0 && char.IsDigit(words[last][words[last].Length - 1]) && (Group(word) || word[0] == LodeMark || word[0] == AmMark || word[0] == '%')) words[last] += " " + word;
                else words.Add(word);
            }
            return words;
        }

        /// <summary>Three digits, and after them no more digits.</summary>
        static bool Group(string word) => word.Length >= 3 && char.IsDigit(word[0]) && char.IsDigit(word[1]) && char.IsDigit(word[2]) && (word.Length == 3 || !char.IsDigit(word[3]));

        /// <summary>The words of a text in lines no wider than <paramref name="width"/> units at text size <paramref name="size"/> (measured by <see cref="UiFont.Width"/>; a word wider than that has a line of its own).</summary>
        public static List<string> Wrap(string text, float width, float size)
        {
            var lines = new List<string>();
            var line = "";
            foreach (var word in Words(text))
            {
                var next = line.Length == 0 ? word : line + " " + word;
                if (line.Length > 0 && UiFont.Width(next, size) > width) { lines.Add(line); next = word; }
                line = next;
            }
            if (line.Length > 0) lines.Add(line);
            return lines;
        }

        /// <summary>Words broken into lines of at most <paramref name="max"/> letters (a guess from <see cref="UiFont.Advance"/>, no measuring).</summary>
        public static List<string> WrapChars(string text, int max)
        {
            var lines = new List<string>();
            var line = "";
            foreach (var word in Words(text))
            {
                if (line.Length > 0 && line.Length + 1 + word.Length > max) { lines.Add(line); line = ""; }
                line = line.Length == 0 ? word : line + " " + word;
            }
            if (line.Length > 0) lines.Add(line);
            return lines;
        }
    }
}
