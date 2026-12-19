using GD.App.Sim;
using GD.App.Sim.Tests;
using GD.Core.Sim;
using GD.Data;
using GD.Features.Daily.Sim;
using NUnit.Framework;

namespace GD.Features.Daily.Tests
{
    /// <summary>The daily reward (data/daily.json): Antimatter that climbs each calendar day the View reports, taken with a command; saved in version 9. The Sim here is the player, Core's Treasury, the daily system and a stand-in
    /// that says "the first main mission is done" (the event of data/daily.json): the feature knows no other feature.</summary>
    public class DailyTests
    {
        static readonly DataSet Data = AppSimTests.RepoData();
        const int D = 20000;   // a calendar day number: the first start

        sealed class Shout : ISystem
        {
            public string Say;
            public void Tick(Simulation sim) { if (Say != null) { sim.Emit(new Event(Say, 1)); Say = null; } }
        }

        static Simulation Game(out int player, out Shout shout, bool treasury = true, SaveData save = null, DataSet data = null)
        {
            data = data ?? Data;
            shout = new Shout();
            var systems = new System.Collections.Generic.List<ISystem>();
            if (treasury) systems.Add(new Treasury());
            systems.Add(shout);   // before the daily system, as Missions is in the game: it sees this tick's events
            systems.AddRange(DailyFeature.Systems(data));
            var sim = new Simulation(1, systems.ToArray());
            player = NewGame.Start(sim, data, save, 0, false);
            sim.Step(2);
            return sim;
        }

        static void Do(Simulation sim, string type, int player)
        {
            sim.Send(new Command(type, player));
            sim.Step(2);
        }

        static void Day(Simulation sim, int player, int day) => Do(sim, DailyFeature.DayOf(day), player);

        static DailyState State(Simulation sim, int player) => DailyFeature.Of(sim.World, player).Value;

        static (int, int, int, int, bool, bool) Saved(DailyState s) => (s.Born, s.Seen, s.Taken, s.Streak, s.Waiting, s.Unlocked);

        static int Antimatter(Simulation sim, int player) { var s = sim.World.Find<Antimatter>(); return s != null && s.Has(player) ? s.Get(player).Amount : 0; }

        /// <summary>A game past the first main mission whose first start was on day <see cref="D"/>.</summary>
        static Simulation Ready(out int player)
        {
            var sim = Game(out player, out var shout);
            shout.Say = "mission.done";
            sim.Step(2);
            Day(sim, player, D);
            return sim;
        }

        [Test]
        public void TheDataIsTenTwentyThirtyFortyFiftySeventyAHundredAndNamesTheMissionEvent()
        {
            var t = DailyTuning.Of(Data);
            Assert.That(t.Amounts, Is.EqualTo(new[] { 10, 20, 30, 40, 50, 70, 100 }));
            Assert.That(t.UnlockEvent, Is.EqualTo("mission.done"));
            Assert.That(t.AmountOf(7), Is.EqualTo(100));
            Assert.That(t.AmountOf(8), Is.EqualTo(100), "after day 7 the last amount goes on");
            Assert.That(t.AmountOf(400), Is.EqualTo(100));
        }

        [Test]
        public void TheFirstStartGivesNothingNotEvenOnTheDayItBegan()
        {
            var sim = Ready(out var p);
            Assert.That(State(sim, p).Waiting, Is.False);
            Day(sim, p, D);
            Assert.That(State(sim, p).Waiting, Is.False, "the same day again: still nothing");
            Do(sim, DailyFeature.Take, p);
            Assert.That(Antimatter(sim, p), Is.EqualTo(0));
        }

        [Test]
        public void TheNextDayDayOneWaitsAndTakingGivesTenOnce()
        {
            var sim = Ready(out var p);
            Day(sim, p, D + 1);
            Assert.That((State(sim, p).Waiting, State(sim, p).Next), Is.EqualTo((true, 1)));
            Assert.That(Antimatter(sim, p), Is.EqualTo(0), "waiting is not paid");
            Do(sim, DailyFeature.Take, p);
            Assert.That(Antimatter(sim, p), Is.EqualTo(10));
            Assert.That(State(sim, p).Waiting, Is.False);
            Do(sim, DailyFeature.Take, p);
            Do(sim, DailyFeature.Take, p);
            Assert.That(Antimatter(sim, p), Is.EqualTo(10), "taking again the same day gives nothing");
            Day(sim, p, D + 1);
            Assert.That(State(sim, p).Waiting, Is.False, "and the same day reported again does not bring it back");
        }

