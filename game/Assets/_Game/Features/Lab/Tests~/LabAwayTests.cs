using GD.App.Sim;
using GD.Core.Sim;
using NUnit.Framework;
using static GD.Features.Lab.Tests.LabKit;

namespace GD.Features.Lab.Tests
{
    /// <summary>The lab in a game started from a save: the time since the save's <c>t</c> runs through it, at most the data's offline hours, none when the clock went back.</summary>
    public class LabAwayTests
    {
        const long Now = 1_800_000_000;

        /// <summary>A game saved <paramref name="hoursAway"/> hours before <see cref="Now"/>, started again at <see cref="Now"/>: its lab, as text.</summary>
        static string LabAfter(long hoursAway)
        {
            var data = Repo();
            var played = NewGame.Create(1, data, out var p);
            played.Step(2);
            var save = GameSave.Capture(played, p, null, Now - hoursAway * 3600);
            var sim = NewGame.Create(1, data, out var player, save, Now);
            var rules = GameSave.Rules(data);
            return Save.Write(new SaveData { Lab = GameSave.Capture(sim, player, save, Now).Lab }, rules);
        }

        [Test]
        public void TheTimeAwayStopsAtTheOfflineHours()
        {
            var hours = Plan().OfflineHours;
            Assert.That(LabAfter(100), Is.EqualTo(LabAfter(hours)), "100 hours away count as the offline hours");
            Assert.That(LabAfter(1), Is.Not.EqualTo(LabAfter(hours)), "an hour away is less");
            Assert.That(LabAfter(1), Is.Not.EqualTo(LabAfter(0)), "an hour away is something");
            Assert.That(LabAfter(-5), Is.EqualTo(LabAfter(0)), "a clock that went back runs no time");
        }

        [Test]
        public void TheTimeAwayIsRememberedForTheScreenButNotInTheHash()
        {
            var room = new GD.Features.Lab.Sim.LabRoom(Plan());
            var twin = new GD.Features.Lab.Sim.LabRoom(Plan());
            Assert.That(room.AwaySeconds, Is.EqualTo(0), "nothing away yet");
            room.Catch(3600);
            twin.Advance(3600L * Simulation.TickRate);
            Assert.That((room.AwaySeconds, room.AwayGas[0], room.AwayGas[1], room.AwayCells), Is.EqualTo((3600L, 60, 30, 0)), "an hour at Haven: the tanks' gain");
            Assert.That(room.Hash(0), Is.EqualTo(twin.Hash(0)), "what the screen remembers changes no rule");
        }

        [Test]
        public void TheNewsOfTheTimeAwayEndsWithTheFirstOrderAndWithALoad()
        {
            var room = Room();
            room.Catch(3600);
            Assert.That(room.AwayNews, Is.True);
            Run(room, "lab.craft:cell");
            Assert.That((room.AwayNews, room.AwaySeconds), Is.EqualTo((false, 0L)), "the player is back at work (even a refused order)");
            room.Catch(3600);
            room.Load(room.Export(Now));
            Assert.That(room.AwayNews, Is.False, "a loaded lab starts with no news; the load's own catch-up makes new news");
        }

        [Test]
        public void ATimeAwayThatBroughtNoWholeUnitIsNoNews()
        {
            var room = Room();
            room.Catch(3);
            Assert.That((room.AwaySeconds, room.AwayNews), Is.EqualTo((3L, false)));
        }
    }
}
