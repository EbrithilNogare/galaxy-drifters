using GD.App.Sim;
using GD.App.Sim.Tests;
using GD.Core.Sim;
using GD.Features.Trade.Sim;
using NUnit.Framework;

namespace GD.Features.Trade.Tests
{
    /// <summary>Selling a number of one ore.</summary>
    public partial class TradeTests
    {
        [Test]
        public void SomePiecesOfAnOreSellAndABadAmountDoesNot()
        {
            var sim = Game(out var player);
            Dock(sim, player, true);
            var hold = sim.World.Find<Hold>().Get(player).Items;
            hold.Add("iron", 50); hold.Add("copper", 120);
            Do(sim, TradeFeature.SellOf("copper", 100), player);
            Assert.That((hold.Of("copper"), hold.Of("iron"), Purse(sim, player).Lode), Is.EqualTo((20, 50, 700)));
            foreach (var bad in new[] { "copper:21", "copper:0", "copper:-5", "copper:x", "copper:", "copper:1:1", "copper:99999999999" })
            {
                Do(sim, TradeFeature.Sell + ":" + bad, player);
                Assert.That((hold.Of("copper"), Purse(sim, player).Lode), Is.EqualTo((20, 700)), bad);
                Assert.That(Purse(sim, player).Message, Is.Not.Null, bad);
            }
            Do(sim, TradeFeature.SellOf("copper", 20), player);
            Assert.That((hold.Of("copper"), Purse(sim, player).Lode), Is.EqualTo((0, 740)));
        }

        [TestCase(5)] [TestCase(10)] [TestCase(33)]
        public void PieceByPiecePaysAsMuchAsAllAtOnceWithTheSellSkill(int percent)
        {
            foreach (var ore in new[] { "iron", "aurelite", "pyrax", "nexium" })
            {
                var sim = Game(out var player);
                Dock(sim, player, true);
                var perks = new Perks { Percent = new int[Perks.Ids().Length] };
                perks.Percent[(int)Perk.Sell] = percent;
                sim.World.Perks.Set(player, perks);
                var hold = sim.World.Find<Hold>().Get(player).Items;
                hold.Add(ore, 37);
                Do(sim, TradeFeature.SellOf(ore), player);
                var atOnce = Purse(sim, player).Lode;
                hold.Add(ore, 37);
                for (var i = 0; i < 37; i++) { sim.World.Perks.Set(player, perks); Do(sim, TradeFeature.SellOf(ore, 1), player); }
                Assert.That(Purse(sim, player).Lode - atOnce, Is.EqualTo(atOnce - 500), ore);
            }
        }
    }
}
