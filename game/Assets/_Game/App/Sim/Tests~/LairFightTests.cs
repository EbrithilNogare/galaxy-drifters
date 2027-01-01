using System.Linq;
using GD.Data;
using GD.Features.Combat.Sim;
using NUnit.Framework;

namespace GD.App.Sim.Tests
{
    /// <summary>The two bosses of the Fence as fights, in the whole game: the well fitted ships of the year plan (<see cref="LairPilot.Path"/>) flown by commands into the lair, once by a pilot who stays until one side is dead and once by one who
    /// leaves to let the shield come back. The table is in the test output (LAIR lines).</summary>
    public class LairFightTests
    {
        const int Seeds = 4;

        static readonly DataSet Data = AppSimTests.RepoData();

        static LairKit Kit(string ship, string laser = "heavy") => LairPilot.Path.Last(p => p.Kit.Ship == ship && p.Kit.Laser == laser).Kit;

        static (int wins, float seconds) Play(LairKit kit, string lair, bool rest)
        {
            var all = Enumerable.Range(1, Seeds).Select(s => new LairPilot { Rest = rest }.Fight(Data, kit, lair, (ulong)s)).ToArray();
            var won = all.Where(r => r.Won).ToArray();
            var seconds = won.Select(r => r.Seconds).DefaultIfEmpty(0f).Average();
            TestContext.Out.WriteLine($"LAIR {lair,-5} {LairPilot.Path.First(p => p.Kit == kit).When,-18} {kit,-40} {(rest ? "rests " : "stands")}: {won.Length}/{Seeds} won in {seconds:0} s with {won.Select(r => r.Left).DefaultIfEmpty(0f).Average():P0} left, {all.Average(r => r.Passes):0.0} rests, {all.Average(r => r.Blown):0.0} mines");
            return (won.Length, seconds);
        }

        [Test]
        public void TheBossesAreNineAndTenRaiders()
        {
            var foes = Data.Get(Foe.Topic()).ToDictionary(f => f.Id);
            var raider = GD.Core.Sim.Ships.Find(Data, "mili").Hull + foes["mili"].Shield;
            Assert.That((foes["oru"].Hull + foes["oru"].Shield) / raider, Is.InRange(8.5f, 9.5f));
            Assert.That((foes["quiet"].Hull + foes["quiet"].Shield) / raider, Is.InRange(9.5f, 10.5f));
        }

        [TestCase("oru")]
        [TestCase("quiet")]
        public void AMiliLosesHoweverItFights(string lair)
        {
            foreach (var laser in new[] { "laser", "heavy" })
                foreach (var rest in new[] { false, true })
                    Assert.That(Play(Kit("mili", laser), lair, rest).wins, Is.EqualTo(0));
        }

        [Test]
        public void AMidSpeedLosesToOruStandingAndBeatsHimWhenItLetsItsShieldComeBack()
        {
            foreach (var laser in new[] { "laser", "heavy" }) Assert.That(Play(Kit("mids", laser), "oru", false).wins, Is.EqualTo(0), "too strong for now");
            var pulse = Play(Kit("mids", "laser"), "oru", true);
            var heavy = Play(Kit("mids"), "oru", true);
            Assert.That((pulse.wins, heavy.wins), Is.EqualTo((Seeds, Seeds)));
            Assert.That(pulse.seconds, Is.InRange(60f, 120f), "who steps out of his lance needs fewer rests than before there was one (110 to 180 s)");
            Assert.That(heavy.seconds, Is.InRange(35f, 90f));
        }

        [Test]
        public void TheQuietOneIsHarderThanOruForTheSameShip()
        {
            foreach (var laser in new[] { "laser", "heavy" })
            {
                Assert.That(Play(Kit("mids", laser), "quiet", false).wins, Is.EqualTo(0));
                var quiet = Play(Kit("mids", laser), "quiet", true);
                Assert.That(quiet.wins, Is.EqualTo(Seeds));
                Assert.That(quiet.seconds, Is.GreaterThan(Play(Kit("mids", laser), "oru", true).seconds * 1.1f));
            }
        }

        [Test]
        public void TheShipsOfHour25And47BeatBothWithoutLeaving()
        {
            foreach (var ship in new[] { "midt", "bigs" })
                foreach (var lair in new[] { "oru", "quiet" })
                    Assert.That(Play(Kit(ship), lair, false).wins, Is.EqualTo(Seeds), $"{ship} against {lair}");
        }
    }
}
