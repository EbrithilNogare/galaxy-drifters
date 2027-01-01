using System.Linq;
using GD.App.Sim;
using GD.Core.Sim;
using GD.Features.Lab.Sim;
using NUnit.Framework;
using static GD.Features.Lab.Tests.LabKit;

namespace GD.Features.Lab.Tests
{
    /// <summary>A running game that got no frames for a while (a hidden tab): the clock is told the real time again, and the lab, alone, catches up as a load after that time does.</summary>
    public class LabHiddenTests
    {
        const long Now = 1_800_000_000;

        /// <summary>A game saved at <see cref="Now"/> with two fuel cells queued.</summary>
        static SaveData Saved()
        {
            var sim = NewGame.Create(1, Repo(), out var player);
            sim.Step(2);
            var room = RoomOf(sim, player);
            Fill(room, "hydrogen", 300); Fill(room, "helium", 200);
            sim.Send(new Command(LabFeature.CraftOf("cell"), player));
            sim.Send(new Command(LabFeature.CraftOf("cell"), player));
            sim.Step();
            Assert.That(room.QueueCount, Is.EqualTo(2));
            return GameSave.Capture(sim, player, null, Now);
        }

        static Simulation Start(SaveData save, long at, out int player, out LabRoom room)
        {
            var sim = NewGame.Create(1, Repo(), out player, save, at);
            room = RoomOf(sim, player);
            return sim;
        }

        static Simulation Running(out int player, out LabRoom room)
        {
            var sim = Start(Saved(), Now, out player, out room);
            sim.Step(2);
            return sim;
        }

        static void Tell(Simulation sim, int player, long second)
        {
            sim.Send(new Command(WallClock.At(second), player));
            sim.Step();
        }

        static (string, long, long, int, int, int) All(LabRoom r) => (string.Join(",", r.Level), r.Gas[0], r.Gas[1], r.Cells, r.QueueCount, r.CraftLeft);

        [Test]
        public void TwoHoursWithoutFramesGiveTheLabWhatALoadAfterTwoHoursGives()
        {
            var save = Saved();
            var live = Start(save, Now, out var player, out var room);
            live.Step(2);
            Assert.That((room.Cells, room.QueueCount, room.AwaySeconds), Is.EqualTo((0, 2, 0L)), "nothing away yet");
            Tell(live, player, Now + 7200);
            Start(save, Now + 7200, out _, out var loaded);
            Assert.That(All(room), Is.EqualTo(All(loaded)), "to the last sub-unit of gas");
            Assert.That((room.Cells, room.QueueCount), Is.EqualTo((2, 0)), "the queue ran");
            Assert.That((room.AwaySeconds, room.AwayCells, room.AwayNews), Is.EqualTo((loaded.AwaySeconds, loaded.AwayCells, true)), "the same line of news");
            Assert.That(room.AwayGas, Is.EqualTo(loaded.AwayGas).Within(1), "whole units: the ticks the game ran itself are not away");
            Assert.That(live.Events.Items.ToArray().Count(e => e.Type == LabFeature.Finished), Is.EqualTo(1), "the screen and the dot hear of it");
            var after = All(room);
            live.Step();
            Assert.That(room.Gas[0] - after.Item2, Is.EqualTo(room.Gain(0)), "then a tick is a tick again");
        }

        [Test]
        public void LessThanAMinuteBehindWaitsUntilItIsAMinute()
        {
            var sim = Running(out var player, out var room);
            var gas = room.Gas[0];
            Tell(sim, player, Now + 50);
            Assert.That((room.Gas[0] - gas, room.AwaySeconds), Is.EqualTo((room.Gain(0), 0L)));
            Tell(sim, player, Now + 70);
            Assert.That(room.AwaySeconds, Is.EqualTo(70), "what was left over counts with what comes");
        }

