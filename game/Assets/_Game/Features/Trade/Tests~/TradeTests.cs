using GD.App.Sim;
using GD.App.Sim.Tests;
using GD.Core.Sim;
using GD.Features.Trade.Sim;
using NUnit.Framework;

namespace GD.Features.Trade.Tests
{
    /// <summary>Trade: over the station the cargo sells for lode by tier (data/trade.json) and the shop's modules can be bought; anywhere else nothing happens.
    /// The Nano starts at the station's edge and 500 lode.</summary>
    public partial class TradeTests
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
        public void ANewGameHasTheStartLodeAndNothingSellsOutsideTheDock()
        {
            var sim = Game(out var player);
            Assert.That(Purse(sim, player).Lode, Is.EqualTo(500));
            sim.World.Find<Hold>().Get(player).Items.Add("iron", 100);
            Dock(sim, player, false);
            Do(sim, TradeFeature.Sell, player);
            Assert.That((Purse(sim, player).Lode, Purse(sim, player).Message), Is.EqualTo((500, "Only at a station.")));
            Assert.That(sim.World.Find<Hold>().Get(player).Items.Of("iron"), Is.EqualTo(100));
        }

        [Test]
        public void SellingPaysTheTierPriceOfEveryPieceForOneResourceOrAll()
        {
            var sim = Game(out var player);
            Dock(sim, player, true);
            var hold = sim.World.Find<Hold>().Get(player).Items;
            hold.Add("iron", 100);     // tier 1: 1 coin
            hold.Add("copper", 10);    // tier 2: 2 lode
            hold.Add("aurelite", 5);   // tier 3: 3 lode
            Do(sim, TradeFeature.SellOf("copper"), player);
            Assert.That(Purse(sim, player).Lode, Is.EqualTo(500 + 20));
            Assert.That(hold.Of("copper"), Is.EqualTo(0));
            Assert.That(hold.Of("iron"), Is.EqualTo(100), "only what was named");
            Do(sim, TradeFeature.Sell, player);
            Assert.That(Purse(sim, player).Lode, Is.EqualTo(500 + 20 + 100 + 15));
            Assert.That(hold.Total, Is.EqualTo(0));
            Do(sim, TradeFeature.Sell, player);
            Assert.That(Purse(sim, player).Message, Does.Contain("nothing to sell"));
        }

        [Test]
        public void BuyingNeedsTheLodeAndAShopThatListsTheModuleAndPutsItInTheLocker()
        {
            var sim = Game(out var player);
            Dock(sim, player, true);
            Do(sim, TradeFeature.BuyOf("repair", 1), player);   // 300 lode
            Assert.That(Purse(sim, player).Lode, Is.EqualTo(200));
            Assert.That(Locker.Of(sim.World, player).Items.Count("repair", 1), Is.EqualTo(1));
            Do(sim, TradeFeature.BuyOf("repair", 1), player);
            Assert.That((Purse(sim, player).Lode, Purse(sim, player).Message), Is.EqualTo((200, "Not enough lode.")));
            Do(sim, TradeFeature.BuyOf("repair", 3), player);
            Assert.That(Purse(sim, player).Message, Does.Contain("not sold here"), "Earth sells Repair Bot at M1 only");
            Do(sim, TradeFeature.BuyOf("shield", 4), player);
            Assert.That(Purse(sim, player).Message, Does.Contain("not sold here"), "M4 is sold nowhere");
        }

        [Test]
        public void ASpareModuleSellsBackForTheSellShareAndOneOnTheShipDoesNot()
        {
            var sim = Game(out var player);
            Dock(sim, player, true);
            Do(sim, TradeFeature.ResellOf("shield", 1), player);
            Assert.That((Purse(sim, player).Lode, Purse(sim, player).Message), Is.EqualTo((500, "You have none to spare: take it out of the ship first.")));
            Do(sim, TradeFeature.BuyOf("repair", 1), player);   // 300
            Do(sim, TradeFeature.ResellOf("repair", 1), player);   // half of 300
            Assert.That(Purse(sim, player).Lode, Is.EqualTo(200 + 150));
            Assert.That(Locker.Of(sim.World, player).Items.Count("repair", 1), Is.EqualTo(0));
            Do(sim, TradeFeature.ResellOf("repair", 1), player);
            Assert.That(Purse(sim, player).Lode, Is.EqualTo(350), "it is gone: no second payment");
        }

        /// <summary>The shop of "Earth Station" as the tests of M3 want it: Cargo and Shield at M3, the rest at M1 (no real station sells either at M3).</summary>
        static GD.Data.DataSet M3Hall()
        {
            var files = AppSimTests.RepoFiles();
            var items = new[] { ("thruster", 1), ("cargo", 3), ("shield", 3), ("generator", 1), ("laser", 1), ("heavy", 1), ("repair", 1), ("pickup", 1) };
            files["shops"] = "[{ \"id\": \"earth\", \"station\": \"Earth Station\", \"items\": [" + string.Join(", ", System.Linq.Enumerable.Select(items, i => "{ \"module\": \"" + i.Item1 + "\", \"mark\": " + i.Item2 + " }")) + "] }]";
            return GD.Data.DataSet.Load(files, FeatureList.Topics());
        }

