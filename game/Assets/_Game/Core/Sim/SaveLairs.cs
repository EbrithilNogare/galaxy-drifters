using System;
using System.Collections.Generic;
using System.Text;

namespace GD.Core.Sim
{
    /// <summary>The bosses that are away, as the save keeps them (docs/design/12-save.md, version 12): "lair second" joined by commas, the unix second its boss died. Nobody away: the save has no such key. A strict reader that throws
    /// <see cref="FormatException"/> and nothing else: a bad id or time, a lair twice, more than <see cref="Save.MaxLairs"/>. Which lairs exist and what a time in the future means is the lairs feature's (it drops what it does not know).</summary>
    static class SaveLairs
    {
        public static string Write(List<LairDeath> lairs)
        {
            if (lairs.Count > Save.MaxLairs) throw new FormatException($"save: {lairs.Count} lairs, at most {Save.MaxLairs}");
            var text = new StringBuilder();
            foreach (var d in lairs) text.Append(text.Length > 0 ? "," : "").Append(SaveText.Id(d.Lair, "lair id")).Append(' ').Append(SaveLab.Time(d.At));
            return text.ToString();
        }

        public static List<LairDeath> Read(string text)
        {
            var lairs = new List<LairDeath>();
            foreach (var entry in text.Split(','))
            {
                if (lairs.Count >= Save.MaxLairs) throw new FormatException($"save: more than {Save.MaxLairs} lairs");
                var p = entry.Split(' ');
                if (p.Length != 2) throw new FormatException($"save: lair \"{entry}\" is not \"id second\"");
                var id = SaveText.Id(p[0], "lair id");
                if (lairs.Exists(l => l.Lair == id)) throw new FormatException($"save: the lair \"{id}\" is listed twice");
                lairs.Add(new LairDeath(id, SaveLab.ReadTime(p[1])));
            }
            return lairs;
        }
    }
}
