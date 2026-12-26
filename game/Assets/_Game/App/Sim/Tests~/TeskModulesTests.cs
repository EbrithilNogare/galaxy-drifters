using System;
using System.Collections.Generic;
using System.Linq;
using GD.Core.Sim;
using GD.Data;
using GD.Features.Combat.Sim;
using GD.Features.Fit.Sim;
using GD.Features.Garage.Sim;
using GD.Features.Missions.Sim;
using GD.Features.Sol.Sim;
using GD.Features.Trade.Sim;
using NUnit.Framework;

namespace GD.App.Sim.Tests
{
    /// <summary>The Tesk modules on the real game: what lies in a Vault Cargo is still the player's when the ship is lost, a Ledger sells cargo away from a station for less; both are sold at Folio Station for Lode and Tesk Glyphs.</summary>
    public class TeskModulesTests
    {
        static readonly DataSet Data = AppSimTests.RepoData();
        static readonly SaveRules Rules = GameSave.Rules(Data);
        static readonly Vec2 Empty = new Vec2(-125f, -150f), Folio = StarSystem.Find(Data, "setik").Stations[0].At;
        static readonly FitRules Fits = new FitRules(Data);
        static ShipShape Mili => Fits.Ship("mili").Shape;   // 3 x 3 cells
        Simulation sim;
        int player;

        void Game(Vec2 at, Action<SaveData> change, params Placed[] fitting)
        {
            var save = new SaveData { System = "setik", X = at.X, Y = at.Y, Level = 40, Xp = 220000, Lode = 0, Flying = "mili" };
            save.Missions = new MissionsSave { Done = Data.Get(MainMission.Topic()).Select(m => m.Id).ToList(), Track = MissionsFeature.Main };
            save.Ships.Add(new OwnedShip { Id = "mili", Paint = "steel", Hp = 300 });
            foreach (var g in fitting.GroupBy(p => (p.Module, p.Mark))) save.Stock.Add(new Stocked(g.Key.Module, g.Key.Mark, g.Count()));
            save.Setups.Add(new ShipSetup { Ship = "mili", Fitting = fitting.ToList() });
            change?.Invoke(save);
            Run(save);
        }

        void Run(SaveData save) { sim = NewGame.Create(1, Data, out player, save, 0); sim.Step(5); }

        Stock Cargo => sim.World.Find<Hold>().Get(player).Items;
        ref Purse Purse => ref sim.World.Find<Purse>().Get(player);
        string Say(string command, float x = 0f) { sim.Send(new Command(command, player, new Vec2(x, 0f))); sim.Step(2); return Purse.Message; }

        /// <summary>A real loss: a rock beyond the rim hits the bare hull.</summary>
        void Lose()
        {
            var circle = sim.World.Find<Place>().Get(player);
            for (int t = 0; t < 60 * 60; t++)
            {
                sim.World.Bodies.Get(player) = Body.At(circle.Middle + new Vec2(circle.Radius * 1.3f, 0f));
                ref var f = ref sim.World.Find<Fighter>().Get(player);
                f.Hp = 1f; f.Shield = 0f;
                sim.Step();
                foreach (var e in sim.Events.Items) if (e.Type == ShipEvents.Lost && e.Entity == player) { sim.Step(2); return; }
            }
            Assert.Fail("nothing hit the ship");
        }

        SaveData Saved() => Save.Read(Save.Write(GameSave.Capture(sim, player, null, 0), Rules), Rules);

        // ---- The shapes

        static int[] Covered(string module, int cell, bool turned = false) => Enumerable.Range(0, 9).Where(c => Fits.At(Mili, new List<Placed> { new Placed(module, 1, cell, turned) }, c) == 0).ToArray();

        [Test]
        public void TheyAreAPlusAndAUOfFiveCells()
        {
            Assert.That(Covered("vault", 4), Is.EqualTo(new[] { 1, 3, 4, 5, 7 }), "put by its middle");
            Assert.That(Covered("vault", 4, true), Is.EqualTo(Covered("vault", 4)), "turned it is the same");
            Assert.That(Covered("ledger", 0), Is.EqualTo(new[] { 0, 2, 3, 4, 5 }));
            Assert.That(Covered("ledger", 0, true), Is.EqualTo(new[] { 0, 1, 4, 6, 7 }), "turned it opens to the left");
        }

