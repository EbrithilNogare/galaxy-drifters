using System.Linq;
using GD.App.Sim;
using GD.App.Sim.Tests;
using GD.Core.Sim;
using GD.Features.Achievements.Sim;
using NUnit.Framework;

namespace GD.Features.Achievements.Tests
{
    /// <summary>The pilot's log: minutes played and cells flown, counted like every other number and kept in the save; a save from before them starts at 0.</summary>
    public class LogbookTests
    {
        static Simulation Game(out int player, Vec2 speed)
        {
            var sim = new Simulation(1, new Logbook(), new AchievementsSystem(AppSimTests.RepoData()), new Motion());
            player = sim.World.Create();
            sim.World.Ships.Set(player, new Ship { Class = "nano" });
            var body = Body.At(Vec2.Zero);
            body.Vel = speed;
            sim.World.Bodies.Set(player, body);
            return sim;
        }

        static int Count(Simulation sim, int player, string counter)
        {
            var a = sim.World.Find<Achieved>().Get(player);
            return a.Counts[System.Array.IndexOf(a.Ids, counter)];
        }

        [Test]
        public void AMinutePlayedCountsOneAndAShipThatStandsFliesNothing()
        {
            var sim = Game(out var player, Vec2.Zero);
            sim.Step(Logbook.MinuteTicks);   // the first tick only gives the ship its counters
            Assert.That(Count(sim, player, "minutes"), Is.Zero);
            sim.Step(1);
            Assert.That(Count(sim, player, "minutes"), Is.EqualTo(1));
            sim.Step(2 * Logbook.MinuteTicks);
            Assert.That(Count(sim, player, "minutes"), Is.EqualTo(3));
            Assert.That(Count(sim, player, "flown"), Is.Zero);
        }

        [Test]
        public void TheWayFlownIsCountedInCellsWhateverTheDirection()
        {
            var sim = Game(out var player, new Vec2(-6f, 8f));   // 10 cells a second
            sim.Step(Simulation.TickRate * 61);
            Assert.That(Count(sim, player, "flown"), Is.EqualTo(600));
        }

        [Test]
        public void TimeAndDistanceDoNotMoveTheAchievementsScreen()
        {
            var sim = Game(out var player, new Vec2(10f, 0f));
            sim.Step(Logbook.MinuteTicks + 2);
            Assert.That(Count(sim, player, "minutes"), Is.EqualTo(1));
            Assert.That(sim.World.Find<Achieved>().Get(player).Touched, Is.EqualTo(-1), "no achievement asks for them");
        }

        [Test]
        public void TheSaveKeepsThemAndAnOlderSaveStartsAtZero()
        {
            var data = AppSimTests.RepoData();
            var save = new SaveData { Flying = StartKit.Of(data).Ship };
            save.Ships[0].Id = save.Flying;
            save.Achievements = new AchievementsSave();
            save.Achievements.Counts.Add(new SavedCount("kills", 4));
            var sim = NewGame.Create(1, data, out var player, save, 0);
            Assert.That((Count(sim, player, "kills"), Count(sim, player, "minutes"), Count(sim, player, "flown")), Is.EqualTo((4, 0, 0)));
            sim.Step(Logbook.MinuteTicks + 1);
            var kept = GameSave.Capture(sim, player, save, 0).Achievements.Counts;
            Assert.That(kept.Single(c => c.Id == "minutes").N, Is.EqualTo(1));
        }
    }
}
