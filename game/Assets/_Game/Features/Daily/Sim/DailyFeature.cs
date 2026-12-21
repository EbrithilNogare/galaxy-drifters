using System.Globalization;
using GD.Core.Sim;
using GD.Data;

namespace GD.Features.Daily.Sim
{
    /// <summary>The daily reward (docs/design/08-progress.md → Daily reward, decisions 2026-12-19): Antimatter that rises each calendar day to day 7 (data/daily.json), then stays. The Sim keeps no clock: the View sends the player's own
    /// calendar day as a command (<see cref="DayOf"/>, whole days since 1 January 1970 by the local clock) on every start and when midnight passes, and the rules decide from the numbers. A reward comes on the first start of a calendar day after
    /// the day the game began, once the first main mission is done (the event named by data/daily.json <c>unlockEvent</c> is seen; before it the reward waits for the next start after it); it waits to be <see cref="Take"/>n;
    /// taking it on the day after the last one taken climbs the row, any other gap (a day missed, or a day the reward was shown and not taken) goes back to day 1; a clock set back (a day before the latest seen) changes nothing.
    /// Its lines in App/Sim/FeatureList.cs are <see cref="Topics"/> and <see cref="Systems"/>; its View is DailyView. Antimatter is paid through Core's <see cref="Antimatter.Give"/>.</summary>
    public static class DailyFeature
    {
        /// <summary>The View says what calendar day it is: type <c>daily.day:&lt;n&gt;</c> (use <see cref="DayOf"/>). Entity = the ship.</summary>
        public const string Day = "daily.day";
        /// <summary>Take the reward that waits: <c>daily.take</c>. Once a day: a second press finds nothing waiting.</summary>
        public const string Take = "daily.take";
        /// <summary>Debug tool: <c>debug.nextday</c> is the next calendar day (and the first mission counts as done, so a build can be tried at once). The days it skipped stay skipped until <see cref="DebugReset"/> or a restart of the game.</summary>
        public const string DebugNextDay = "debug.nextday";
        /// <summary>Debug tool: <c>debug.dailyreset</c> forgets the days and the streak (the first mission stays done): the next report is a first start again.</summary>
        public const string DebugReset = "debug.dailyreset";
        /// <summary>A reward was taken: entity = the ship, other = the Antimatter it gave, value = its place in the row (1 = day 1).</summary>
        public const string Taken = "daily.taken";

        /// <summary>The strip the player sees: seven days (the last amount goes on after it).</summary>
        public const int Days = 7;

        public static string DayOf(long day) => Day + ":" + day.ToString(CultureInfo.InvariantCulture);

        public static Topic[] Topics() => new Topic[] { DailyTuning.Topic() };

        public static ISystem[] Systems(DataSet data) => new ISystem[] { new DailySystem(data) };

        /// <summary>The state of the ship, or null when nothing has been reported to it yet (a game that never saw a start).</summary>
        public static DailyState? Of(World world, int entity)
        {
            var store = world.Find<DailyState>();
            return store != null && store.Has(entity) ? store.Get(entity) : (DailyState?)null;
        }
    }

    /// <summary>data/daily.json (one entry, "default"): the Antimatter of each of the <see cref="DailyFeature.Days"/> days, and the event that says the first main mission is done.</summary>
    public sealed class DailyTuning : IEntry
    {
        public const string Default = "default";

        public string Id { get; }
        /// <summary>The Antimatter of day 1 to 7; a later day gives the last.</summary>
        public int[] Amounts { get; }
        /// <summary>The event type (<c>mission.done</c>) after which the reward may come; empty: there is nothing to wait for.</summary>
        public string UnlockEvent { get; }

        public DailyTuning(Fields f)
        {
            Id = f.String("id"); Amounts = f.Ints("amounts"); UnlockEvent = f.String("unlockEvent");
            if (Amounts.Length != DailyFeature.Days) throw f.Bad("amounts", $"has {Amounts.Length} numbers, the strip has {DailyFeature.Days} days");
            foreach (var a in Amounts) if (a < 1 || a > GD.Core.Sim.Save.MaxSingle) throw f.Bad("amounts", $"has {a}, each day gives 1 to {GD.Core.Sim.Save.MaxSingle}");
            if (UnlockEvent.Length > 48) throw f.Bad("unlockEvent", $"is \"{UnlockEvent}\", must be 0 to 48 characters (empty: no wait for a mission)");
        }

        public static Topic<DailyTuning> Topic() => new Topic<DailyTuning>("daily", f => new DailyTuning(f));

        public static DailyTuning Of(DataSet data)
        {
            foreach (var e in data.Get(Topic())) if (e.Id == Default) return e;
            throw new DataException(new[] { "daily.json: no entry \"default\"" });
        }

        /// <summary>What day <paramref name="place"/> (1 = the first) of the row gives: the last amount from day 7 on.</summary>
        public int AmountOf(int place) => Amounts[System.Math.Min(System.Math.Max(place, 1), Amounts.Length) - 1];
    }

    /// <summary>What a ship's player has seen of the daily reward: the days (calendar day numbers; 0 = none) first and latest reported, the day the last reward was taken and its place in the row, whether today's waits, and whether the
    /// first main mission is done. <see cref="Skew"/> and <see cref="Real"/> belong to the Debug tool only (days skipped; the latest day the View really reported) and are not saved. A new game has none of it, and the default hashes as nothing.</summary>
    public struct DailyState
    {
        public int Born, Seen, Taken, Streak, Skew, Real;
        public bool Waiting, Unlocked;

        /// <summary>The place in the row of the reward that waits or would come next: the day after the one taken climbs, any other gap starts again at 1.</summary>
        public readonly int Next => Taken > 0 && Seen - Taken == 1 ? System.Math.Min(Streak + 1, DailySave.MaxDay) : 1;

        public readonly bool IsDefault => Born == 0 && Seen == 0 && Taken == 0 && Streak == 0 && Skew == 0 && Real == 0 && !Waiting && !Unlocked;

        internal static ulong Hash(ulong h, in DailyState d)
        {
            if (d.IsDefault) return h;
            h = SimHash.Mix(h, 0x4441494C59ul);
            h = SimHash.Mix(SimHash.Mix(SimHash.Mix(h, (ulong)(uint)d.Born), (ulong)(uint)d.Seen), (ulong)(uint)d.Taken);
            h = SimHash.Mix(SimHash.Mix(h, (ulong)(uint)d.Streak), (ulong)(uint)(d.Skew * 7 + d.Real));
            return SimHash.Mix(h, (d.Waiting ? 1ul : 0ul) | (d.Unlocked ? 2ul : 0ul));
        }

        internal static void State(in DailyState d, Json e) => e.Add("daily", Json.Obj().Add("born", Json.Of(d.Born)).Add("seen", Json.Of(d.Seen)).Add("taken", Json.Of(d.Taken)).Add("streak", Json.Of(d.Streak))
            .Add("waiting", Json.Of(d.Waiting)).Add("unlocked", Json.Of(d.Unlocked)).Add("next", Json.Of(d.Next)));
    }
}
