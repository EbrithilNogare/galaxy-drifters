using System.Linq;
using GD.Data;
using NUnit.Framework;

namespace GD.App.Sim.Tests
{
    /// <summary>Ullo's strength against the ships of his hour in the year plan (h140, level 3 modules), flown by <see cref="LairPilot"/>.</summary>
    public class UlloFightTests
    {
        const int Seeds = 3;
        static readonly DataSet Data = AppSimTests.RepoData();
        static LairKit Kit(string ship, int generators, int shields) => new LairKit { Ship = ship, Mark = 3, Inner = new[] { ("generator", generators), ("shield", shields) } };

        static (int wins, float seconds) Play(LairKit kit, bool rest, bool onlyBoss)
        {
            var all = Enumerable.Range(1, Seeds).Select(s => new LairPilot { Rest = rest, OnlyBoss = onlyBoss }.Fight(Data, kit, "ullo", (ulong)s, 900f)).ToArray();
            TestContext.Out.WriteLine($"ULLO {kit} rest={rest} onlyBoss={onlyBoss}: {all.Count(a => a.Won)}/{Seeds}, " + string.Join(" ", all.Select(a => $"{(a.Won ? "won" : "lost")} {a.Seconds:0}s left {a.Left:0.00} passes {a.Passes}")));
            return (all.Count(a => a.Won), all.Average(a => a.Seconds));
        }

        [Test]
        public void ABigSpeedLosesToHim() => Assert.That(Play(Kit("bigs", 1, 3), true, false).wins, Is.Zero);

        [Test]
        public void AMaxLosesStandingAndMostlyWinsWithFewShieldsWhenItLetsThemComeBack()
        {
            Assert.That(Play(Kit("max", 3, 9), false, false).wins, Is.Zero);
            Assert.That(Play(Kit("max", 2, 6), true, false).wins, Is.GreaterThanOrEqualTo(2));
        }

        [Test]
        public void WhoBurnsTheTornGelIsMuchFasterThanWhoLetsItSwimBack()
        {
            var (burnt, fast) = Play(Kit("max", 3, 9), true, false);
            var (_, slow) = Play(Kit("max", 3, 9), true, true);
            Assert.That(burnt, Is.EqualTo(Seeds));
            Assert.That(slow, Is.GreaterThan(1.4f * fast));
        }
    }
}
