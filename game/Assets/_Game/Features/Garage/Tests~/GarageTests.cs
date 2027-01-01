using GD.App.Sim;
using GD.App.Sim.Tests;
using GD.Core.Sim;
using GD.Features.Garage.Sim;
using NUnit.Framework;

namespace GD.Features.Garage.Tests
{
    /// <summary>The garage: at the station the player buys a ship class for its price (data/ships.json) once its level is reached, boards any ship owned, and repairs a lost one for 10%;
    /// the save's list of ships is the hangar. The Nano starts at the station's edge with 500 lode.</summary>
    public partial class GarageTests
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

        static Hangar Hangar(Simulation sim, int player) => sim.World.Find<Hangar>().Get(player);
        static int Lode(Simulation sim, int player) => sim.World.Find<Wallet>().Get(player).Free;
        static void Rich(Simulation sim, int player, int lode) => Do(sim, "debug.lode", player, lode);
        static void Do(Simulation sim, string type, int player, float x) { sim.Send(new Command(type, player, new Vec2(x, 0))); sim.Step(2); }

        [Test]
        public void ANewGameOwnsTheShipItFliesAndBuysNothingAwayFromTheStation()
        {
            var sim = Game(out var player);
            Assert.That(Hangar(sim, player).Owned, Is.EqualTo(new[] { "nano" }));
            Dock(sim, player, false);
            Do(sim, GarageFeature.BuyOf("micro"), player);
            Assert.That(Hangar(sim, player).Message, Is.EqualTo("Only at a station."));
            Assert.That(Hangar(sim, player).Owns("micro"), Is.False);
        }

        [Test]
        public void BuyingPaysThePriceOfTheDataAndNeedsTheLodeAndTheLevel()
        {
            var sim = Game(out var player);
            Dock(sim, player, true);
            Do(sim, GarageFeature.BuyOf("micro"), player);
            Assert.That(Hangar(sim, player).Message, Is.EqualTo("Not enough lode."), "a Micro is 4000, the start is 500");
            Rich(sim, player, 100000);
            Do(sim, GarageFeature.BuyOf("mili"), player);
            Assert.That(Hangar(sim, player).Message, Is.EqualTo("Needs level 3."));
            Do(sim, GarageFeature.BuyOf("micro"), player);
            Assert.That(Hangar(sim, player).Message, Is.Null);
            Assert.That(Hangar(sim, player).Owned, Is.EqualTo(new[] { "nano", "micro" }));
            Assert.That(Lode(sim, player), Is.EqualTo(100500 - 4000), "paid through the wallet, settled by Trade");
            Do(sim, GarageFeature.BuyOf("micro"), player);
            Assert.That(Hangar(sim, player).Message, Is.EqualTo("You own this ship already."));
            Assert.That(Lode(sim, player), Is.EqualTo(96500));
            Do(sim, GarageFeature.BuyOf("nothing"), player);
            Assert.That(Hangar(sim, player).Message, Is.EqualTo("There is no such ship."));
        }

