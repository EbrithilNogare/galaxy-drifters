using System.Linq;
using GD.Data;
using NUnit.Framework;

namespace GD.App.Sim.Tests
{
    /// <summary>The Auditor's strength against the ships of his hour in the year plan (h175, level 3 modules), flown by <see cref="LairPilot"/> out of the middle of the system: standing or with rests, his clerks shot first or left alone. The table is in the test output (AUD lines).</summary>
    public class AuditorFightTests
    {
        const int Seeds = 5;
        static readonly DataSet Data = AppSimTests.RepoData();
        static LairKit Kit(string ship, int generators, int shields) => new LairKit { Ship = ship, Mark = 3, Inner = new[] { ("generator", generators), ("shield", shields) } };
        static readonly LairKit Max = Kit("max", 3, 9);

        static LairPilot.Result[] Play(LairKit kit, bool rest, bool onlyBoss, float most = 600f)
        {
            var all = Enumerable.Range(1, Seeds).AsParallel().AsOrdered().Select(s => new LairPilot { Rest = rest, OnlyBoss = onlyBoss, Clear = 54f, From = 290f }.Fight(Data, kit, "auditor", (ulong)s, most)).ToArray();
            TestContext.Out.WriteLine($"AUD {kit} rest={rest} onlyBoss={onlyBoss}: {all.Count(a => a.Won)}/{Seeds}, " + string.Join(" | ", all.Select(a => $"{(a.Won ? "won" : "lost")} {a.Seconds:0}s shooting {a.Shooting:0} left {a.Left:0.00} passes {a.Passes}")));
            return all;
        }

        [Test]
        public void AMaxThatNeverLeavesLosesWhomeverItShootsFirst()
        {
            Assert.That(Play(Max, false, false).Count(r => r.Won), Is.Zero);
            Assert.That(Play(Max, false, true).Count(r => r.Won), Is.Zero);
        }

        [Test]
        public void WithAFewRestsItWinsAndShootingTheClerksIsFasterButNotTheOnlyWay()
        {
            var clears = Play(Max, true, false);
            var ignores = Play(Max, true, true);
            Assert.That((clears.Count(r => r.Won), ignores.Count(r => r.Won)), Is.EqualTo((Seeds, Seeds)));
            Assert.That(clears.Average(r => r.Shooting), Is.InRange(45f, 65f), "the plan's seconds of shooting");
            Assert.That(clears.Max(r => r.Passes), Is.LessThanOrEqualTo(3));
            Assert.That(ignores.Average(r => r.Seconds), Is.InRange(1.2f * clears.Average(r => r.Seconds), 2f * clears.Average(r => r.Seconds)), "the whole fight, rests counted: a fast Max shoots about as long either way, but must leave more often");
        }

        [Test]
        public void ABigSpeedLosesEitherWay()
        {
            foreach (var rest in new[] { false, true }) Assert.That(Play(Kit("bigs", 1, 3), rest, false, 1200f).Count(r => r.Won), Is.Zero);
        }

        [Test]
        public void AMaxWithFewerShieldsNeedsManyRests()
        {
            var few = Play(Kit("max", 2, 6), true, false);
            Assert.That(few.Count(r => r.Won), Is.GreaterThanOrEqualTo(Seeds - 1));
            Assert.That(few.Min(r => r.Passes), Is.GreaterThan(4));
        }
    }
}
