using System;
using System.Collections.Generic;
using System.Text;

namespace GD.Core.Sim
{
    /// <summary>The paints owned, as the save keeps them (docs/design/12-save.md → Paints, version 8): ids joined by spaces (an empty text: none). A strict reader that throws <see cref="FormatException"/>
    /// and nothing else: a bad id, a paint twice, more than <see cref="Save.MaxPaints"/>. Which ids exist is the paints feature's to check when it loads.</summary>
    static class SavePaints
    {
        public static string Write(List<string> paints)
        {
            if (paints == null) throw new FormatException("save: the paints owned are missing");
            if (paints.Count > Save.MaxPaints) throw new FormatException($"save: {paints.Count} paints owned, at most {Save.MaxPaints}");
            var text = new StringBuilder();
            foreach (var id in paints) text.Append(text.Length > 0 ? " " : "").Append(SaveText.Id(id, "paint id"));
            return text.ToString();
        }

        public static List<string> Read(string text)
        {
            var paints = new List<string>();
            if (text.Length == 0) return paints;
            foreach (var id in text.Split(' '))
            {
                if (paints.Count >= Save.MaxPaints) throw new FormatException($"save: more than {Save.MaxPaints} paints owned");
                if (paints.Contains(SaveText.Id(id, "paint id"))) throw new FormatException($"save: paint \"{id}\" is owned twice");
                paints.Add(id);
            }
            return paints;
        }
    }
}
