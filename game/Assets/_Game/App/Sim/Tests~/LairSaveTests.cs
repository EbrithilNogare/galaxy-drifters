using System.Collections.Generic;
using System.IO;
using System.Linq;
using GD.Core.Sim;
using GD.Data;
using GD.Features.Lairs.Sim;
using NUnit.Framework;

namespace GD.App.Sim.Tests
{
    /// <summary>The bosses' deaths through the game's own save (GameSave, docs/design/12-save.md): kept over a reload and in other systems, over after the hour, and nonsense in the list does no harm.</summary>
    public class LairSaveTests
    {
        const long Now = 1_765_440_000;
        static readonly DataSet Data = AppSimTests.RepoData();
        static readonly SaveRules Rules = GameSave.Rules(Data);

        static Simulation Game(out int player, SaveData save, long now) => NewGame.Create(1, Data, out player, save, now);
        static SaveData In(string system, params LairDeath[] away) => new SaveData { System = system, Lairs = new List<LairDeath>(away) };
        static Lair Of(Simulation sim, string id) => Enumerable.Range(1, sim.World.NextId - 1).Where(sim.World.Find<Lair>().Has).Select(e => sim.World.Find<Lair>().Get(e)).Single(l => l.Id == id);
        /// <summary>Out of the game as text and into the next one, as a reload does it.</summary>
        static SaveData Reload(Simulation sim, int player, SaveData basis, long now) => Save.Read(Save.Write(GameSave.Capture(sim, player, basis, now), Rules), Rules);
        static (string, long)[] Away(SaveData d) => d.Lairs.Select(l => (l.Lair, l.At)).ToArray();

        static string Sample(string name, [System.Runtime.CompilerServices.CallerFilePath] string here = "")
        {
            var dir = new DirectoryInfo(Path.GetDirectoryName(here));
            while (!File.Exists(Path.Combine(dir.FullName, "global.json"))) dir = dir.Parent;
            return File.ReadAllText(Path.Combine(dir.FullName, "tests", "saves", name)).Trim();
        }

        [Test]
        public void ADeadBossStaysAwayOverAReloadAndTheHourPassesWhileTheGameIsClosed()
        {
            var sim = Game(out var player, In("fence"), Now);
            sim.Step(4);
            Assert.That(Reload(sim, player, null, Now).Lairs, Is.Empty, "both at home");
            sim.World.Destroy(Of(sim, "oru").Boss);
            sim.Step(60 * 30);
            var saved = Reload(sim, player, null, Now);
            Assert.That(Away(saved), Is.EqualTo(new[] { ("oru", Now + 1) }));

            var soon = Game(out _, saved, Now + 600);
            soon.Step(4);
            Assert.That((Of(soon, "oru").Boss, Of(soon, "oru").Escorts, Of(soon, "oru").Lying, Of(soon, "quiet").Boss != 0), Is.EqualTo((0, 0, 0, true)));
            Assert.That(Of(soon, "oru").Back, Is.EqualTo(50 * 60 * 30).Within(60));

            var later = Game(out _, saved, Now + 3601);
            later.Step(4);
            Assert.That((Of(later, "oru").Boss != 0, Of(later, "oru").Lying), Is.EqualTo((true, 30)), "an hour away: he is back with a whole field");
        }

        [Test]
        public void AnotherSystemCarriesTheDeathsAlong()
        {
            var basis = In("sol", new LairDeath("quiet", Now - 900));
            var sim = Game(out var player, basis, Now);
            sim.Step(30 * 60);
            var saved = Reload(sim, player, basis, Now + 60);
            Assert.That(Away(saved), Is.EqualTo(new[] { ("quiet", Now - 900) }), "to the second, however often it is saved");
            sim.Send(new Command(WallClock.At(Now + 3600), player));
            sim.Step(1);
            Assert.That(Reload(sim, player, basis, Now + 3600).Lairs, Is.Empty, "over: nothing is carried for ever");
        }

        [Test]
        public void AnUnknownLairIsDroppedAndADeathInTheFutureCountsAsOneJustNow()
        {
            foreach (var system in new[] { "sol", "fence" })
            {
                var basis = In(system, new LairDeath("atlantis", Now), new LairDeath("oru", Now + 1_000_000_000));
                var sim = Game(out var player, basis, Now);
                sim.Step(4);
                if (system == "fence") Assert.That(Of(sim, "oru").Back, Is.EqualTo(60 * 60 * 30 - 4), "one full wait, no more");
                Assert.That(Away(Reload(sim, player, basis, Now)), Is.EqualTo(new[] { ("oru", Now) }), system);
            }
        }

