using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using GD.App.Sim.Tests;
using GD.Features.Intro.Sim;
using NUnit.Framework;

namespace GD.Features.Intro.Tests
{
    public class IntroTests
    {
        static System.Collections.Generic.IReadOnlyList<FilmShot> Film() => AppSimTests.RepoData().Get(FilmShot.Topic());

        [Test]
        public void SevenShotsInAboutTwentyTwoSecondsEndingWithTheStamp()
        {
            var film = Film();
            Assert.That(film.Count, Is.EqualTo(7));
            Assert.That(film.Sum(s => s.Seconds), Is.InRange(18f, 25f));
            Assert.That(film.Last().Stamp, Is.EqualTo("APPROVED"));
            Assert.That(film.Count(s => s.Stamp != null), Is.EqualTo(1));
        }

        static System.Collections.Generic.HashSet<string> Models([CallerFilePath] string here = "")
        {
            var root = new DirectoryInfo(Path.GetDirectoryName(here));
            while (root != null && !File.Exists(Path.Combine(root.FullName, "global.json"))) root = root.Parent;
            return Directory.GetFiles(Path.Combine(root.FullName, "game", "Assets", "_Game", "Art", "Models"), "*.glb", SearchOption.AllDirectories)
                .Select(Path.GetFileNameWithoutExtension).ToHashSet();
        }

        [Test]
        public void EveryModelOfTheFilmExists()
        {
            var models = Models();
            foreach (var shot in Film())
                foreach (var thing in shot.Things)
                {
                    if (!thing.Model.StartsWith(IntroFeature.PropPrefix, System.StringComparison.Ordinal)) Assert.That(models, Does.Contain(thing.Model), shot.Id);
                    if (thing.Gun != null) Assert.That(models, Does.Contain(thing.Gun), shot.Id);
                }
        }

        [Test]
        public void EveryBeamLeavesAShipOfItsShot()
        {
            foreach (var shot in Film())
                foreach (var beam in shot.Beams)
                    Assert.That(shot.Things.Any(t => t.Model == beam.Gun && t.Gun != null), Is.True, shot.Id);
        }

        static FilmClock Clock() => new FilmClock(Film().Select(s => s.Seconds).ToArray());

        [Test]
        public void TheClockPlaysEveryShotInOrderAndEnds()
        {
            var clock = Clock();
            var cuts = 0;
            var shot = clock.Shot;
            for (var i = 0; i < 60 * 30 && !clock.Done; i++)
            {
                clock.Advance(1f / 60f);
                if (clock.Shot != shot) { Assert.That(clock.Shot, Is.EqualTo(shot + 1)); shot = clock.Shot; cuts++; }
            }
            Assert.That(clock.Done, Is.True);
            Assert.That(cuts, Is.EqualTo(clock.Shots - 1));
        }

        [Test]
        public void SkipEndsTheFilm()
        {
            var clock = Clock();
            clock.Advance(1f);
            clock.Skip();
            Assert.That(clock.Done, Is.True);
            clock.Advance(1f);
            Assert.That(clock.Shot, Is.EqualTo(0));
        }

        [TestCase(true, false, false, false, false, true, TestName = "a new game on a device")]
        [TestCase(true, false, true, false, false, false, TestName = "not twice")]
        [TestCase(true, true, false, false, false, false, TestName = "not with a save")]
        [TestCase(true, false, false, true, false, false, TestName = "not for a tool")]
        [TestCase(false, false, false, false, false, false, TestName = "not in the editor")]
        [TestCase(false, true, true, true, true, true, TestName = "asked for")]
        public void WhenItPlays(bool device, bool hasSave, bool seen, bool automated, bool asked, bool plays) =>
            Assert.That(IntroPlan.Plays(device, hasSave, seen, automated, asked), Is.EqualTo(plays));
    }
}