        [Test]
        public void BoardingChangesTheClassAndTheFightGivesItsWholeHullButOnlyWhenTheCargoFits()
        {
            var sim = Game(out var player);
            Dock(sim, player, true);
            Rich(sim, player, 10000);
            Do(sim, GarageFeature.BuyOf("micro"), player);
            Do(sim, GarageFeature.BoardOf("mili"), player);
            Assert.That(Hangar(sim, player).Message, Is.EqualTo("You do not own this ship."));
            Stock Cargo() => sim.World.Find<Hold>().Get(player).Items;
            Cargo().Add("iron", 1);
            Do(sim, GarageFeature.BoardOf("micro"), player);
            Assert.That((sim.World.Ships.Get(player).Class, Cargo().Total, sim.World.Find<Hold>().Get(player).Capacity), Is.EqualTo(("micro", 1, 0)), "a ship never flown has no Cargo module: the ore comes along, nothing more goes in");
            Cargo().Clear();
            Locker.Of(sim.World, player).Items.Add("cargo", 1, 1);
            foreach (var cell in new[] { 0, 1 }) sim.Send(new Command("fit.place:cargo:1", player, new Vec2(cell, 0)));
            sim.Step(3);
            Assert.That(sim.World.Find<Hold>().Get(player).Capacity, Is.EqualTo(1000));
            Cargo().Add("iron", 501);
            Do(sim, GarageFeature.BoardOf("nano"), player);
            Assert.That(Hangar(sim, player).Message, Does.Contain("too small"), "501 do not fit the Nano's one Cargo module");
            Cargo().Add("iron", -1);
            Do(sim, GarageFeature.BoardOf("nano"), player);
            Assert.That(sim.World.Ships.Get(player).Class, Is.EqualTo("nano"), "500 do");
            Do(sim, GarageFeature.BoardOf("micro"), player);
            sim.World.Find<Hold>().Get(player).Goods = 900;   // what Missions says of a contract's goods; it writes 0 again at the end of the tick
            sim.Send(new Command(GarageFeature.BoardOf("nano"), player));
            sim.Step();
            Assert.That(Hangar(sim, player).Message, Does.Contain("contract"), "a big job is not carried on by a small ship");
            Assert.That(sim.World.Ships.Get(player).Class, Is.EqualTo("micro"));
            var micro = GameSave.Capture(sim, player, null, 0).Ships.Find(s => s.Id == "micro");   // Core's save: the HP the fight holds for the ship flown
            Assert.That(micro.Hp, Is.EqualTo(160), "the Micro's own hull, whole");
            Do(sim, GarageFeature.BoardOf("micro"), player);
            Assert.That(Hangar(sim, player).Message, Is.EqualTo("You are flying it."));
        }

        /// <summary>Loses the ship the way the fight does (the free ship, and Core's event), before every feature of the tick.</summary>
        sealed class Loser : ISystem
        {
            public int Who;
            public void Tick(Simulation sim)
            {
                if (Who == 0) return;
                sim.World.Ships.Get(Who).Class = "nano";
                sim.Emit(new Event(ShipEvents.Lost, Who));
                Who = 0;
            }
        }

        [Test]
        public void ALostShipStaysToRepairForATenthWithNoLevelNeeded()
        {
            var data = AppSimTests.RepoData();
            var loser = new Loser();
            var systems = new System.Collections.Generic.List<ISystem> { loser };
            systems.AddRange(FeatureList.Systems(data));
            var sim = new Simulation(1, systems.ToArray());
            var player = NewGame.Start(sim, data, null, 0);
            sim.Step(2);
            Dock(sim, player, true);
            Rich(sim, player, 10000);
            Do(sim, GarageFeature.BuyOf("micro"), player);
            Do(sim, GarageFeature.BoardOf("micro"), player);
            loser.Who = player;
            sim.Step();
            Assert.That(Hangar(sim, player).Owned, Is.EqualTo(new[] { "nano" }));
            Assert.That(Hangar(sim, player).Lost, Is.EqualTo(new[] { "micro" }));
            Dock(sim, player, true);   // over the station (the Garage alone has no Sol to wake it there)
            Do(sim, GarageFeature.BoardOf("micro"), player);
            Assert.That(Hangar(sim, player).Message, Does.Contain("Repair it first"));
            var before = Lode(sim, player);
            Do(sim, GarageFeature.BuyOf("micro"), player);
            Assert.That(before - Lode(sim, player), Is.EqualTo(400), "10% of 4000 (data/garage.json lostShare)");
            Assert.That(Hangar(sim, player).Lost, Is.Empty);
            Assert.That(Hangar(sim, player).Owns("micro"), Is.True);
        }

        [Test]
        public void TheSavesListOfShipsIsTheHangarAndComesBack()
        {
            var data = AppSimTests.RepoData();
            var sim = Game(out var player);
            Dock(sim, player, true);
            Rich(sim, player, 10000);
            Do(sim, GarageFeature.BuyOf("micro"), player);
            var save = GameSave.Capture(sim, player, null, 0);
            Assert.That(save.Ships.ConvertAll(s => (s.Id, s.Hp)), Is.EqualTo(new[] { ("nano", 100), ("micro", 160) }), "the one flown with its HP, the parked one whole");
            save.Ships.Add(new OwnedShip { Id = "mili", Hp = 0 });   // a lost Mili
            var text = Save.Write(save, GameSave.Rules(data));
            var back = NewGame.Create(1, data, out var p2, Save.Read(text, GameSave.Rules(data)), 0);
            Assert.That(Hangar(back, p2).Owned, Is.EqualTo(new[] { "nano", "micro" }));
            Assert.That(Hangar(back, p2).Lost, Is.EqualTo(new[] { "mili" }));
        }

