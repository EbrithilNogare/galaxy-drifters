using System.Collections.Generic;
using System.Linq;
using GD.Core.Sim;
using GD.Features.Fit.Sim;
using GD.Features.Sol.Sim;
using NUnit.Framework;

namespace GD.App.Sim.Tests
{
    /// <summary>A module that is no longer owned and stands only in a ship you do not fly: it leaves that ship too, and the game still saves (docs/design/12-save.md).</summary>
    public class GoneModuleTests
    {
        /// <summary>Over Earth Station in the Nano; the Micro in the garage has the only copies of a Shield and a Thruster.</summary>
        static Simulation Docked(out int player)
        {
            var data = AppSimTests.RepoData();
            var at = StarSystem.Find(data, "sol").Stations[0].At;
            var micro = Ships.Find(data, "micro").Shape;
            var save = new SaveData { System = "sol", X = at.X, Y = at.Y, Flying = "nano" };
            save.Ships.Add(new OwnedShip { Id = "micro", Hp = 100 });
            save.Stock.Add(new Stocked("thruster", 1, 1)); save.Stock.Add(new Stocked("shield", 1, 1)); save.Stock.Add(new Stocked("cargo", 1, 1));
            var setup = new ShipSetup { Ship = "micro" };
            setup.Fitting.Add(new Placed("shield", 1, 0)); setup.Fitting.Add(new Placed("thruster", 1, micro.Inner));
            save.Setups.Add(setup);
            var sim = NewGame.Create(1, data, out player, save, 0);
            sim.Step(3);
            return sim;
        }

        static List<string> Micro(SaveData d) => d.Setups.Where(s => s.Ship == "micro").SelectMany(s => s.Fitting).Select(p => p.Module).ToList();

        /// <summary>A pilot of version 21 in a Mili with two level 4 Heavy Lasers (tests/saves): the whole game starts with two Lasers of that level in their slots, and saves again.</summary>
        [Test]
        public void AnOldSaveWithHeavyLasersFliesWithLasersOfTheirLevel()
        {
            var data = AppSimTests.RepoData();
            var text = System.IO.File.ReadAllText(System.IO.Path.Combine(GD.Core.Sim.Tests.SaveSamples.Root(), "tests", "saves", "v21-heavy-lasers.json"));
            var sim = NewGame.Create(1, data, out var player, Save.Read(text, GameSave.Rules(data)), 0);
            sim.Step(3);
            Assert.That(FitFeature.Of(sim.World.Find<Fitted>().Get(player), "mili").Count(p => p.Module == "laser" && p.Mark == 4), Is.EqualTo(2));
            Assert.That(sim.World.Stats.Get(player).Dps, Is.EqualTo(2 * 115.2f).Within(1e-2));
            Assert.DoesNotThrow(() => Save.Write(GameSave.Capture(sim, player, null, 0), GameSave.Rules(data)));
        }

        [Test]
        public void AModuleGoneOutOfAnotherShipsFittingLeavesItAndTheGameStillSaves()
        {
            var sim = Docked(out var player);
            Assert.That(Micro(GameSave.Capture(sim, player, null, 0)), Is.EquivalentTo(new[] { "shield", "thruster" }));
            sim.World.Lockers.Get(player).Items.Add("shield", 1, -1);   // no feature takes a module back today; a save of another version may lack one
            sim.Step();
            var atOnce = GameSave.Capture(sim, player, null, 0);   // in the very tick it is gone
            Assert.DoesNotThrow(() => Save.Write(atOnce, GameSave.Rules(AppSimTests.RepoData())));
            Assert.That(sim.World.Lockers.Get(player).Items.Count("shield", 1), Is.EqualTo(0));
            sim.Step(2);
            var later = GameSave.Capture(sim, player, null, 0);
            Assert.DoesNotThrow(() => Save.Write(later, GameSave.Rules(AppSimTests.RepoData())));
            Assert.That(Micro(later), Is.EqualTo(new[] { "thruster" }), "the rest stays as it was");
            Assert.That(FitFeature.Of(sim.World.Find<Fitted>().Get(player), "micro").Select(p => p.Module), Is.EqualTo(new[] { "thruster" }), "and the Micro does not fly with it");
        }
    }
}
