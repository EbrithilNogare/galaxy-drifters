using System;
using System.Globalization;
using System.Collections.Generic;
using System.Text;

namespace GD.Core.Sim
{
    /// <summary>The short strings of a save (docs/design/12-save.md): a fitting, the module stock and the cargo, and the checks of ids and
    /// numbers. Every reader throws <see cref="FormatException"/> and nothing else on text it does not understand; every writer throws
    /// <see cref="FormatException"/> for something the reader would refuse, so a bad save is never written. Text is canonical: lower case
    /// base 36, numbers without a sign or leading zeros, one space between stock entries, one comma between cargo entries.</summary>
    static class SaveText
    {
        /// <summary>The most one entry of a list may be (a stock count, a cargo amount): with at most 64 entries (cargo) or 32 (stock: 8 kinds x
        /// 4 marks) a sum over the list stays far under the int limit, so no hostile number can overflow one.</summary>
        public const int MaxCount = 10_000_000;
        /// <summary>The most a single number may be (coins, XP, HP, shield): never summed with a list.</summary>
        public const int MaxSingle = 1_000_000_000;
        public const int MaxMark = 4;
        public const int MaxList = 64;     // entries of the cargo list
        public const int MaxIdLength = 32;
        const string Base36 = "0123456789abcdefghijklmnopqrstuvwxyz";

        // ---- Numbers and ids

        public static int Number(int value, int min, int max, string what)
        {
            if (value < min || value > max) throw new FormatException($"save: {what} {value} is outside {min} to {max}");
            return value;
        }

        public static float Finite(float value, string what)
        {
            if (float.IsNaN(value) || float.IsInfinity(value)) throw new FormatException($"save: {what} is {value.ToString(CultureInfo.InvariantCulture)}, not a number");
            return value;
        }

        /// <summary>An id of the game's data: 1 to 32 characters of a-z, 0-9, "_" and "-".</summary>
        public static string Id(string id, string what)
        {
            bool ok = id != null && id.Length >= 1 && id.Length <= MaxIdLength;
            for (int i = 0; ok && i < id.Length; i++)
                ok = (id[i] >= 'a' && id[i] <= 'z') || (id[i] >= '0' && id[i] <= '9') || id[i] == '_' || id[i] == '-';
            if (!ok) throw new FormatException($"save: {what} must be 1 to {MaxIdLength} characters of a-z, 0-9, _ and -, not \"{Shorten(id)}\"");
            return id;
        }

        static string Shorten(string text) => text == null ? "null" : text.Length <= 40 ? text : text.Substring(0, 40) + "...";

        /// <summary>Reads a canonical number (digits only, no leading zero) from text[i...] up to the next character that is not a digit.</summary>
        static int ReadNumber(string text, ref int i, string what)
        {
            int start = i;
            long value = 0;
            while (i < text.Length && text[i] >= '0' && text[i] <= '9' && i - start < 11) value = value * 10 + (text[i++] - '0');
            if (i == start) throw new FormatException($"save: {what}: a number is expected at character {start + 1} of \"{Shorten(text)}\"");
            if ((i - start > 1 && text[start] == '0') || value > MaxCount)
                throw new FormatException($"save: {what}: \"{text.Substring(start, i - start)}\" is not a plain number up to {MaxCount}");
            return (int)value;
        }

        // ---- A fitting: 4 characters per module

        public static string Fitting(IReadOnlyList<Placed> placed)
        {
            var list = new List<Placed>(placed);
            list.Sort((a, b) => a.Cell.CompareTo(b.Cell));
            var text = new StringBuilder(list.Count * 4);
            for (int i = 0; i < list.Count; i++)
            {
                var p = list[i];
                char letter = ModuleKinds.LetterOf(p.Module);
                if (letter == '\0') throw new FormatException($"save: module \"{p.Module}\" has no letter in ModuleKinds");
                Number(p.Mark, 1, MaxMark, "mark");
                Number(p.Cell, 0, 36 * 36 - 1, "cell");
                if (i > 0 && list[i - 1].Cell == p.Cell) throw new FormatException($"save: two modules in cell {p.Cell}");
                text.Append(p.Turned ? (char)(letter + 32) : letter).Append((char)('0' + p.Mark)).Append(Base36[p.Cell / 36]).Append(Base36[p.Cell % 36]);
            }
            return text.ToString();
        }

