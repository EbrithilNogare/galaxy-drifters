using System;
using GD.Data;

namespace GD.Core.Sim
{
    /// <summary>The daily reward as the save keeps it (docs/design/12-save.md → Daily reward, version 9). Days are calendar day numbers of the player's own clock (whole days since 1 January 1970, local time; 0: none yet),
    /// reported by the View: <see cref="Born"/> the day the first start was seen, <see cref="Seen"/> the latest day reported, <see cref="Taken"/> the day the last reward was taken with <see cref="Streak"/> its number in the row,
    /// <see cref="Waiting"/> whether today's reward waits to be taken, <see cref="Unlocked"/> whether the first main mission is done (no reward comes before). The rules are the daily feature's; Core only keeps the numbers.</summary>
    public sealed class DailySave
    {
        /// <summary>The highest day number a save holds (about the year 4700): a save from a clock far in the future is refused.</summary>
        public const int MaxDay = 1_000_000;
        public int Born, Seen, Taken, Streak;
        public bool Waiting, Unlocked;
    }

    /// <summary>The daily part of a save: six short numbers (<c>b</c>, <c>s</c>, <c>t</c>, <c>n</c> and the flags <c>w</c>, <c>u</c> as 0 or 1), a strict reader that throws <see cref="FormatException"/> and nothing else.</summary>
    static class SaveDaily
    {
        public static Json Write(DailySave d) => Json.Obj().Add("b", Json.Of(Day(d.Born, "first day"))).Add("s", Json.Of(Day(d.Seen, "latest day"))).Add("t", Json.Of(Day(d.Taken, "day taken"))).Add("n", Json.Of(Day(d.Streak, "reward streak")))
            .Add("w", Json.Of(d.Waiting ? 1 : 0)).Add("u", Json.Of(d.Unlocked ? 1 : 0));

        public static DailySave Read(Json daily)
        {
            daily.Expect(JsonKind.Object);
            return new DailySave
            {
                Born = Day(daily.Need("b").AsInt(), "first day"), Seen = Day(daily.Need("s").AsInt(), "latest day"), Taken = Day(daily.Need("t").AsInt(), "day taken"), Streak = Day(daily.Need("n").AsInt(), "reward streak"),
                Waiting = Flag(daily.Need("w").AsInt(), "waiting"), Unlocked = Flag(daily.Need("u").AsInt(), "unlocked"),
            };
        }

        static int Day(int value, string what) => SaveText.Number(value, 0, DailySave.MaxDay, "daily " + what);

        static bool Flag(int value, string what) => SaveText.Number(value, 0, 1, "daily " + what) == 1;
    }
}