        [Test]
        public void TheCatchUpStopsAtTheOfflineHours()
        {
            var save = Saved();
            var live = Start(save, Now, out var player, out var room);
            Tell(live, player, Now + 100 * 3600);
            Assert.That(room.AwaySeconds, Is.EqualTo(room.OfflineHours * 3600L));
            Start(save, Now + 100 * 3600, out _, out var loaded);
            Assert.That(room.Units(0), Is.EqualTo(loaded.Units(0)));
        }

        [Test]
        public void AClockSetBackAndForthNeverCountsTheSameTimeTwice()
        {
            var sim = Running(out var player, out var room);
            Tell(sim, player, Now + 7200);
            foreach (var second in new[] { Now - 100_000, Now + 7200 })
            {
                var gas = room.Gas[0];
                Tell(sim, player, second);
                Assert.That(room.Gas[0] - gas, Is.EqualTo(room.Gain(0)), "one tick, no more");
            }
            Tell(sim, player, Now + 10800);
            Assert.That(room.AwaySeconds, Is.EqualTo(3600).Within(1), "only the hour that is new");
        }

        [Test]
        public void AGameThatWasNeverToldTheTimeCatchesUpNothingAtTheFirstTelling()
        {
            var sim = NewGame.Create(1, Repo(), out var player);
            sim.Step(2);
            var room = RoomOf(sim, player);
            var gas = room.Gas[0];
            Tell(sim, player, Now);
            Assert.That((room.Gas[0] - gas, room.AwaySeconds), Is.EqualTo((room.Gain(0), 0L)));
        }

        [Test]
        public void ASaveMadeAfterTheClockWasSetBackDoesNotRunTheSameTimeAgain()
        {
            var sim = Running(out var player, out var room);
            Tell(sim, player, Now + 7200);
            Tell(sim, player, Now);
            var save = GameSave.Capture(sim, player, null, Now);
            Assert.That(save.Lab.Saved, Is.EqualTo(Now + 7200).Within(1), "the time the lab has worked to");
            Start(save, Now + 7200, out _, out var loaded);   // the clock is right again
            Assert.That((loaded.Units(0), loaded.AwayNews), Is.EqualTo((room.Units(0), false)));
        }

        [Test]
        public void ASaveMadeBeforeTheCatchUpAndOneMadeAfterItLoadToTheSameLab()
        {
            var sim = Running(out var player, out var room);
            var before = GameSave.Capture(sim, player, null, Now + 7200);   // the tab is back, the clock not told yet
            Assert.That(before.Lab.Saved, Is.EqualTo(Now).Within(1), "the lab is saved with the time it has worked to");
            Tell(sim, player, Now + 7200);
            var after = GameSave.Capture(sim, player, null, Now + 7200);
            Assert.That(after.Lab.Saved, Is.EqualTo(Now + 7200));
            Start(before, Now + 7200, out _, out var one);
            Start(after, Now + 7200, out _, out var two);
            Assert.That((one.Units(0), one.Units(1), one.Cells), Is.EqualTo((two.Units(0), two.Units(1), two.Cells)), "nothing lost, nothing twice");
            Assert.That(two.Units(0), Is.EqualTo(room.Units(0)), "a load adds nothing to what was caught up");
        }

        /// <summary>Less than a minute behind, and then a jump or a reload before the lab caught up: the time is not lost (found by the review, 2027-01-01).</summary>
        [Test]
        public void AGapUnderAMinuteIsNotLostByAJump()
        {
            var sim = Running(out var player, out var room);
            var gas = room.Gas[0];
            Tell(sim, player, Now + 50);
            Assert.That(room.AwaySeconds, Is.EqualTo(0), "not caught up yet");
            var save = GameSave.Capture(sim, player, null, Now + 50);
            Start(save, Now + 50, out _, out var loaded);
            Assert.That(loaded.Gas[0] - gas, Is.EqualTo(50L * Simulation.TickRate * room.Gain(0)).Within(3L * Simulation.TickRate * room.Gain(0)), "the 50 seconds count");
            Assert.That(loaded.AwayNews, Is.False, "too short for news");
        }
    }
}
