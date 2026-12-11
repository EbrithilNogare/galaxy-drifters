using GD.App.Sim;
using GD.App.Sim.Tests;
using GD.Core.Sim;
using GD.Features.Trade.Sim;
using NUnit.Framework;

namespace GD.Features.Trade.Tests
{
    /// <summary>Trade: over the station the cargo sells for coins by tier (data/trade.json) and the shop's modules can be bought; anywhere else nothing happens.
    /// The Nano starts at the station's edge and 500 coins.</summary>
    public class TradeTests
    {
        static Simulation Game(out int player)
        {
            var sim = NewGame.Create(1, AppSimTests.RepoData(), out player);
            sim.Step(2);
            return sim;
        }

        static void Dock(Simulation sim, int player, bool docked) => sim.World.Bodies.Get(player) = Body.At(docked ? sim.World.Bodies.Get(2).Pos : new Vec2(0, 300));

        static void Do(Simulation sim, string type, int player)
        {
            sim.Send(new Command(type, player));
            sim.Step(2);
        }

        static ref Purse Purse(Simulation sim, int player) => ref sim.World.Find<Purse>().Get(player);

        [Test]
        public void ANewGameHasTheStartCoinsAndNothingSellsOutsideTheDock()
        {
            var sim = Game(out var player);
            Assert.That(Purse(sim, player).Coins, Is.EqualTo(500));
            sim.World.Find<Hold>().Get(player).Items.Add("iron", 100);
            Dock(sim, player, false);
            Do(sim, TradeFeature.Sell, player);
            Assert.That((Purse(sim, player).Coins, Purse(sim, player).Message), Is.EqualTo((500, "Only at a station.")));
            Assert.That(sim.World.Find<Hold>().Get(player).Items.Of("iron"), Is.EqualTo(100));
        }

        [Test]
        public void SellingPaysTheTierPriceOfEveryPieceForOneResourceOrAll()
        {
            var sim = Game(out var player);
            Dock(sim, player, true);
            var hold = sim.World.Find<Hold>().Get(player).Items;
            hold.Add("iron", 100);     // tier 1: 1 coin
            hold.Add("copper", 10);    // tier 2: 2 coins
            hold.Add("aurelite", 5);   // tier 3: 3 coins
            Do(sim, TradeFeature.SellOf("copper"), player);
            Assert.That(Purse(sim, player).Coins, Is.EqualTo(500 + 20));
            Assert.That(hold.Of("copper"), Is.EqualTo(0));
            Assert.That(hold.Of("iron"), Is.EqualTo(100), "only what was named");
            Do(sim, TradeFeature.Sell, player);
            Assert.That(Purse(sim, player).Coins, Is.EqualTo(500 + 20 + 100 + 15));
            Assert.That(hold.Total, Is.EqualTo(0));
            Do(sim, TradeFeature.Sell, player);
            Assert.That(Purse(sim, player).Message, Does.Contain("nothing to sell"));
        }

        [Test]
        public void BuyingNeedsTheCoinsAndAShopThatListsTheModuleAndPutsItInTheLocker()
        {
            var sim = Game(out var player);
            Dock(sim, player, true);
            Do(sim, TradeFeature.BuyOf("repair", 1), player);   // 300 coins
            Assert.That(Purse(sim, player).Coins, Is.EqualTo(200));
            Assert.That(Locker.Of(sim.World, player).Items.Count("repair", 1), Is.EqualTo(1));
            Do(sim, TradeFeature.BuyOf("repair", 1), player);
            Assert.That((Purse(sim, player).Coins, Purse(sim, player).Message), Is.EqualTo((200, "Not enough coins.")));
            Do(sim, TradeFeature.BuyOf("heavy", 1), player);
            Assert.That(Purse(sim, player).Message, Does.Contain("not sold here"), "the shop is a short tier 1 list");
            Do(sim, TradeFeature.BuyOf("shield", 2), player);
            Assert.That(Purse(sim, player).Message, Does.Contain("not sold here"));
        }

        [Test]
        public void ASpareModuleSellsBackForTheSellShareAndOneOnTheShipDoesNot()
        {
            var sim = Game(out var player);
            Dock(sim, player, true);
            Do(sim, TradeFeature.ResellOf("shield", 1), player);
            Assert.That((Purse(sim, player).Coins, Purse(sim, player).Message), Is.EqualTo((500, "You have none to spare: take it out of the ship first.")));
            Do(sim, TradeFeature.BuyOf("repair", 1), player);   // 300
            Do(sim, TradeFeature.ResellOf("repair", 1), player);   // half of 300
            Assert.That(Purse(sim, player).Coins, Is.EqualTo(200 + 150));
            Assert.That(Locker.Of(sim.World, player).Items.Count("repair", 1), Is.EqualTo(0));
            Do(sim, TradeFeature.ResellOf("repair", 1), player);
            Assert.That(Purse(sim, player).Coins, Is.EqualTo(350), "it is gone: no second payment");
        }
    }
}
