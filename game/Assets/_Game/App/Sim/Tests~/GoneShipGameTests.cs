using System.Linq;
using GD.Core.Sim;
using NUnit.Framework;

namespace GD.App.Sim.Tests
{
    /// <summary>A save whose ship class data/ships.json does not have starts a game with a ship that flies, keeps what the player owned and goes on writing the unknown ship (docs/design/12-save.md → Loading).</summary>
    public class GoneShipGameTests
    {
        [Test]
        public void TheGameStartsInAShipThatCanFly()
        {
            var data = AppSimTests.RepoData();
            var rules = GameSave.Rules(data);
            var fresh = NewGame.Create(1, data, out var first);
            fresh.Step(2);
            var basis = GameSave.Capture(fresh, first, null, 0);
            basis.Lode = 1234;
            var free = StartKit.Of(data).Ship;
            var text = Save.Write(basis, rules).Replace("\"" + free + "\"", "\"ghost\"");

            var save = Save.Read(text, rules);
            var sim = NewGame.Create(1, data, out var player, save, 0);
            sim.Step(2);

            Assert.That(sim.World.Ships.Get(player).Class, Is.EqualTo(free));
            Assert.That(sim.World.Stats.Get(player).Speed, Is.GreaterThan(0f), "an engine is fitted");
            Assert.That(save.Notes, Is.Not.Empty);
            var saved = GameSave.Capture(sim, player, save, 0);
            Assert.That((saved.Lode, saved.Stock.Count), Is.EqualTo((1234, basis.Stock.Count)));
            var next = Save.Read(Save.Write(saved, rules), rules);
            var again = NewGame.Create(1, data, out var second, next, 0);
            again.Step(2);
            var last = GameSave.Capture(again, second, next, 0);
            Assert.That((last.KeptShips.Single().Id, last.KeptSetups.Single().Ship), Is.EqualTo(("ghost", "ghost")), "still there after two games");
            Assert.That(last.KeptSetups.Single().Fit, Is.EqualTo(save.KeptSetups.Single().Fit));
            Assert.That(last.Ships.Select(s => s.Id), Does.Not.Contain("ghost"), "not a ship of the game");
        }
    }
}
