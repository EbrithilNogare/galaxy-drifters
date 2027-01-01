using System.Collections.Generic;
using System.Linq;
using GD.Core.Sim;
using GD.Data;
using GD.Features.Fit.Sim;
using GD.Features.Missions.Sim;
using GD.Features.Sol.Sim;
using GD.Features.Trade.Sim;
using NUnit.Framework;

namespace GD.App.Sim.Tests
{
    /// <summary>The Umbra's Echo Dish on the real game: in a dark system the ship sees twice as far, enemies see it no better, and a lit system stays as it is. Hark Station sells it for Lode and Pulse Lenses.</summary>
    public class EchoDishTests
    {
        static readonly DataSet Data = AppSimTests.RepoData();
        Simulation sim;
        int player;

        void Game(string system, params Placed[] fitting)
        {
            var at = StarSystem.Find(Data, system).Stations[0].At;
            var save = new SaveData { System = system, X = at.X, Y = at.Y, Level = 40, Xp = 220000, Lode = 1000000, Flying = "maxt" };
            save.Missions = new MissionsSave { Done = Data.Get(MainMission.Topic()).Select(m => m.Id).ToList() };
            save.Lab.Parts = 9;
            save.Ships.Add(new OwnedShip { Id = "maxt", Paint = "steel", Hp = 300 });
            foreach (var g in fitting.GroupBy(p => (p.Module, p.Mark))) save.Stock.Add(new Stocked(g.Key.Module, g.Key.Mark, g.Count()));
            save.Setups.Add(new ShipSetup { Ship = "maxt", Fitting = fitting.ToList() });
            sim = NewGame.Create(1, Data, out player, save, 0);
            sim.Step(5);
        }

        [TestCase(1, 1.8f)]
        [TestCase(3, 2f)]
        [TestCase(4, 2.2f)]
        public void InADarkSystemTheShipSeesFartherAndEnemiesDoNot(int mark, float times)
        {
            Game("uloh");
            var dark = sim.World.Conditions.Get(player);
            Assert.That((Conditions.Sight(sim.World, player, out var clear), clear), Is.EqualTo((dark.View, dark.Clear)), "no dish: the place's own short sight");
            Game("uloh", new Placed("echo", mark, 0));
            Assert.That(sim.World.Stats.Get(player).Echo, Is.EqualTo(times - 1f).Within(1e-4f), "it is fitted");
            Assert.That(Conditions.Sight(sim.World, player, out clear), Is.EqualTo(dark.View * times).Within(.1f));
            Assert.That(clear, Is.EqualTo(dark.Clear * times).Within(.1f));
            var now = sim.World.Conditions.Get(player);
            Assert.That((now.Sensors, now.Forgets), Is.EqualTo((dark.Sensors, dark.Forgets)), "nobody sees the ship better for it");
        }

        [Test]
        public void InALitSystemNothingChanges()
        {
            Game("sol", new Placed("echo", 3, 0));
            Assert.That(sim.World.Stats.Get(player).Echo, Is.GreaterThan(0f));
            Assert.That(Conditions.Sight(sim.World, player, out _), Is.Zero, "everything is seen, as always");
        }

        [Test]
        public void TwoHearNoFartherThanOne()
        {
            var rules = new FitRules(Data);
            var one = new Placed("echo", 3, 0);
            var shape = Ships.Find(Data, "maxt").Shape;
            var both = new List<Placed> { one };
            var stock = new ModuleStock();
            stock.Add("echo", 3, 2);
            Assert.That(Enumerable.Range(1, shape.Inner - 1).Any(c => rules.Put(shape, stock, both, new Placed("echo", 3, c)) == null && both.Count == 2), "a second one finds room");
            Game("uloh", both.ToArray());
            Assert.That(sim.World.Stats.Get(player).Echo, Is.EqualTo(1f).Within(1e-4f));
        }

        [Test]
        public void ItIsALongTOfFiveCells()
        {
            var rules = new FitRules(Data);
            var mili = rules.Ship("mili").Shape;   // 3 x 3 cells
            Assert.That(Enumerable.Range(0, 9).Where(c => rules.At(mili, new List<Placed> { new Placed("echo", 1, 0) }, c) == 0), Is.EqualTo(new[] { 0, 1, 2, 4, 7 }));
        }

        [Test]
        public void HarkStationSellsItForLodeAndPulseLenses()
        {
            Game("uloh");
            string Buy() { sim.Send(new Command(TradeFeature.BuyOf("echo", 3), player)); sim.Step(2); return sim.World.Find<Purse>().Get(player).Message; }
            Assert.That(Buy(), Is.EqualTo("Missing 30 Pulse Lens."));
            sim.World.Find<Salvage>().Get(player).Items.Add("lens", 30);
            Assert.That(Buy(), Is.Null);
            Assert.That((Locker.Of(sim.World, player).Items.Count("echo", 3), sim.World.Find<Salvage>().Get(player).Items.Of("lens")), Is.EqualTo((1, 0)));
        }
    }
}
