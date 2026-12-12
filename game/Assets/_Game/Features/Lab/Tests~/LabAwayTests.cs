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
    }
}