        [Test]
        public void ThePlusGoesOnlyWhereAllOfItFitsAndATapOnAnyOfItsCellsFindsThePlace()
        {
            var stock = new ModuleStock();
            stock.Add("vault", 1, 1);
            for (int cell = 0; cell < 9; cell++) Assert.That(Fits.Put(Mili, stock, new List<Placed>(), new Placed("vault", 1, cell)), Is.EqualTo(cell == 4 ? null : "Not enough space there."), "cell " + cell);
            foreach (var cell in new[] { 1, 3, 4, 5, 7 })
            {
                var fitting = new List<Placed>();
                Assert.That(Fits.PutAround(Mili, stock, fitting, new Placed("vault", 1, cell)), Is.Null, "cell " + cell);
                Assert.That(fitting.Single().Cell, Is.EqualTo(4));
            }
            Assert.That(Fits.PutAround(Mili, stock, new List<Placed>(), new Placed("vault", 1, 0)), Is.EqualTo("Not enough space there."), "it has no cell in a corner");
        }

        [Test]
        public void SmallModulesInTheCornersOfThePlusAreSavedBesideIt()
        {
            Game(Empty, null, new Placed("vault", 1, 4), new Placed("shield", 1, 0), new Placed("shield", 1, 2), new Placed("shield", 1, 6), new Placed("shield", 1, 8));
            Assert.That(sim.World.Stats.Get(player).Shield, Is.EqualTo(200f).Within(.01f), "all four are in");
            Run(Saved());
            Assert.That((sim.World.Stats.Get(player).Shield, sim.World.Stats.Get(player).Safe), Is.EqualTo((200f, 2500f)));
        }

        // ---- Vault Cargo

        [Test]
        public void AVaultHoldsAsMuchForEachCellAsCargoOfItsLevel()
        {
            float Room(Placed p) => Fits.Report("mili", new List<Placed> { p }).Stats.Cargo - Fits.Report("mili", new List<Placed>()).Stats.Cargo;
            for (int m = 1; m <= 4; m++)
            {
                var (w, h) = Fits.MarkOf(m).SizeFor(Fits.Module("cargo"));
                Assert.That(Room(new Placed("vault", m, 4)) / 5f, Is.EqualTo(Room(new Placed("cargo", m, 0)) / (w * h)).Within(.01f), "M" + m);
                Assert.That(Fits.Report("mili", new List<Placed> { new Placed("vault", m, 4), new Placed("shield", 1, 0) }).Stats.Safe, Is.EqualTo(Room(new Placed("vault", m, 4))), "all of it is safe");
            }
            Assert.That(Fits.Report("mili", new List<Placed> { new Placed("cargo", 3, 0) }).Stats.Safe, Is.Zero, "human Cargo saves nothing");
        }

        [Test]
        public void ALostShipLeavesWhatItsVaultHoldsTheDearestFirstThroughASaveAndASecondLossTakesIt()
        {
            Game(Empty, null, new Placed("vault", 3, 4), new Placed("thruster", 1, 9));
            Cargo.Add("iron", 1500); Cargo.Add("pyrax", 700); Cargo.Add("titanium", 2500);
            Lose();
            Assert.That(sim.World.Ships.Get(player).Class, Is.EqualTo("nano"));
            (int, int, int) Aboard() => (Cargo.Of("pyrax"), Cargo.Of("titanium"), Cargo.Of("iron"));
            Assert.That(Aboard(), Is.EqualTo((700, 2500, 550)), "3750 pieces: the Pyrax, the Titanium, and iron in what room is left");
            Assert.That(sim.World.Find<Hold>().Get(player).Capacity, Is.LessThan(Cargo.Total), "the Nano is smaller");
            Assert.That(Hold.IsFull(sim.World, player), Is.True, "nothing more fits in");
            Run(Saved());
            Assert.That((sim.World.Ships.Get(player).Class, Aboard()), Is.EqualTo(("nano", (700, 2500, 550))));
            sim.Step(60);
            Assert.That(Cargo.Total, Is.EqualTo(3750), "and it stays");
            Lose();
            Assert.That(Cargo.Total, Is.Zero, "the Nano has no vault");
        }

