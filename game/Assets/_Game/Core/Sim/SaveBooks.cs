using System;
using System.Collections.Generic;
using System.Text;

namespace GD.Core.Sim
{
    /// <summary>The pieces of alien books and the places already emptied, as the save keeps them (docs/design/12-save.md, version 15): "id number" joined by commas, no key when there is nothing. A strict reader that throws
    /// <see cref="FormatException"/> and nothing else: a bad id or number, an id twice, too many. What an id means is the books feature's (it drops what it does not know).</summary>
    static class SaveBooks
    {
        public const int MaxRaces = 16, MaxFinds = 64;

        public static string Write(List<SavedFind> finds, int most, string what)
        {
            if (finds.Count > most) throw new FormatException($"save: {finds.Count} {what}, at most {most}");
            var text = new StringBuilder();
            foreach (var f in finds) text.Append(text.Length > 0 ? "," : "").Append(SaveText.Id(f.Id, what)).Append(' ').Append(SaveLab.Time(f.N));
            return text.ToString();
        }

        public static List<SavedFind> Read(string text, int most, string what)
        {
            var finds = new List<SavedFind>();
            foreach (var entry in text.Split(','))
            {
                if (finds.Count >= most) throw new FormatException($"save: more than {most} {what}");
                var p = entry.Split(' ');
                if (p.Length != 2) throw new FormatException($"save: {what}: \"{entry}\" is not \"id number\"");
                var id = SaveText.Id(p[0], what);
                if (finds.Exists(f => f.Id == id)) throw new FormatException($"save: {what}: \"{id}\" is listed twice");
                finds.Add(new SavedFind(id, SaveLab.ReadTime(p[1])));
            }
            return finds;
        }
    }
}
