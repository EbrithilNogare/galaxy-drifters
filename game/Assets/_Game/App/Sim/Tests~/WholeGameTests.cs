using GD.Core.Sim;
using GD.Features.Lab.Sim;
using GD.Features.Trade.Sim;
using NUnit.Framework;

namespace GD.App.Sim.Tests
{
    /// <summary>Where the features meet through Core's types, in the whole game (the features' own tests never use each other): the lab pays its upgrades from the coins that Trade keeps in the purse.</summary>
    public class WholeGameTests
    {
        static Simulation Ready(out int player, int coins)
        {
            var sim = NewGame.Create(1, AppSimTests.RepoData(), out player);
            sim.Step(2);
            sim.Send(new Command(LabFeature.AwayOf(3 * 3600), player));   // three hours of gas: helium 90
            sim.Step(2);
            sim.World.Find<Purse>().Get(player).Coins = coins;
            sim.Step(2);
            return sim;
        }

        [Test]
        public void ALabUpgradeReallyTakesItsCoinsOffThePurse()
        {
            var sim = Ready(out var player, 6000);
            sim.Send(new Command(LabFeature.UpgradeOf("helium"), player));   // 50 helium and 5000 coins
            sim.Step(3);
            var room = LabFeature.RoomOf(sim.World, player);
            Assert.That(room.UpPart, Is.GreaterThanOrEqualTo(0), room.Message);
            Assert.That(sim.World.Find<Purse>().Get(player).Coins, Is.EqualTo(1000), "taken once, not twice, not zero times");
            Assert.That(sim.World.Find<Wallet>().Get(player).Coins, Is.EqualTo(1000), "the wallet follows the purse");
            sim.Step(60);
            Assert.That(sim.World.Find<Purse>().Get(player).Coins, Is.EqualTo(1000));
        }

        [Test]
        public void AnUpgradeThatTheCoinsDoNotCoverTakesNothing()
        {
            var sim = Ready(out var player, 4999);
            sim.Send(new Command(LabFeature.UpgradeOf("helium"), player));
            sim.Step(3);
            var room = LabFeature.RoomOf(sim.World, player);
            Assert.That((room.UpPart, room.Message), Is.EqualTo((-1, "Not enough coins.")));
            Assert.That(sim.World.Find<Purse>().Get(player).Coins, Is.EqualTo(4999));
            Assert.That(room.Units(room.Plan.PartOf("helium")), Is.EqualTo(90), "and no gas either");
        }
    }
}