        [Test]
        public void ALossFarFromTheLastStationBringsTheKeptCargoToIt()
        {
            Game(Empty, s => { s.System = "leaving"; s.Home = "setik"; }, new Placed("vault", 3, 4));
            Cargo.Add("voidglass", 900);
            Lose();
            var there = Travel.Respawn(Data, sim, player, null, 0);
            Assert.That(there?.System, Is.EqualTo("setik"));
            Run(there);
            Assert.That(Cargo.Of("voidglass"), Is.EqualTo(900));
        }

        [Test]
        public void AShipTooFullFitsWhatDoesNotMakeItsHoldSmaller()
        {
            Game(Empty, s => { s.Flying = "nano"; s.Ships.Add(new OwnedShip { Id = "nano", Paint = "steel", Hp = 100 }); s.Setups.Add(new ShipSetup { Ship = "nano", Fitting = new List<Placed> { new Placed("cargo", 1, 0) } }); s.Cargo = Full(); },
                new Placed("cargo", 1, 0), new Placed("thruster", 1, 9));
            string Fit(string command, float cell) { sim.Send(new Command(command, player, new Vec2(cell, 0f))); sim.Step(2); return sim.World.Find<Fitted>().Get(player).Message; }
            Assert.That(sim.World.Find<Hold>().Get(player).Capacity, Is.LessThan(Cargo.Total));
            Assert.That(Fit(FitFeature.PlaceOf("thruster", 1), 3), Is.Null, "a ship that woke with no engine gets one");
            Assert.That(sim.World.Stats.Get(player).Speed, Is.GreaterThan(0f));
            Assert.That(Fit(FitFeature.Take, 0), Is.EqualTo("Your cargo would not fit any more."));
        }

        /// <summary>Lost with cargo in its vault, repaired, boarded again: the cargo stays aboard. A hold that is not too full keeps the old rule, so nobody overfills a ship by changing it.</summary>
        [Test]
        public void TheRepairedShipIsBoardedAgainWithTheCargoItsVaultSaved()
        {
            Game(Folio, s => { s.Lode = 1000000; s.Lab.Done.Add("tesk"); }, new Placed("vault", 3, 4), new Placed("thruster", 1, 9));
            Cargo.Add("pyrax", 3000);
            Lose();
            Assert.That((sim.World.Ships.Get(player).Class, Cargo.Total), Is.EqualTo(("nano", 3000)));
            string Garage(string command) { sim.Send(new Command(command, player)); sim.Step(2); return sim.World.Find<Hangar>().Get(player).Message; }
            Assert.That(Garage(GarageFeature.BuyOf("mili")), Is.Null, "repaired");
            Assert.That(Garage(GarageFeature.BoardOf("mili")), Is.Null, "and boarded with everything");
            Assert.That((sim.World.Ships.Get(player).Class, Cargo.Total, sim.World.Find<Hold>().Get(player).Capacity >= 3000), Is.EqualTo(("mili", 3000, true)));
            Assert.That(Garage(GarageFeature.BoardOf("nano")), Is.EqualTo("Its hold is too small for your cargo. Sell first."), "a hold that is not too full may not become so");
        }

        static List<int> Full()
        {
            var save = new SaveData();
            var stock = new Stock(new[] { "iron" });
            stock.Add("iron", 5000);
            GameSave.PutCargo(stock, GameSave.CargoPlaces(Data, new[] { "iron" }), save);
            return save.Cargo;
        }

        // ---- Ledger

        [TestCase(1, 56)] [TestCase(2, 63)] [TestCase(3, 70)] [TestCase(4, 84)]
        public void ALedgerSellsAnywhereForItsShareOfTheStationsPrice(int mark, int percent)
        {
            Game(Empty, null, new Placed("ledger", mark, 0));
            Cargo.Add("pyrax", 100); Cargo.Add("iron", 10);
            Assert.That(Say(TradeFeature.SellOf("pyrax")), Is.Null);
            Assert.That((Purse.Lode, Cargo.Of("pyrax"), Cargo.Of("iron")), Is.EqualTo((5 * percent, 0, 10)), "Pyrax is worth 5 at a station");
        }