        /// <summary>A Sim of Trade alone: a station, a ship standing on it, and the Core stores that the lab and Levels would write (cells, module parts, rank), made here by hand only when asked for (a negative count: no store), so Trade's tests need no other feature.</summary>
        static Simulation Shop(out int ship, int cells = -1, int cellQueued = 0, int parts = -1, int level = 0, bool m3 = false)
        {
            var sim = new Simulation(1, new TradeSystem(m3 ? M3Hall() : AppSimTests.RepoData()));
            var station = sim.World.Create();
            sim.World.Bodies.Set(station, Body.At(Vec2.Zero));
            sim.World.Docks.Set(station, new Dock { Radius = 10, Name = "Earth Station" });
            ship = sim.World.Create();
            sim.World.Ships.Set(ship, new Ship { Class = "nano" });
            sim.World.Bodies.Set(ship, Body.At(Vec2.Zero));
            if (cells >= 0) sim.World.AddStore<Cells>(Cells.Hash, Cells.State).Set(ship, new Cells { Count = cells, Max = 4, Queued = cellQueued });
            if (parts >= 0) sim.World.AddStore<ModuleParts>(ModuleParts.Hash, ModuleParts.State).Set(ship, new ModuleParts { Count = parts, Max = 99 });
            if (level > 0) sim.World.AddStore<Rank>(Rank.Hash).Set(ship, new Rank { Level = level });
            var ids = new System.Collections.Generic.List<string>();
            var salvageIds = new System.Collections.Generic.List<string>();
            foreach (var r in AppSimTests.RepoData().Get(Resource.Topic())) (r.Src == Resource.Salvage ? salvageIds : ids).Add(r.Id);
            sim.World.AddStore<Hold>(Hold.Hash).Set(ship, new Hold { Items = new Stock(ids.ToArray()), Capacity = 9999 });   // what Mining's cargo and Combat's salvage would be
            sim.World.AddStore<Salvage>(Salvage.Hash).Set(ship, new Salvage { Items = new Stock(salvageIds.ToArray()) });
            sim.Step();
            return sim;
        }

        static (Stock hold, Stock salvage) Stocks(Simulation sim, int ship) => (sim.World.Find<Hold>().Get(ship).Items, sim.World.Find<Salvage>().Get(ship).Items);

        static Cells CellsOf(Simulation sim, int ship) => sim.World.Find<Cells>().Get(ship);

        static int PartsOf(Simulation sim, int ship) => sim.World.Find<ModuleParts>().Get(ship).Count;

        [Test]
        public void AFuelCellCostsTheCellPriceAndNeedsRoomInTheCellStore()
        {
            var sim = Shop(out var ship, cells: 0);
            Do(sim, TradeFeature.Cell, ship);
            Assert.That((Purse(sim, ship).Lode, CellsOf(sim, ship).Count), Is.EqualTo((450, 1)));
            for (var i = 0; i < 3; i++) Do(sim, TradeFeature.Cell, ship);
            Assert.That((Purse(sim, ship).Lode, CellsOf(sim, ship).Count), Is.EqualTo((300, 4)));
            Do(sim, TradeFeature.Cell, ship);
            Assert.That((Purse(sim, ship).Lode, Purse(sim, ship).Message, CellsOf(sim, ship).Count), Is.EqualTo((300, "The cell store is full.", 4)), "full: nothing is bought");
            sim.World.Bodies.Get(ship) = Body.At(new Vec2(0, 300));
            Do(sim, TradeFeature.Cell, ship);
            Assert.That(Purse(sim, ship).Message, Is.EqualTo("Only at a station."));
        }

        [Test]
        public void AFuelCellNeedsTheLodeAndAJobInTheQueueTakesItsPlaceInTheStore()
        {
            var sim = Shop(out var ship, cells: 0, cellQueued: 3);
            Purse(sim, ship).Lode = 49;
            Do(sim, TradeFeature.Cell, ship);
            Assert.That((Purse(sim, ship).Lode, Purse(sim, ship).Message, CellsOf(sim, ship).Count), Is.EqualTo((49, "Not enough lode.", 0)));
            Purse(sim, ship).Lode = 500;
            Do(sim, TradeFeature.Cell, ship);
            Assert.That(CellsOf(sim, ship).Count, Is.EqualTo(1), "1 in the store and 3 in the queue make 4: it is full");
            Do(sim, TradeFeature.Cell, ship);
            Assert.That((Purse(sim, ship).Message, CellsOf(sim, ship).Count), Is.EqualTo(("The cell store is full.", 1)), "the jobs in the queue take the place of the cells they will make");
        }