        public static List<Placed> ReadFitting(string text, ShipShape ship, string where)
        {
            if (text.Length % 4 != 0) throw new FormatException($"save: {where}: a fitting has 4 characters per module, this one has {text.Length}");
            var placed = new List<Placed>(text.Length / 4);
            var cells = new HashSet<int>();
            for (int i = 0; i < text.Length; i += 4)
            {
                bool turned = text[i] >= 'a' && text[i] <= 'z';
                if (!ModuleKinds.Find(turned ? (char)(text[i] - 32) : text[i], out var module, out var slot))
                    throw new FormatException($"save: {where}: '{text[i]}' at character {i + 1} is not a module letter");
                int mark = text[i + 1] - '0', high = Base36.IndexOf(text[i + 2]), low = Base36.IndexOf(text[i + 3]);
                if (mark < 1 || mark > MaxMark) throw new FormatException($"save: {where}: '{text[i + 1]}' at character {i + 2} is not a mark from 1 to {MaxMark}");
                if (high < 0 || low < 0) throw new FormatException($"save: {where}: \"{text.Substring(i + 2, 2)}\" at character {i + 3} is not a cell (two digits of 0-9 and a-z)");
                int cell = high * 36 + low;
                if (!ship.Has(slot, cell)) throw new FormatException($"save: {where}: cell {cell} is not a {slot.ToString().ToLowerInvariant()} slot of this ship");
                if (!cells.Add(cell)) throw new FormatException($"save: {where}: two modules in cell {cell}");
                placed.Add(new Placed(module, mark, cell, turned));
            }
            return placed;
        }

        // ---- Stock: "A15 B23" = kind letter, mark digit, count

        public static string Stock(IReadOnlyList<Stocked> stock)
        {
            var list = new List<(char Letter, Stocked Entry)>();
            foreach (var s in stock)
            {
                char letter = ModuleKinds.LetterOf(s.Module);
                if (letter == '\0') throw new FormatException($"save: module \"{s.Module}\" has no letter in ModuleKinds");
                Number(s.Mark, 1, MaxMark, "mark");
                Number(s.Count, 1, MaxCount, "stock count");
                list.Add((letter, s));
            }
            list.Sort((a, b) => a.Letter != b.Letter ? a.Letter.CompareTo(b.Letter) : a.Entry.Mark.CompareTo(b.Entry.Mark));
            var text = new StringBuilder();
            for (int i = 0; i < list.Count; i++)
            {
                if (i > 0 && list[i - 1].Letter == list[i].Letter && list[i - 1].Entry.Mark == list[i].Entry.Mark)
                    throw new FormatException($"save: stock lists {list[i].Entry.Module} mark {list[i].Entry.Mark} twice");
                if (i > 0) text.Append(' ');
                text.Append(list[i].Letter).Append((char)('0' + list[i].Entry.Mark)).Append(list[i].Entry.Count.ToString(CultureInfo.InvariantCulture));
            }
            return text.ToString();
        }

        public static List<Stocked> ReadStock(string text)
        {
            var stock = new List<Stocked>();
            if (text.Length == 0) return stock;
            var seen = new HashSet<string>();
            foreach (var token in text.Split(' '))
            {
                if (token.Length < 3 || !ModuleKinds.Find(token[0], out var module, out _))
                    throw new FormatException($"save: stock: \"{Shorten(token)}\" needs a module letter, a mark digit and a count");
                int mark = token[1] - '0', i = 2;
                if (mark < 1 || mark > MaxMark) throw new FormatException($"save: stock: \"{token}\" has no mark from 1 to {MaxMark}");
                int count = ReadNumber(token, ref i, "stock");
                if (i != token.Length || count < 1) throw new FormatException($"save: stock: \"{Shorten(token)}\" needs a count from 1 to {MaxCount}");
                if (!seen.Add(token.Substring(0, 2))) throw new FormatException($"save: stock lists {module} mark {mark} twice");
                stock.Add(new Stocked(module, mark, count));
            }
            return stock;
        }

        // ---- Cargo: "12,0,340" = one count per resource, in the order of the resource data; the zeros at the end are left out

        public static string Cargo(IReadOnlyList<int> cargo)
        {
            if (cargo.Count > MaxList) throw new FormatException($"save: cargo has {cargo.Count} entries, at most {MaxList}");
            int last = cargo.Count;
            while (last > 0 && cargo[last - 1] == 0) last--;
            var text = new StringBuilder();
            for (int i = 0; i < last; i++)
            {
                if (i > 0) text.Append(',');
                text.Append(Number(cargo[i], 0, MaxCount, "cargo").ToString(CultureInfo.InvariantCulture));
            }
            return text.ToString();
        }

        public static List<int> ReadCargo(string text)
        {
            var cargo = new List<int>();
            if (text.Length == 0) return cargo;
            int i = 0;
            while (true)
            {
                if (cargo.Count == MaxList) throw new FormatException($"save: cargo has more than {MaxList} entries");
                cargo.Add(ReadNumber(text, ref i, "cargo"));
                if (i == text.Length) return cargo;
                if (text[i] != ',') throw new FormatException($"save: cargo: '{text[i]}' at character {i + 1} is not a comma");
                i++;
            }
        }
    }
}
