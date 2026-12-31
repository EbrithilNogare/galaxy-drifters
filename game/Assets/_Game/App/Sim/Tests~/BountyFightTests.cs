using System;
using System.Linq;
using GD.Data;
using GD.Features.Lairs.Sim;
using NUnit.Framework;

namespace GD.App.Sim.Tests
{
    /// <summary>The strength of the five named bounties (docs/design/08-progress.md → Named bounties): the year plan's ship of its hour, with lasers and shields, wins standing; the ship two steps of the plan before it loses
    /// standing too (who leaves to let the shield come back may still manage, as with a lair's boss).</summary>
    public class BountyFightTests
    {
        const int Seeds = 3;
        static readonly DataSet Data = AppSimTests.RepoData();

        static LairKit Kit(string ship, int mark, int generators, int shields) => new LairKit { Ship = ship, Mark = mark, Inner = new[] { ("generator", generators), ("shield", shields) } };

        static LairPilot.Result[] Play(string bounty, LairKit kit, bool rest)
        {
            var at = Data.Get(LairPlan.Topic()).Single(p => p.Id == bounty).At;
            var home = MathF.Atan2(-at.Y, -at.X) * 180f / MathF.PI;   // it comes from the middle of the system
            var all = Enumerable.Range(1, Seeds).Select(s => new LairPilot { Rest = rest, From = home }.Fight(Data, kit, bounty, (ulong)s, 300f)).ToArray();
            TestContext.Out.WriteLine($"BOUNTY {bounty} {kit} rest={rest}: " + string.Join(" ", all.Select(a => $"{(a.Won ? "won" : "lost")} {a.Seconds:0}s left {a.Left:0.00}")));
            return all;
        }

        static readonly object[] Cases =
        {
            new object[] { "shardback", Kit("bigs", 2, 5, 15), Kit("mids", 2, 2, 8) },
            new object[] { "long-thread", Kit("bigt", 3, 4, 12), Kit("midt", 2, 4, 14) },
            new object[] { "debtor", Kit("maxs", 3, 3, 9), Kit("bigs", 2, 5, 15) },   // the Big Transporter two steps before holds and recharges more than a Max Speed: it beats The Debtor too
            new object[] { "pale-drift", Kit("maxs", 3, 3, 9), Kit("bigt", 3, 4, 12) },
            new object[] { "deaf-one", Kit("maxf", 3, 3, 9), Kit("max", 3, 4, 12) },
        };

        [TestCaseSource(nameof(Cases))]
        public void ThePlansShipWinsAndTheOneTwoStepsBeforeLoses(string bounty, object plan, object before)
        {
            var wins = Play(bounty, (LairKit)plan, false);
            Assert.That(wins.Select(r => r.Won), Is.All.True);
            Assert.That(wins.Select(r => r.Seconds), Is.All.InRange(30f, 150f));
            Assert.That(wins.Select(r => r.Left), Is.All.LessThan(0.9f), "it takes damage");
            Assert.That(Play(bounty, (LairKit)before, false).Select(r => r.Won), Is.All.False);
        }
    }
}
