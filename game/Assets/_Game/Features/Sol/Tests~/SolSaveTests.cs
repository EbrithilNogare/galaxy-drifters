using GD.App.Sim;
using GD.App.Sim.Tests;
using GD.Core.Sim;
using GD.Features.Sol.Sim;
using NUnit.Framework;

namespace GD.Features.Sol.Tests
{
    /// <summary>Sol's part of the save (docs/design/12-save.md → Loading): the system it lays out, and a saved point it cannot fly from starts at its start point.</summary>
    public class SolSaveTests
    {
        static Vec2 LoadedAt(string system, float x, float y)
        {
            var sim = NewGame.Create(1, AppSimTests.RepoData(), out var player, new SaveData { System = system, X = x, Y = y }, 0);
            return sim.World.Bodies.Get(player).Pos;
        }

        [Test]
        public void ASavedPointInsideTheSystemIsWhereTheShipStarts() =>
            Assert.That(LoadedAt("sol", 12.5f, -3f), Is.EqualTo(new Vec2(12.5f, -3f)));

        [Test]
        public void AnUnknownSystemOrAPointFarOutsideStartsAtTheStartPoint()
        {
            var start = SolFeature.Home(AppSimTests.RepoData()).Start;
            Assert.That(LoadedAt("vega", 12.5f, -3f), Is.EqualTo(start), "a system this game does not lay out");
            Assert.That(LoadedAt("sol", 3e38f, 0), Is.EqualTo(start), "float steps vanish out there");
            Assert.That(LoadedAt("sol", 0, -StarSystem.Far - 1), Is.EqualTo(start));
        }

        [Test]
        public void TheSaveSaysTheSystemSolLaysOut()
        {
            var sim = NewGame.Create(1, AppSimTests.RepoData(), out var player, new SaveData { System = "vega" }, 0);
            Assert.That(GameSave.Capture(sim, player, null, 0).System, Is.EqualTo(StartKit.Of(AppSimTests.RepoData()).SystemId));
        }
    }
}
