using GD.App.Sim;
using GD.App.Sim.Tests;
using GD.Core.Sim;
using GD.Features.Mining.Sim;
using NUnit.Framework;

namespace GD.Features.Mining.Tests
{
    /// <summary>Mining's part of the save: the ores of the cargo list go into the hold and come back out; the other places of the list are not Mining's.</summary>
    public class MiningSaveTests
    {
        [Test]
        public void TheHoldLoadsItsOresAndLeavesTheRestOfTheCargo()
        {
            var data = AppSimTests.RepoData();
            var save = new SaveData();
            var resources = data.Get(Resource.Topic());
            for (int i = 0; i < resources.Count; i++) save.Cargo.Add(i + 1);
            var sim = NewGame.Create(1, data, out var player, save, 0);
            var hold = sim.World.Find<Hold>().Get(player);
            Assert.That(hold.Items.Of("iron"), Is.EqualTo(1), "iron is the first resource");
            sim.Step(2);
            hold.Items.Add("iron", Save.MaxCount);   // mined past the limit
            var saved = GameSave.Capture(sim, player, save, 0);
            Assert.That(saved.Cargo[0], Is.EqualTo(Save.MaxCount));
            for (int i = 0; i < resources.Count; i++)
                if (resources[i].Src != Resource.Asteroid) Assert.That(saved.Cargo[i], Is.EqualTo(i + 1), resources[i].Id);
            Assert.DoesNotThrow(() => Save.Write(saved, GameSave.Rules(data)));
        }
    }
}