        [Test]
        public void TwoLedgersGiveNoMoreThanOneAndPieceByPieceNoMoreThanAllAtOnce()
        {
            var two = new List<Placed> { new Placed("ledger", 3, 0), new Placed("ledger", 1, 6) };
            Assert.That(Fits.Report("max", two).Stats.Remote, Is.EqualTo(.7f).Within(1e-5f));
            Game(Empty, null, new Placed("ledger", 3, 0));
            Cargo.Add("iron", 13);
            for (int i = 0; i < 13; i++) Assert.That(Say(TradeFeature.SellOf("iron", 1)), Is.Null);
            Assert.That(Purse.Lode, Is.EqualTo(9));
        }

        [Test]
        public void WithoutALedgerOrInAFightNothingIsSoldAwayFromAStation()
        {
            Game(Empty, null, new Placed("thruster", 1, 9));
            Cargo.Add("iron", 10);
            Assert.That(Say(TradeFeature.Sell), Is.EqualTo("Only at a station."));
            Game(Empty, null, new Placed("ledger", 3, 0));
            Cargo.Add("iron", 10);
            sim.World.Ships.Get(player).CombatUntil = sim.Tick + 30;
            Assert.That(Say(TradeFeature.Sell), Is.EqualTo("Not during combat."));
            Assert.That(Say(TradeFeature.Cell), Is.EqualTo("Only at a station."), "it only sells cargo");
            sim.Step(40);
            Assert.That(Say(TradeFeature.Sell), Is.Null);
            Assert.That(Purse.Lode, Is.EqualTo(7));
        }

        [TestCase(true, 500)]
        [TestCase(false, 350)]
        public void AStationThatTradesPaysItsWholePriceAndOneThatDoesNotIsLikeAnywhere(bool speaks, int lode)
        {
            Game(Folio, s => { if (speaks) s.Lab.Done.Add("tesk"); }, new Placed("ledger", 3, 0));
            Cargo.Add("pyrax", 100);
            Assert.That(Say(TradeFeature.Sell), Is.Null);
            Assert.That(Purse.Lode, Is.EqualTo(lode));
        }

        [Test]
        public void ASaleFromAfarCountsLikeOneAtAStation()
        {
            var order = Data.Get(MainMission.Topic()).First(m => m.Kind == MainMission.Sell);
            Game(Empty, s => s.Missions.Done = Data.Get(MainMission.Topic()).Select(m => m.Id).TakeWhile(id => id != order.Id).ToList(), new Placed("ledger", 3, 0));
            Cargo.Add(order.Resource, 50);
            var before = GameSave.Capture(sim, player, null, 0);
            Assert.That(Say(TradeFeature.SellOf(order.Resource)), Is.Null);
            sim.Step(2);
            var after = GameSave.Capture(sim, player, null, 0);
            Assert.That(after.Missions.Progress - before.Missions.Progress, Is.EqualTo(50), "the mission that asks for a sale");
            Assert.That(after.Xp, Is.GreaterThan(before.Xp));
            int Earned(SaveData d) => d.Achievements.Counts.Where(c => c.Id == "earned").Select(c => c.N).FirstOrDefault();
            Assert.That(Earned(after) - Earned(before), Is.EqualTo(after.Lode - before.Lode).And.GreaterThan(0), "the achievements for Lode earned");
        }

        // ---- The shop

        [TestCase("vault")] [TestCase("ledger")]
        public void FolioStationSellsThemForGlyphsToWhoSpeaksTesk(string module)
        {
            Game(Folio, s => { s.Lode = 1_000_000; s.Lab.Parts = 9; });
            Assert.That(Say(TradeFeature.BuyOf(module, 3)), Is.EqualTo("They speak only Tesk."));
            Game(Folio, s => { s.Lode = 1_000_000; s.Lab.Parts = 9; s.Lab.Done.Add("tesk"); });
            Assert.That(Say(TradeFeature.BuyOf(module, 3)), Is.EqualTo("Missing 30 Tesk Glyphs."));
            sim.World.Find<Salvage>().Get(player).Items.Add("glyphs", 30);
            Assert.That(Say(TradeFeature.BuyOf(module, 3)), Is.Null);
            Assert.That((Locker.Of(sim.World, player).Items.Count(module, 3), sim.World.Find<Salvage>().Get(player).Items.Of("glyphs")), Is.EqualTo((1, 0)));
        }
    }
}
