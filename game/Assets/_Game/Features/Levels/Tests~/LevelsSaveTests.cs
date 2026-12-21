using GD.App.Sim;
using GD.App.Sim.Tests;
using GD.Core.Sim;
using GD.Features.Levels.Sim;
using NUnit.Framework;

namespace GD.Features.Levels.Tests
{
    /// <summary>Levels' part of the save (docs/design/12-save.md → Loading): the level comes from the XP, and the XP stops short of a level the save cannot hold.</summary>
    public class LevelsSaveTests
    {
        static int PerLevel() => LevelTuning.Of(AppSimTests.RepoData()).PerLevel;   // data/levels.json

        static Simulation Loaded(SaveData save, out int player) => NewGame.Create(1, AppSimTests.RepoData(), out player, save, 0);

        [Test]
        public void TheLevelComesFromTheXpNotFromTheSavedLevel()
        {
            var sim = Loaded(new SaveData { Xp = 3 * PerLevel(), Level = 7 }, out var player);
            Assert.That(sim.World.Find<Experience>().Get(player).Level, Is.EqualTo(3));
            Assert.That(sim.World.Find<Rank>().Get(player).Level, Is.EqualTo(3), "the lab and Trade read it before the first tick is over");
            Assert.That(GameSave.Capture(sim, player, null, 0).Level, Is.EqualTo(3));
        }

        [Test]
        public void XpStopsAtTheHighestLevelASaveHolds()
        {
            var sim = Loaded(new SaveData { Xp = Save.MaxSingle, Level = Save.MaxLevel }, out var player);
            var most = (long)PerLevel() * Save.MaxLevel * (Save.MaxLevel + 1) / 2 - 1;
            Assert.That(sim.World.Find<Experience>().Get(player).Xp, Is.EqualTo(most));
            Assert.That(sim.World.Find<Experience>().Get(player).Level, Is.EqualTo(Save.MaxLevel));
            sim.Send(new Command(LevelsFeature.Grant, player, new Vec2(1000, 0)));
            sim.Step(2);
            Assert.That((sim.World.Find<Experience>().Get(player).Xp, sim.World.Find<Experience>().Get(player).Level), Is.EqualTo((most, Save.MaxLevel)));
            Assert.DoesNotThrow(() => Save.Write(GameSave.Capture(sim, player, null, 0), GameSave.Rules(AppSimTests.RepoData())));
        }
    }
}