        [Test]
        public void WithoutTheLabNoFuelCellIsSoldAndNoModuleWithPartsEither()
        {
            var sim = Shop(out var ship, m3: true);
            Do(sim, TradeFeature.Cell, ship);
            Assert.That((Purse(sim, ship).Lode, Purse(sim, ship).Message), Is.EqualTo((500, "You have no store for fuel cells.")));
            Do(sim, TradeFeature.BuyOf("cargo", 3), ship);
            Assert.That(Purse(sim, ship).Message, Is.EqualTo("Needs level 18."), "level 1 without Levels");
            var high = Shop(out var other, level: 18, m3: true);
            Purse(high, other).Lode = 100000;
            Do(high, TradeFeature.BuyOf("cargo", 3), other);
            Assert.That((Purse(high, other).Lode, Purse(high, other).Message), Is.EqualTo((100000, "Not enough module parts.")), "no module parts store: M3 is not for sale");
        }

        [Test]
        public void AnM3ModuleNeedsTheLevelTwoModulePartsAndTheLode()
        {
            var sim = Shop(out var ship, parts: 5, level: 1, m3: true);
            Purse(sim, ship).Lode = 100000;
            Do(sim, TradeFeature.BuyOf("cargo", 3), ship);
            Assert.That((Purse(sim, ship).Message, PartsOf(sim, ship)), Is.EqualTo(("Needs level 18.", 5)), "the level comes first: nothing is taken");
            sim.World.Find<Rank>().Get(ship).Level = 18;
            Stocks(sim, ship).hold.Add("titanium", 200); Stocks(sim, ship).salvage.Add("scrap", 10);   // the M3 Cargo's ore and salvage
            var before = Purse(sim, ship).Lode;
            Do(sim, TradeFeature.BuyOf("cargo", 3), ship);
            Assert.That(Purse(sim, ship).Message, Is.Null);
            Assert.That(PartsOf(sim, ship), Is.EqualTo(3), "2 module parts taken");
            Assert.That(before - Purse(sim, ship).Lode, Is.GreaterThan(0));
            Assert.That(Locker.Of(sim.World, ship).Items.Count("cargo", 3), Is.EqualTo(1));
            Stocks(sim, ship).hold.Add("titanium", 400); Stocks(sim, ship).salvage.Add("scrap", 20);
            Do(sim, TradeFeature.BuyOf("cargo", 3), ship);
            Do(sim, TradeFeature.BuyOf("cargo", 3), ship);
            Assert.That((Purse(sim, ship).Message, PartsOf(sim, ship), Locker.Of(sim.World, ship).Items.Count("cargo", 3)), Is.EqualTo(("Not enough module parts.", 1, 2)));
            Do(sim, TradeFeature.BuyOf("repair", 3), ship);
            Assert.That(Purse(sim, ship).Message, Does.Contain("not sold here"), "the M3 list has no Repair Bot");
        }

        [Test]
        public void AnM3ModuleNeedsLodeToo()
        {
            var sim = Shop(out var ship, parts: 5, level: 18, m3: true);
            Stocks(sim, ship).hold.Add("cryonite", 200);
            Do(sim, TradeFeature.BuyOf("shield", 3), ship);
            Assert.That((Purse(sim, ship).Message, PartsOf(sim, ship)), Is.EqualTo(("Not enough lode.", 5)), "nothing is taken when the lode are short");
        }

        [Test]
        public void AnM3AndAnM4ModuleCostTheOreFromTheCargoAndTheSalvageToo()
        {
            var sim = Shop(out var ship, parts: 20, level: 42, m3: true);
            Purse(sim, ship).Lode = 10000000;
            var (hold, salvage) = Stocks(sim, ship);
            hold.Add("titanium", 150);   // the M3 Cargo needs 200 Titanium and 10 Scrap
            Do(sim, TradeFeature.BuyOf("cargo", 3), ship);
            Assert.That((Purse(sim, ship).Message, hold.Of("titanium"), PartsOf(sim, ship)), Is.EqualTo(("Missing 50 Titanium, 10 Scrap.", 150, 20)), "it says what is missing and takes nothing");
            hold.Add("titanium", 60); salvage.Add("scrap", 4);
            Do(sim, TradeFeature.BuyOf("cargo", 3), ship);
            Assert.That(Purse(sim, ship).Message, Is.EqualTo("Missing 6 Scrap."));
            salvage.Add("scrap", 6);
            var lode = Purse(sim, ship).Lode;
            Do(sim, TradeFeature.BuyOf("cargo", 3), ship);
            Assert.That((Purse(sim, ship).Message, hold.Of("titanium"), salvage.Of("scrap"), PartsOf(sim, ship), lode - Purse(sim, ship).Lode > 0), Is.EqualTo(((string)null, 10, 0, 18, true)), "bought: the ore, the salvage, 2 parts and the lode are taken");
            Assert.That(Locker.Of(sim.World, ship).Items.Count("cargo", 3), Is.EqualTo(1));
            var m4 = ModuleKind.Find(AppSimTests.RepoData(), "cargo");
            Assert.That(m4.Needs(4), Is.EquivalentTo(new[] { ("titanium", 400), ("core", 10) }), "M4: more ore and the Flux Cores");
            Assert.That(ModuleCosts.Missing(AppSimTests.RepoData(), sim.World, ship, m4, 2), Is.Empty, "M1 and M2 cost no ore");
            var missing = ModuleCosts.Missing(AppSimTests.RepoData(), sim.World, ship, m4, 4);
            Assert.That(ModuleCosts.Words(missing), Is.EqualTo("Missing 390 Titanium, 10 Flux Core"), "10 Titanium are left of the M3 purchase");
        }

