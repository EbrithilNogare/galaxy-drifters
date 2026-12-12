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

        /// <summary>A Sim of Trade alone: a station, a ship standing on it, and the Core stores that the lab and Levels would write (cells, module parts, rank), made here by hand only when asked for (a negative count: no store), so Trade's tests need no other feature.</summary>
        static Simulation Shop(out int ship, int cells = -1, int cellQueued = 0, int parts = -1, int level = 0)
        {
            var sim = new Simulation(1, new TradeSystem(AppSimTests.RepoData()));
            var station = sim.World.Create();
            sim.World.Bodies.Set(station, Body.At(Vec2.Zero));
            sim.World.Docks.Set(station, new Dock { Radius = 10, Name = "Earth Station" });
            ship = sim.World.Create();
            sim.World.Ships.Set(ship, new Ship { Class = "nano" });
            sim.World.Bodies.Set(ship, Body.At(Vec2.Zero));
            if (cells >= 0) sim.World.AddStore<Cells>(Cells.Hash, Cells.State).Set(ship, new Cells { Count = cells, Max = 4, Queued = cellQueued });
            if (parts >= 0) sim.World.AddStore<ModuleParts>(ModuleParts.Hash, ModuleParts.State).Set(ship, new ModuleParts { Count = parts, Max = 99 });
            if (level > 0) sim.World.AddStore<Rank>(Rank.Hash).Set(ship, new Rank { Level = level });
            sim.Step();
            return sim;
        }

        static Cells CellsOf(Simulation sim, int ship) => sim.World.Find<Cells>().Get(ship);

        static int PartsOf(Simulation sim, int ship) => sim.World.Find<ModuleParts>().Get(ship).Count;

        [Test]
        public void AFuelCellCostsTheCellPriceAndNeedsRoomInTheCellStore()
        {
            var sim = Shop(out var ship, cells: 0);
            Do(sim, TradeFeature.Cell, ship);
            Assert.That((Purse(sim, ship).Coins, CellsOf(sim, ship).Count), Is.EqualTo((450, 1)));
            for (var i = 0; i < 3; i++) Do(sim, TradeFeature.Cell, ship);
            Assert.That((Purse(sim, ship).Coins, CellsOf(sim, ship).Count), Is.EqualTo((300, 4)));
            Do(sim, TradeFeature.Cell, ship);
            Assert.That((Purse(sim, ship).Coins, Purse(sim, ship).Message, CellsOf(sim, ship).Count), Is.EqualTo((300, "The cell store is full.", 4)), "full: nothing is bought");
            sim.World.Bodies.Get(ship) = Body.At(new Vec2(0, 300));
            Do(sim, TradeFeature.Cell, ship);
            Assert.That(Purse(sim, ship).Message, Is.EqualTo("Only at a station."));
        }

        [Test]
        public void AFuelCellNeedsTheCoinsAndAJobInTheQueueTakesItsPlaceInTheStore()
        {
            var sim = Shop(out var ship, cells: 0, cellQueued: 3);
            Purse(sim, ship).Coins = 49;
            Do(sim, TradeFeature.Cell, ship);
            Assert.That((Purse(sim, ship).Coins, Purse(sim, ship).Message, CellsOf(sim, ship).Count), Is.EqualTo((49, "Not enough coins.", 0)));
            Purse(sim, ship).Coins = 500;
            Do(sim, TradeFeature.Cell, ship);
            Assert.That(CellsOf(sim, ship).Count, Is.EqualTo(1), "1 in the store and 3 in the queue make 4: it is full");
            Do(sim, TradeFeature.Cell, ship);
            Assert.That((Purse(sim, ship).Message, CellsOf(sim, ship).Count), Is.EqualTo(("The cell store is full.", 1)), "the jobs in the queue take the place of the cells they will make");
        }

        [Test]
        public void WithoutTheLabNoFuelCellIsSoldAndNoModuleWithPartsEither()
        {
            var sim = Shop(out var ship);
            Do(sim, TradeFeature.Cell, ship);
            Assert.That((Purse(sim, ship).Coins, Purse(sim, ship).Message), Is.EqualTo((500, "You have no store for fuel cells.")));
            Do(sim, TradeFeature.BuyOf("cargo", 3), ship);
            Assert.That(Purse(sim, ship).Message, Is.EqualTo("Needs level 18."), "level 1 without Levels");
            var high = Shop(out var other, level: 18);
            Purse(high, other).Coins = 100000;
            Do(high, TradeFeature.BuyOf("cargo", 3), other);
            Assert.That((Purse(high, other).Coins, Purse(high, other).Message), Is.EqualTo((100000, "Not enough module parts.")), "no module parts store: M3 is not for sale");
        }

        [Test]
        public void AnM3ModuleNeedsTheLevelTwoModulePartsAndTheCoins()
        {
            var sim = Shop(out var ship, parts: 5, level: 1);
            Purse(sim, ship).Coins = 100000;
            Do(sim, TradeFeature.BuyOf("cargo", 3), ship);
            Assert.That((Purse(sim, ship).Message, PartsOf(sim, ship)), Is.EqualTo(("Needs level 18.", 5)), "the level comes first: nothing is taken");
            sim.World.Find<Rank>().Get(ship).Level = 18;
            var before = Purse(sim, ship).Coins;
            Do(sim, TradeFeature.BuyOf("cargo", 3), ship);
            Assert.That(Purse(sim, ship).Message, Is.Null);
            Assert.That(PartsOf(sim, ship), Is.EqualTo(3), "2 module parts taken");
            Assert.That(before - Purse(sim, ship).Coins, Is.GreaterThan(0));
            Assert.That(Locker.Of(sim.World, ship).Items.Count("cargo", 3), Is.EqualTo(1));
            Do(sim, TradeFeature.BuyOf("cargo", 3), ship);
            Do(sim, TradeFeature.BuyOf("cargo", 3), ship);
            Assert.That((Purse(sim, ship).Message, PartsOf(sim, ship), Locker.Of(sim.World, ship).Items.Count("cargo", 3)), Is.EqualTo(("Not enough module parts.", 1, 2)));
            Do(sim, TradeFeature.BuyOf("repair", 3), ship);
            Assert.That(Purse(sim, ship).Message, Does.Contain("not sold here"), "the M3 list has no Repair Bot");
        }

        [Test]
        public void AnM3ModuleNeedsCoinsToo()
        {
            var sim = Shop(out var ship, parts: 5, level: 18);
            Do(sim, TradeFeature.BuyOf("shield", 3), ship);
            Assert.That((Purse(sim, ship).Message, PartsOf(sim, ship)), Is.EqualTo(("Not enough coins.", 5)), "nothing is taken when the coins are short");
        }

        [Test]
        public void TheWalletNeverTakesThePurseBelowZero()
        {
            var sim = Shop(out var ship);
            sim.World.Find<Wallet>().Get(ship).Spent = 700;   // more than the 500 coins there are (a spender that forgot TryPay)
            sim.Step();
            Assert.That(Purse(sim, ship).Coins, Is.EqualTo(0), "clamped at 0, never negative");
        }

        /// <summary>Stands in for a feature that spends coins before Trade runs in the tick (the lab): pays <see cref="Pay"/> from Core's <see cref="Wallet"/>.</summary>
        sealed class Spender : ISystem
        {
            public int Pay, Ship;
            public bool Paid;
            public void Tick(Simulation sim)
            {
                if (Pay == 0) return;
                Paid = sim.World.Find<Wallet>().Get(Ship).TryPay(Pay);
                Pay = 0;
            }
        }

        [Test]
        public void CoinsSpentFromTheWalletBeforeTradeRunsComeOffThePurseAndTheWalletFollowsThePurse()
        {
            var spender = new Spender();
            var sim = new Simulation(1, spender, new TradeSystem(AppSimTests.RepoData()));
            var ship = spender.Ship = sim.World.Create();
            sim.World.Ships.Set(ship, new Ship { Class = "nano" });
            sim.World.Bodies.Set(ship, Body.At(Vec2.Zero));
            sim.Step();
            Assert.That(sim.World.Find<Wallet>().Get(ship), Is.EqualTo(new Wallet { Coins = 500, Spent = 0 }), "Trade publishes the purse");
            spender.Pay = 200;
            sim.Step();
            Assert.That((spender.Paid, Purse(sim, ship).Coins, sim.World.Find<Wallet>().Get(ship)), Is.EqualTo((true, 300, new Wallet { Coins = 300 })));
            spender.Pay = 301;
            sim.Step();
            Assert.That((spender.Paid, Purse(sim, ship).Coins), Is.EqualTo((false, 300)), "more than there is: nothing is paid");
            spender.Pay = 100;
            sim.Step(2);
            Assert.That((Purse(sim, ship).Coins, sim.World.Find<Wallet>().Get(ship).Coins), Is.EqualTo((200, 200)), "paid once, not again");
            Assert.That(new Wallet { Coins = 5 }.TryPay(-1), Is.False);
        }
    }
}
