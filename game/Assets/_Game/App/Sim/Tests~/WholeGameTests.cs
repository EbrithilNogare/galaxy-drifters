using GD.Core.Sim;
using GD.Features.Lab.Sim;
using GD.Features.Trade.Sim;
using NUnit.Framework;

namespace GD.App.Sim.Tests
{
    /// <summary>Where the features meet through Core's types, in the whole game (the features' own tests never use each other): the lab pays its upgrades from the lode that Trade keeps in the purse.</summary>
    public class WholeGameTests
    {
        static Simulation Ready(out int player, int lode)
        {
            var sim = NewGame.Create(1, AppSimTests.RepoData(), out player);
            sim.Step(2);
            sim.Send(new Command(LabFeature.AwayOf(3 * 3600), player));   // three hours of gas in Sol, a frontier system (x1.2): helium 108
            sim.Step(2);
            sim.World.Find<Purse>().Get(player).Lode = lode;
            sim.Step(2);
            return sim;
        }

        [Test]
        public void ALabUpgradeReallyTakesItsLodeOffThePurse()
        {
            var sim = Ready(out var player, 2250);
            sim.Send(new Command(LabFeature.UpgradeOf("helium"), player));   // 50 helium and 1250 lode
            sim.Step(3);
            var room = LabFeature.RoomOf(sim.World, player);
            Assert.That(room.UpPart, Is.GreaterThanOrEqualTo(0), room.Message);
            Assert.That(sim.World.Find<Purse>().Get(player).Lode, Is.EqualTo(1000), "taken once, not twice, not zero times");
            Assert.That(sim.World.Find<Wallet>().Get(player).Lode, Is.EqualTo(1000), "the wallet follows the purse");
            sim.Step(60);
            Assert.That(sim.World.Find<Purse>().Get(player).Lode, Is.EqualTo(1000));
        }

        [Test]
        public void AnUpgradeThatTheLodeDoNotCoverTakesNothing()
        {
            var sim = Ready(out var player, 1249);
            sim.Send(new Command(LabFeature.UpgradeOf("helium"), player));
            sim.Step(3);
            var room = LabFeature.RoomOf(sim.World, player);
            Assert.That((room.UpPart, room.Message), Is.EqualTo((-1, "Not enough Lode.")));
            Assert.That(sim.World.Find<Purse>().Get(player).Lode, Is.EqualTo(1249));
            Assert.That(room.Units(room.Plan.PartOf("helium")), Is.EqualTo(108 + 10), "and no gas either");
        }
    }
}