        [Test]
        public void TheFreeShipIsNeverLostEvenWithHpZeroInTheSave()
        {
            var data = AppSimTests.RepoData();
            var save = new SaveData { Flying = "micro" };
            save.Ships.Clear();
            save.Ships.Add(new OwnedShip { Id = "nano", Hp = 0 });
            save.Ships.Add(new OwnedShip { Id = "micro", Hp = 120 });
            var sim = NewGame.Create(1, data, out var player, save, 0);
            Assert.That(Hangar(sim, player).Owned, Is.EquivalentTo(new[] { "nano", "micro" }));
            Assert.That(Hangar(sim, player).Lost, Is.Empty);
        }

        /// <summary>The repository's root: the folder above this file that holds CLAUDE.md and tests/saves.</summary>
        static string Root([System.Runtime.CompilerServices.CallerFilePath] string here = "")
        {
            var dir = System.IO.Path.GetDirectoryName(here);
            while (dir != null && !(System.IO.File.Exists(System.IO.Path.Combine(dir, "CLAUDE.md")) && System.IO.Directory.Exists(System.IO.Path.Combine(dir, "tests", "saves")))) dir = System.IO.Path.GetDirectoryName(dir);
            return dir;
        }

        [Test]
        public void TheLevelGateAppliesToANewShipButNotToOneLostInAFight()
        {
            ShipClass high = null;
            foreach (var s in AppSimTests.RepoData().Get(Ships.Topic())) if (s.Level > 1 && (high == null || s.Level > high.Level)) high = s;
            Assert.That(GarageFeature.Meets(high, false, high.Level), Is.True);
            Assert.That(GarageFeature.Meets(high, false, high.Level - 1), Is.False);
            Assert.That(GarageFeature.Meets(high, true, 1), Is.True, "repairing a lost ship asks for no level");
        }

        static System.Collections.Generic.Dictionary<string, string> RepairFiles(string now)
        {
            var files = AppSimTests.RepoFiles();
            Assert.That(files["garage"], Does.Contain("\"repairSeconds\": 5.0"), "the test changes this value of data/garage.json");
            files["garage"] = files["garage"].Replace("\"repairSeconds\": 5.0", "\"repairSeconds\": " + now);
            return files;
        }

        [Test]
        public void TheRepairAnimationLastsFiveSecondsAndTheSimNeverWaitsForIt()
        {
            Assert.That(GarageTuning.Of(AppSimTests.RepoData()).RepairSeconds, Is.EqualTo(5f));
            var sim = Game(out var player);
            Dock(sim, player, true);
            Rich(sim, player, 10000);
            Do(sim, GarageFeature.BuyOf("micro"), player);
            Assert.That(Hangar(sim, player).Owns("micro"), Is.True, "bought in the tick it was sent, whatever the animation is");
        }

        [TestCase("0")]
        [TestCase("30")]
        public void ZeroAndThirtyAreAllowedForTheRepairAnimation(string seconds) =>
            Assert.That(GarageTuning.Of(GD.Data.DataSet.Load(RepairFiles(seconds), FeatureList.Topics())).RepairSeconds, Is.EqualTo(float.Parse(seconds)));

        [TestCase("-1")]
        [TestCase("30.5")]
        public void RepairSecondsOutsideZeroToThirtyAreRefusedByName(string seconds) =>
            Assert.That(() => GD.Data.DataSet.Load(RepairFiles(seconds), FeatureList.Topics()), Throws.TypeOf<GD.Data.DataException>().With.Message.Contains("repairSeconds"));

        [Test]
        public void TheOldSaveWithTwoShipsOwnsBoth()
        {
            var data = AppSimTests.RepoData();
            var text = System.IO.File.ReadAllText(System.IO.Path.Combine(Root(), "tests", "saves", "v2-two-ships.json"));
            var sim = NewGame.Create(1, data, out var player, Save.Read(text, GameSave.Rules(data)), 0);
            Assert.That(Hangar(sim, player).Owned, Is.EquivalentTo(new[] { "nano", "mili" }));
            Assert.That(sim.World.Ships.Get(player).Class, Is.EqualTo("mili"));
        }
    }
}