        [Test]
        public void AnIdleGameWithABossAwayGivesTheSameSaveAgain()
        {
            foreach (var system in new[] { "fence", "sol" })
            {
                var basis = In(system, new LairDeath("quiet", Now - 900));
                var sim = Game(out var player, basis, Now);
                sim.Step(4);
                if (system == "fence") sim.World.Destroy(Of(sim, "oru").Boss);
                sim.Step(600);
                string Text() => Save.Write(GameSave.Capture(sim, player, basis, Now), Rules);
                var first = Text();
                Assert.That(first, Does.Contain("quiet"));
                sim.Step(2);
                Assert.That(Text(), Is.EqualTo(first), system + ": nothing for the device saver to write");
                var away = Away(Reload(sim, player, basis, Now));
                for (int i = 1; i <= 20; i++) { sim.Step(450); Assert.That(Away(Reload(sim, player, basis, Now + i * 15)), Is.EqualTo(away), $"{system}, {i * 15} s later (the lab goes on, the deaths stay as they are)"); }
            }
        }

        [Test]
        public void AGameLoadedInsideALairHasItAllThereAndIsLeftAloneForThreeSeconds()
        {
            var first = Game(out _, In("fence"), Now);
            first.Step(4);
            var mine = Of(first, "oru").Mines[5];
            var sim = Game(out var player, new SaveData { System = "fence", X = mine.X + 3f, Y = mine.Y }, Now);
            sim.Step(4);
            Assert.That((Of(sim, "oru").Boss != 0, Of(sim, "oru").Escorts, Of(sim, "oru").Fuse[5], Of(sim, "oru").Blinking), Is.EqualTo((true, 4, Lair.Gone, 0)));
            Assert.That(Of(sim, "oru").Lying, Is.InRange(25, 29), "the others lie there");

            sim = Game(out player, new SaveData { System = "fence", X = -360f, Y = -400f }, Now);   // beside Oru himself
            var fighters = sim.World.Find<GD.Features.Combat.Sim.Fighter>();
            for (int i = 0; i < 90; i++)
            {
                sim.Step();
                foreach (var id in Enumerable.Range(1, sim.World.NextId - 1).Where(e => e != player && fighters.Has(e))) Assert.That((fighters.Get(id).Alert, fighters.Get(id).Angry), Is.EqualTo((0, false)), $"tick {i + 1}");
            }
            sim.Step(Simulation.Ticks(GD.Features.Combat.Sim.CombatTuning.Of(Data).AlertSeconds) + 15);
            Assert.That(Of(sim, "oru").Alarmed, Is.True, "then they are awake");

            var quiet = Of(first, "quiet").At;
            sim = Game(out _, new SaveData { System = "fence", X = quiet.X, Y = quiet.Y + 40f }, Now);
            sim.Step(4);
            Assert.That(Of(sim, "quiet").Storm, Is.EqualTo(70f), "the storm it was saved in");
        }

        [Test]
        public void ABossDestroyedByThePlayersGunsEarnsItHadAName()
        {
            var sim = LairPilot.Path.Last(k => k.Kit.Ship == "mids").Kit.Game(Data, 1, Vec2.Zero, out var player);
            sim.Step(4);
            var boss = Of(sim, "oru").Boss;
            var fighters = sim.World.Find<GD.Features.Combat.Sim.Fighter>();
            sim.World.Bodies.Get(player) = Body.At(sim.World.Bodies.Get(boss).Pos + new Vec2(0f, 14f));
            fighters.Get(boss).Shield = 0f; fighters.Get(boss).Hp = 1f;
            Assert.That(GameSave.Capture(sim, player, null, Now).Achievements.Got, Has.None.EqualTo("boss1"));
            sim.Send(new Command(GD.Features.Combat.Sim.Combat.Fire, boss));
            for (int i = 0; i < 60 && sim.World.Alive(boss); i++) sim.Step();
            Assert.That(sim.World.Alive(boss), Is.False);
            Assert.That(GameSave.Capture(sim, player, null, Now).Achievements.Got, Has.Some.EqualTo("boss1"));
        }

        [Test]
        public void TheSampleOfVersion12StartsInTheFenceWithOneBossAwayAndTheOtherBack()
        {
            var save = Save.Read(Sample("v12-lairs.json"), Rules);
            var sim = Game(out _, save, 1765433000);
            sim.Step(4);
            Assert.That((Of(sim, "oru").Boss, Of(sim, "quiet").Boss != 0), Is.EqualTo((0, true)));
        }
    }
}
