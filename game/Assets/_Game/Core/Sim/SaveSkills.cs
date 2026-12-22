using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace GD.Core.Sim
{
    /// <summary>The skills as the save keeps them (docs/design/12-save.md → Skills, version 13): the skills learned and what gave a point once (a boss, a mission), as ids, and how often all points were taken back.
    /// Which ids exist is the skills feature's to check when it loads.</summary>
    public sealed class SkillsSave
    {
        public const int MaxSkills = 128, MaxGivers = 64, MaxResets = 1000;
        public List<string> Learned = new List<string>(), Givers = new List<string>();
        public int Resets;

        public bool IsEmpty => Learned.Count == 0 && Givers.Count == 0 && Resets == 0;
    }

    /// <summary>The skills part of a save, one text: "skill skill,giver giver,resets". No key when there is nothing. A strict reader that throws <see cref="FormatException"/> and nothing else.</summary>
    static class SaveSkills
    {
        public static string Write(SkillsSave s) =>
            Ids(s.Learned, SkillsSave.MaxSkills, "skills") + "," + Ids(s.Givers, SkillsSave.MaxGivers, "skill point givers") + ","
            + SaveText.Number(s.Resets, 0, SkillsSave.MaxResets, "skill resets").ToString(CultureInfo.InvariantCulture);

        public static SkillsSave Read(string text)
        {
            var p = text.Split(',');
            if (p.Length != 3) throw new FormatException("save: skills is not \"skills,givers,resets\"");
            if (p[2].Length == 0 || p[2].Length > 4 || (p[2].Length > 1 && p[2][0] == '0') || !int.TryParse(p[2], NumberStyles.None, CultureInfo.InvariantCulture, out var resets))
                throw new FormatException($"save: skill resets: \"{p[2]}\" is not a plain number");
            return new SkillsSave
            {
                Learned = ReadIds(p[0], SkillsSave.MaxSkills, "skills"), Givers = ReadIds(p[1], SkillsSave.MaxGivers, "skill point givers"),
                Resets = SaveText.Number(resets, 0, SkillsSave.MaxResets, "skill resets"),
            };
        }

        static string Ids(List<string> ids, int max, string what)
        {
            if (ids.Count > max) throw new FormatException($"save: {ids.Count} {what}, at most {max}");
            var text = new StringBuilder();
            foreach (var id in ids) text.Append(text.Length > 0 ? " " : "").Append(SaveText.Id(id, what));
            return text.ToString();
        }

        static List<string> ReadIds(string text, int max, string what)
        {
            var ids = new List<string>();
            if (text.Length == 0) return ids;
            var seen = new HashSet<string>();
            foreach (var id in text.Split(' '))
            {
                if (ids.Count == max) throw new FormatException($"save: more than {max} {what}");
                if (!seen.Add(SaveText.Id(id, what))) throw new FormatException($"save: {what} lists \"{id}\" twice");
                ids.Add(id);
            }
            return ids;
        }
    }
}
