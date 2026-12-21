using System.Collections.Generic;
using GD.App.Sim;
using GD.App.Sim.Tests;
using GD.Core.Sim;
using GD.Features.Fit.Sim;
using NUnit.Framework;

namespace GD.Features.Fit.Tests
{
    /// <summary>Fit's part of the save (docs/design/12-save.md → Loading): the setups load made to fit today's data and the copies owned, and save back.</summary>
    public class FitSaveTests
    {
        static List<Placed> Loaded(SaveData save)
        {
            var sim = NewGame.Create(1, AppSimTests.RepoData(), out var player, save, 0);
            return FitFeature.Of(sim.World.Find<Fitted>().Get(player), "nano");
        }

        [Test]
        public void AFittingThatNoLongerFitsIsDroppedAndTheRestIsKept()
        {
            var save = new SaveData();   // the Nano: one column of 3 inner cells (0 to 2), engine slot 3, laser slot 4
            save.Stock.AddRange(new[] { new Stocked("shield", 2, 2), new Stocked("cargo", 1, 1), new Stocked("thruster", 1, 1), new Stocked("generator", 1, 1), new Stocked("warp", 1, 1), new Stocked("shield", 9, 1) });
            save.Setups.Add(new ShipSetup
            {
                Ship = "nano",
                Fitting = new List<Placed>
                {
                    new Placed("shield", 2, 0),      // M2 is 1 x 2: cells 0 and 1
                    new Placed("shield", 2, 1),      // cells 1 and 2: over the first one
                    new Placed("cargo", 1, 2),
                    new Placed("warp", 1, 2),        // a module the data does not have
                    new Placed("shield", 9, 2),      // a mark the data does not have
                    new Placed("thruster", 1, 3),
                    new Placed("generator", 1, 4),   // an inner module in the laser slot
                    new Placed("laser", 1, 4),       // no copy owned
                },
            });
            var kept = Loaded(save);
            Assert.That(kept, Is.EqualTo(new[] { new Placed("shield", 2, 0), new Placed("cargo", 1, 2), new Placed("thruster", 1, 3) }));
        }

        [Test]
        public void ASetupSavesBackAndAnEmptyOneIsNoSetup()
        {
            var save = new SaveData();
            save.Stock.Add(new Stocked("shield", 1, 1));
            save.Setups.Add(new ShipSetup { Ship = "nano", Fitting = new List<Placed> { new Placed("shield", 1, 1) } });
            save.Setups.Add(new ShipSetup { Ship = "micro" });
            var sim = NewGame.Create(1, AppSimTests.RepoData(), out var player, save, 0);
            sim.Step(2);
            var saved = GameSave.Capture(sim, player, save, 0);
            Assert.That(saved.Setups.Count, Is.EqualTo(1));
            Assert.That(saved.Setups[0].Fitting, Is.EqualTo(new[] { new Placed("shield", 1, 1) }));
            Assert.That(sim.World.Stats.Get(player).Shield, Is.GreaterThan(0), "the loaded fitting works: no start kit replaced it");
        }
    }
}