        [Test]
        public void AModuleCostThatIsNotAWholePositiveAmountOfOreOrSalvageOnAKnownMarkIsRefusedWhenTheDataLoads()
        {
            foreach (var (from, to, words) in new[] { ("{\"cryonite\":200}", "{\"cryonite\":-1}", "-1"), ("{\"cryonite\":200}", "{\"cryonite\":0}", "0"), ("{\"cryonite\":200}", "{\"cryonite\":0.5}", "0.5"),
                ("{\"cryonite\":200}", "{\"cryonite\":1e10}", "whole number"), ("\"3\":{\"cryonite\":200}", "\"three\":{\"cryonite\":200}", "mark number"), ("\"3\":{\"cryonite\":200}", "\"12\":{\"cryonite\":200}", "mark number"), ("{\"cryonite\":200}", "{\"cryonite\":200.5}", "whole number") })
            {
                var files = AppSimTests.RepoFiles();
                Assert.That(files["modules"], Does.Contain(from));
                files["modules"] = files["modules"].Replace(from, to);
                var e = Assert.Throws<GD.Data.DataException>(() => GD.Data.DataSet.Load(files, FeatureList.Topics()), to);
                Assert.That(e.Message, Does.Contain("modules.json").And.Contain("shield").And.Contain(words), to);
            }
            var drop = AppSimTests.RepoFiles();
            drop["modules"] = drop["modules"].Replace("{\"cryonite\":200}", "{\"teeth\":200}");
            var no = Assert.Throws<GD.Data.DataException>(() => new Simulation(1, new TradeSystem(GD.Data.DataSet.Load(drop, FeatureList.Topics()))));
            Assert.That(no.Message, Does.Contain("alien drop"), "no store holds a drop, so it could never be bought");
        }

        [Test]
        public void TheWalletNeverTakesThePurseBelowZero()
        {
            var sim = Shop(out var ship);
            sim.World.Find<Wallet>().Get(ship).Spent = 700;   // more than the 500 lode there are (a spender that forgot TryPay)
            sim.Step();
            Assert.That(Purse(sim, ship).Lode, Is.EqualTo(0), "clamped at 0, never negative");
        }

        /// <summary>Stands in for a feature that spends lode before Trade runs in the tick (the lab): pays <see cref="Pay"/> from Core's <see cref="Wallet"/>.</summary>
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
        public void LodeSpentFromTheWalletBeforeTradeRunsComeOffThePurseAndTheWalletFollowsThePurse()
        {
            var spender = new Spender();
            var sim = new Simulation(1, spender, new TradeSystem(AppSimTests.RepoData()));
            var ship = spender.Ship = sim.World.Create();
            sim.World.Ships.Set(ship, new Ship { Class = "nano" });
            sim.World.Bodies.Set(ship, Body.At(Vec2.Zero));
            sim.Step();
            Assert.That(sim.World.Find<Wallet>().Get(ship), Is.EqualTo(new Wallet { Lode = 500, Spent = 0 }), "Trade publishes the purse");
            spender.Pay = 200;
            sim.Step();
            Assert.That((spender.Paid, Purse(sim, ship).Lode, sim.World.Find<Wallet>().Get(ship)), Is.EqualTo((true, 300, new Wallet { Lode = 300 })));
            spender.Pay = 301;
            sim.Step();
            Assert.That((spender.Paid, Purse(sim, ship).Lode), Is.EqualTo((false, 300)), "more than there is: nothing is paid");
            spender.Pay = 100;
            sim.Step(2);
            Assert.That((Purse(sim, ship).Lode, sim.World.Find<Wallet>().Get(ship).Lode), Is.EqualTo((200, 200)), "paid once, not again");
            Assert.That(new Wallet { Lode = 5 }.TryPay(-1), Is.False);
        }
    }
}