        [Test]
        public void ConsecutiveDaysClimbToDaySevenAndThenStayAtAHundred()
        {
            var sim = Ready(out var p);
            var gave = new System.Collections.Generic.List<int>();
            for (int i = 1; i <= 10; i++)
            {
                var before = Antimatter(sim, p);
                Day(sim, p, D + i);
                Do(sim, DailyFeature.Take, p);
                gave.Add(Antimatter(sim, p) - before);
            }
            Assert.That(gave, Is.EqualTo(new[] { 10, 20, 30, 40, 50, 70, 100, 100, 100, 100 }));
            Assert.That(State(sim, p).Streak, Is.EqualTo(10), "the row keeps counting; only the amount stops");
        }

        [Test]
        public void ADayWithoutPlayGoesBackToDayOne()
        {
            var sim = Ready(out var p);
            for (int i = 1; i <= 3; i++) { Day(sim, p, D + i); Do(sim, DailyFeature.Take, p); }
            Assert.That(Antimatter(sim, p), Is.EqualTo(60));
            Day(sim, p, D + 5);   // D + 4 was never played
            Assert.That(State(sim, p).Next, Is.EqualTo(1));
            Do(sim, DailyFeature.Take, p);
            Assert.That(Antimatter(sim, p), Is.EqualTo(70), "day 1 again: 10");
            Day(sim, p, D + 6);
            Assert.That(State(sim, p).Next, Is.EqualTo(2), "and it climbs from there");
        }

        [Test]
        public void ADayTheRewardWasShownAndNotTakenCountsAsNotPlayed()
        {
            var sim = Ready(out var p);
            Day(sim, p, D + 1); Do(sim, DailyFeature.Take, p);
            Day(sim, p, D + 2);   // shown, left
            Assert.That(State(sim, p).Waiting, Is.True);
            Day(sim, p, D + 3);
            Assert.That((State(sim, p).Waiting, State(sim, p).Next), Is.EqualTo((true, 1)), "day 2 was missed: back to day 1");
            Do(sim, DailyFeature.Take, p);
            Assert.That(Antimatter(sim, p), Is.EqualTo(20));
        }

        [Test]
        public void AClockSetBackGivesNothingAndChangesNothing()
        {
            var sim = Ready(out var p);
            Day(sim, p, D + 1); Do(sim, DailyFeature.Take, p);
            Day(sim, p, D + 2);
            var before = State(sim, p);
            Day(sim, p, D + 1);
            Day(sim, p, D - 30);
            Assert.That(State(sim, p), Is.EqualTo(before), "a day before the latest seen is ignored whole");
            Do(sim, DailyFeature.Take, p);
            Assert.That(Antimatter(sim, p), Is.EqualTo(30), "the reward of day 2 was waiting and is still the next one");
            Day(sim, p, D + 1);
            Day(sim, p, D + 2);
            Assert.That(State(sim, p).Waiting, Is.False, "back to the old day: that day is taken");
            Do(sim, DailyFeature.Take, p);
            Assert.That(Antimatter(sim, p), Is.EqualTo(30));
        }

        [Test]
        public void WithTheFirstMissionNotDoneTheRewardWaitsForTheNextStartAfterIt()
        {
            var sim = Game(out var p, out var shout);
            Day(sim, p, D);
            Day(sim, p, D + 1);
            Day(sim, p, D + 2);
            Assert.That(State(sim, p).Waiting, Is.False, "the tutorial is not over: no panel, however many days pass");
            Do(sim, DailyFeature.Take, p);
            Assert.That(Antimatter(sim, p), Is.EqualTo(0));
            shout.Say = "mission.done";
            sim.Step(2);
            Assert.That(State(sim, p).Waiting, Is.False, "the mission is done now, but the reward comes at the next start");
            Day(sim, p, D + 2);
            Assert.That((State(sim, p).Waiting, State(sim, p).Next), Is.EqualTo((true, 1)), "the next start: day 1, however late the mission was done");
        }

        [Test]
        public void WhereNobodyKeepsAntimatterTheRewardStaysWaiting()
        {
            var sim = Game(out var p, out var shout, treasury: false);
            shout.Say = "mission.done"; sim.Step(2);
            Day(sim, p, D); Day(sim, p, D + 1);
            Do(sim, DailyFeature.Take, p);
            Assert.That(State(sim, p).Waiting, Is.True);
        }

        [Test]
        public void ABadDayIsIgnored()
        {
            var sim = Ready(out var p);
            var before = State(sim, p);
            Do(sim, "daily.day:", p); Do(sim, "daily.day:-4", p); Do(sim, "daily.day:abc", p); Do(sim, "daily.day:0", p); Do(sim, "daily.day:99999999999", p);
            Assert.That(State(sim, p), Is.EqualTo(before));
        }

