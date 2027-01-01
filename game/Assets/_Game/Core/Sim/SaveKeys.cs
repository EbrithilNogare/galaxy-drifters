using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace GD.Core.Sim
{
    /// <summary>The fight keys as the save keeps them (docs/design/12-save.md, version 23): the shot chosen and the charges of every key, in the player's own order of the bar. Which keys exist and how many charges fit is the keys feature's.</summary>
    public sealed class KeysSave
    {
        public const int MaxKeys = 24;
        public string Shot = "";
        public List<SavedCount> Held = new List<SavedCount>();

        public bool IsEmpty => Held.Count == 0;
    }

    /// <summary>The keys part of a save, one text: "shot,key n,key n". No key when there is nothing. A strict reader that throws <see cref="FormatException"/> and nothing else: a bad id or number, a key twice, more than <see cref="KeysSave.MaxKeys"/>.</summary>
    static class SaveKeys
    {
        public static string Write(KeysSave k)
        {
            if (k.Held.Count > KeysSave.MaxKeys) throw new FormatException($"save: {k.Held.Count} fight keys, at most {KeysSave.MaxKeys}");
            var text = new StringBuilder(SaveText.Id(k.Shot, "shot chosen"));
            foreach (var h in k.Held) text.Append(',').Append(SaveText.Id(h.Id, "fight key")).Append(' ').Append(SaveText.Number(h.N, 0, Save.MaxCount, "charges").ToString(CultureInfo.InvariantCulture));
            return text.ToString();
        }

        public static KeysSave Read(string text)
        {
            var parts = text.Split(',');
            if (parts.Length < 2 || parts.Length > KeysSave.MaxKeys + 1) throw new FormatException($"save: keys is not \"shot,key n\" with at most {KeysSave.MaxKeys} keys");
            var k = new KeysSave { Shot = SaveText.Id(parts[0], "shot chosen") };
            for (var i = 1; i < parts.Length; i++)
            {
                var p = parts[i].Split(' ');
                if (p.Length != 2 || p[1].Length == 0 || p[1].Length > 8 || !int.TryParse(p[1], NumberStyles.None, CultureInfo.InvariantCulture, out var n)) throw new FormatException($"save: fight key \"{parts[i]}\" is not \"id n\"");
                var id = SaveText.Id(p[0], "fight key");
                if (k.Held.Exists(h => h.Id == id)) throw new FormatException($"save: the fight key \"{id}\" is listed twice");
                k.Held.Add(new SavedCount(id, SaveText.Number(n, 0, Save.MaxCount, "charges")));
            }
            return k;
        }
    }
}
