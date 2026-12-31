using System;
using System.Collections.Generic;
using System.Text;

namespace GD.Core.Sim
{
    /// <summary>The bounties as the save keeps them (docs/design/12-save.md → Bounties, version 17): the ids taken and not yet won, and the ids won. Which bounties exist is the game's to know.</summary>
    public sealed class BountiesSave
    {
        public const int MaxBounties = 16;
        public List<string> Taken = new List<string>(), Won = new List<string>();

        public bool IsEmpty => Taken.Count == 0 && Won.Count == 0;
    }

    /// <summary>The bounties part of a save, one text: "taken taken,won won". No key when there is nothing. A strict reader that throws <see cref="FormatException"/> and nothing else: a bad id, an id twice (also one both taken
    /// and won), more than <see cref="BountiesSave.MaxBounties"/> of either.</summary>
    static class SaveBounties
    {
        public static string Write(BountiesSave b) => Ids(b.Taken, "bounties taken") + "," + Ids(b.Won, "bounties won");

        public static BountiesSave Read(string text)
        {
            var p = text.Split(',');
            if (p.Length != 2) throw new FormatException("save: bounties is not \"taken,won\"");
            var seen = new HashSet<string>();
            return new BountiesSave { Taken = ReadIds(p[0], seen), Won = ReadIds(p[1], seen) };
        }

        static string Ids(List<string> ids, string what)
        {
            if (ids.Count > BountiesSave.MaxBounties) throw new FormatException($"save: {ids.Count} {what}, at most {BountiesSave.MaxBounties}");
            var text = new StringBuilder();
            foreach (var id in ids) text.Append(text.Length > 0 ? " " : "").Append(SaveText.Id(id, what));
            return text.ToString();
        }

        static List<string> ReadIds(string text, HashSet<string> seen)
        {
            var ids = new List<string>();
            if (text.Length == 0) return ids;
            foreach (var id in text.Split(' '))
            {
                if (ids.Count == BountiesSave.MaxBounties) throw new FormatException($"save: more than {BountiesSave.MaxBounties} bounties");
                if (!seen.Add(SaveText.Id(id, "bounty id"))) throw new FormatException($"save: the bounty \"{id}\" is listed twice");
                ids.Add(id);
            }
            return ids;
        }
    }
}