        [Test]
        public void AGameThatNeverSeesAStartHashesAsWithoutTheFeature()
        {
            var with = Game(out _, out _);
            var without = new Simulation(1, new Treasury());
            NewGame.Start(without, Data, null, 0, false);
            without.Step(2);
            Assert.That(with.Hash(), Is.EqualTo(without.Hash()));
            Assert.That(DailyFeature.Of(with.World, 1), Is.Null, "no state until something is reported");
        }

        [Test]
        public void TheSaveKeepsTheDaysTheStreakAndWhatWaitsAndOldSavesStartFresh()
        {
            var sim = Ready(out var p);
            for (int i = 1; i <= 2; i++) { Day(sim, p, D + i); Do(sim, DailyFeature.Take, p); }
            Day(sim, p, D + 3);
            var saved = GameSave.Capture(sim, p, null, 0);
            Assert.That((saved.Daily.Born, saved.Daily.Seen, saved.Daily.Taken, saved.Daily.Streak, saved.Daily.Waiting, saved.Daily.Unlocked), Is.EqualTo((D, D + 3, D + 2, 2, true, true)));
            var text = Save.Write(saved, GameSave.Rules(Data));
            var again = Save.Read(text, GameSave.Rules(Data));
            Assert.That(Save.Write(again, GameSave.Rules(Data)), Is.EqualTo(text), "byte for byte");
            var loaded = Game(out var p2, out _, save: again);
            Assert.That(Saved(State(loaded, p2)), Is.EqualTo(Saved(State(sim, p))), "the game left off where it was");
            Do(loaded, DailyFeature.Take, p2);
            Assert.That(State(loaded, p2).Streak, Is.EqualTo(3));
            Day(loaded, p2, D + 4);
            Assert.That(State(loaded, p2).Next, Is.EqualTo(4), "and the row goes on");
            var fresh = Game(out var p3, out _, save: new SaveData());
            Assert.That(State(fresh, p3).Born, Is.EqualTo(0), "a save with no days: the next start is a first start");
        }

        [Test]
        public void ASaveThatContradictsItselfIsMadeToFitNotRefused()
        {
            var save = new SaveData { Daily = new DailySave { Born = D + 9, Seen = D + 5, Taken = D + 7, Streak = 3, Waiting = true, Unlocked = false } };
            var sim = Game(out var p, out _, save: save);
            var s = State(sim, p);
            Assert.That((s.Born, s.Seen, s.Taken, s.Waiting), Is.EqualTo((D + 5, D + 5, D + 5, false)), "no day later than the latest seen; nothing waits before the first mission");
        }

        [Test]
        public void AnEmptyUnlockEventMeansNothingToWaitFor()
        {
            var files = AppSimTests.RepoFiles();
            files["daily"] = files["daily"].Replace("\"unlockEvent\": \"mission.done\"", "\"unlockEvent\": \"\"");
            var data = DataSet.Load(files, FeatureList.Topics());
            var sim = Game(out var p, out _, data: data);
            Day(sim, p, D); Day(sim, p, D + 1);
            Assert.That((State(sim, p).Waiting, State(sim, p).Next), Is.EqualTo((true, 1)), "no first mission needed");
            Do(sim, DailyFeature.Take, p);
            Assert.That(Antimatter(sim, p), Is.EqualTo(10));
        }

        [Test]
        public void TheDebugNextDayMakesTheNextRewardWaitAndResetStartsOver()
        {
            var sim = Game(out var p, out _);
            Day(sim, p, D);
            Do(sim, DailyFeature.DebugNextDay, p);
            Assert.That((State(sim, p).Waiting, State(sim, p).Next), Is.EqualTo((true, 1)), "the first mission counts as done and the day moved on");
            Do(sim, DailyFeature.Take, p);
            Do(sim, DailyFeature.DebugNextDay, p);
            Do(sim, DailyFeature.Take, p);
            Assert.That(Antimatter(sim, p), Is.EqualTo(30));
            Day(sim, p, D + 1);   // the real clock, one day on: the days skipped stay skipped
            Assert.That(State(sim, p).Seen, Is.EqualTo(D + 3));
            Do(sim, DailyFeature.DebugReset, p);
            Assert.That(State(sim, p).Born, Is.EqualTo(0));
            Day(sim, p, D);
            Do(sim, DailyFeature.DebugNextDay, p);
            Do(sim, DailyFeature.Take, p);
            Assert.That(Antimatter(sim, p), Is.EqualTo(40), "day 1 again after a reset");
        }
    }
}
