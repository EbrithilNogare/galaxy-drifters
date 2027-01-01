using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using GD.Data;

namespace GD.Core.Sim
{
    /// <summary>A number the game counts for the achievements, as the save keeps it.</summary>
    public readonly struct SavedCount
    {
        public readonly string Id;
        public readonly int N;

        public SavedCount(string id, int n) { Id = id; N = n; }
    }

    /// <summary>The achievements as the save keeps them (docs/design/12-save.md → Achievements, version 5): the ids earned and every number counted so far (only those above zero). Which ids exist is the
    /// achievements feature's to check when it loads (what it does not know it leaves out of the game and writes back), as the missions feature does.</summary>
    public sealed class AchievementsSave
    {
        /// <summary>Room for the game's 26 achievements, the six kinds that are full and 28 counters with some to spare (a data check keeps the lists inside; a save that is full of long ids still fits the cap, SaveSizeTests).</summary>
        public const int MaxGot = 40, MaxCounts = 32;
        public List<string> Got = new List<string>();
        public List<SavedCount> Counts = new List<SavedCount>();
    }

    /// <summary>The achievements part of a save: short strings, a strict reader that throws <see cref="FormatException"/> and nothing else. Earned: ids joined by spaces; counted: "id n" joined by commas.</summary>
    static class SaveAchievements
    {
        public static Json Write(AchievementsSave a)
        {
            if (a.Got.Count > AchievementsSave.MaxGot) throw new FormatException($"save: {a.Got.Count} achievements earned, at most {AchievementsSave.MaxGot}");
            if (a.Counts.Count > AchievementsSave.MaxCounts) throw new FormatException($"save: {a.Counts.Count} counted numbers, at most {AchievementsSave.MaxCounts}");
            var got = new StringBuilder();
            foreach (var id in a.Got) got.Append(got.Length > 0 ? " " : "").Append(SaveText.Id(id, "achievement id"));
            var counts = new StringBuilder();
            foreach (var c in a.Counts)
                counts.Append(counts.Length > 0 ? "," : "").Append(SaveText.Id(c.Id, "counter id")).Append(' ').Append(SaveText.Number(c.N, 0, SaveText.MaxSingle, "counted number").ToString(CultureInfo.InvariantCulture));
            return Json.Obj().Add("got", Json.Of(got.ToString())).Add("n", Json.Of(counts.ToString()));
        }

        public static AchievementsSave Read(Json ach)
        {
            ach.Expect(JsonKind.Object);
            var a = new AchievementsSave();
            var got = ach.Need("got").AsString();
            if (got.Length > 0)
                foreach (var id in got.Split(' '))
                {
                    if (a.Got.Count >= AchievementsSave.MaxGot) throw new FormatException($"save: more than {AchievementsSave.MaxGot} achievements earned");
                    if (a.Got.Contains(SaveText.Id(id, "achievement id"))) throw new FormatException($"save: achievement \"{id}\" is earned twice");
                    a.Got.Add(id);
                }
            var counts = ach.Need("n").AsString();
            if (counts.Length > 0)
                foreach (var text in counts.Split(','))
                {
                    if (a.Counts.Count >= AchievementsSave.MaxCounts) throw new FormatException($"save: more than {AchievementsSave.MaxCounts} counted numbers");
                    var p = text.Split(' ');
                    if (p.Length != 2) throw new FormatException($"save: counted number \"{text}\" is not \"id n\"");
                    if (p[1].Length == 0 || p[1].Length > 10 || !int.TryParse(p[1], NumberStyles.None, CultureInfo.InvariantCulture, out var n)) throw new FormatException($"save: \"{p[1]}\" is not a whole number");
                    a.Counts.Add(new SavedCount(SaveText.Id(p[0], "counter id"), SaveText.Number(n, 0, SaveText.MaxSingle, "counted number")));
                }
            return a;
        }
    }
}
