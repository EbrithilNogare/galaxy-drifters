using System.Collections.Generic;
using System.Linq;
using GD.Core.Sim;
using GD.Data;
using GD.Features.Sol.Sim;
using GD.Features.Trade.Sim;
using GD.Features.Webs.Sim;
using NUnit.Framework;

namespace GD.App.Sim.Tests
{
    /// <summary>The Web Spinner (Wenna) on the real game: enemies near the ship fly at half their speed, whoever they are; friends and the ship itself do not; sold at Skein Station for Lode and Wenna Silk.</summary>
    public class WebSpinnerTests
    {
        static readonly DataSet Data = AppSimTests.RepoData();
        Simulation sim;
        int player;

        void Game(string system, Vec2 at, params string[] modules)
        {
            var save = new SaveData { System = system, X = at.X, Y = at.Y, Level = 40, Xp = 220000, Lode = 1000000, Flying = "mili" };
            save.Lab.Done.Add("wenna"); save.Lab.Parts = 9;
            save.Ships.Add(new OwnedShip { Id = "mili", Paint = "steel", Hp = 300 });
            var fitting = modules.Select((m, i) => new Placed(m, 3, i * 3)).ToList();
            foreach (var m in modules.Distinct()) save.Stock.Add(new Stocked(m, 3, modules.Count(x => x == m)));
            save.Setups.Add(new ShipSetup { Ship = "mili", Fitting = fitting });
            sim = NewGame.Create(1, Data, out player, save, 0);
            sim.Step(5);
        }

        float SpeedOf(int id, float away)
        {
            for (int i = 0; i < 40; i++)
            {
                sim.World.Bodies.Get(player) = Body.At(new Vec2(-500, 0));
                sim.World.Bodies.Get(id).Pos = new Vec2(-500 + away, 0); sim.World.Bodies.Get(id).Vel = i == 0 ? new Vec2(0, 30f) : sim.World.Bodies.Get(id).Vel;
                new WebsSystem(Data, "none").Tick(sim);
            }
            return sim.World.Bodies.Get(id).Vel.Length;
        }

        [Test]
        public void AnEnemyInItsReachFliesAtHalfItsSpeedAndNobodyOutside()
        {
            Game("swallow", new Vec2(70, 0), "spinner");
            Assert.That(sim.World.Stats.Get(player).Web, Is.EqualTo(18f), "12 cells, half more at M3");
            var scout = Enumerable.Range(1, sim.World.NextId - 1).First(id => sim.World.Npcs.Has(id));
            var top = new ShipSpeeds(Data).Cells("micro");
            Assert.That(SpeedOf(scout, 25f), Is.EqualTo(30f).Within(.01f));
            Assert.That(SpeedOf(scout, 15f), Is.EqualTo(top / 2f).Within(1f));
            sim.World.Npcs.Get(scout).Friendly = true;
            Assert.That(SpeedOf(scout, 15f), Is.EqualTo(30f).Within(.01f), "a friend is not held");
        }

        [Test]
        public void WithoutItNobodyIsHeldAndTwoReachNoFartherThanOne()
        {
            Game("swallow", new Vec2(70, 0));
            Assert.That(sim.World.Stats.Get(player).Web, Is.Zero);
            Game("swallow", new Vec2(70, 0), "spinner", "spinner");
            Assert.That(sim.World.Stats.Get(player).Web, Is.EqualTo(18f));
        }

        [Test]
        public void SkeinStationSellsItForSilk()
        {
            Game("wehla", StarSystem.Find(Data, "wehla").Stations[0].At);
            string Buy() { sim.Send(new Command(TradeFeature.BuyOf("spinner", 3), player)); sim.Step(2); return sim.World.Find<Purse>().Get(player).Message; }
            Assert.That(Buy(), Is.EqualTo("Missing 30 Wenna Silk."));
            sim.World.Find<Salvage>().Get(player).Items.Add("silk", 30);
            Assert.That(Buy(), Is.Null);
            Assert.That(Locker.Of(sim.World, player).Items.Count("spinner", 3), Is.EqualTo(1));
        }
    }
}
