using System.Linq;
using GD.Core.Sim;
using GD.Data;
using GD.Features.Levels.Sim;
using GD.Features.Missions.Sim;
using GD.Features.Trade.Sim;
using NUnit.Framework;

namespace GD.App.Sim.Tests
{
    /// <summary>Selling gives its XP once for each kind of ore and visit (data/xp.json "sell"), however many sales it takes; the visit ends when the ship leaves the dock.</summary>
    public class SellXpTests
    {
        static readonly DataSet Data = AppSimTests.RepoData();
        static int Sale => Data.Get(XpGain.Topic()).First(g => g.Id == "sell").Xp;

        Simulation sim;
        int player;
        Vec2 station;

        void Game(SaveData save)
        {
            sim = NewGame.Create(1, Data, out player, save, 0);
            sim.Step(5);
            for (int id = 1; id < sim.World.NextId; id++)
                if (sim.World.Docks.Has(id) && sim.World.Docks.Get(id).Name == "Earth Station") station = sim.World.Bodies.Get(id).Pos;
            var hold = sim.World.Find<Hold>().Get(player).Items;
            hold.Add("iron", 30); hold.Add("copper", 10);
        }

        static SaveData Micro(params Placed[] fitting)
        {
            var save = new SaveData { Level = 40, Xp = 220000, Flying = "mili" };
            save.Missions = new MissionsSave { Done = Data.Get(MainMission.Topic()).Select(m => m.Id).ToList() };   // no mission pays XP on the way
            save.Ships.Add(new OwnedShip { Id = "mili", Paint = "steel", Hp = 300 });
            foreach (var p in fitting) save.Stock.Add(new Stocked(p.Module, p.Mark, 1));
            save.Setups.Add(new ShipSetup { Ship = "mili", Fitting = fitting.ToList() });
            return save;
        }

        void Move(bool docked) { sim.World.Bodies.Get(player) = Body.At(docked ? station : new Vec2(0, 300)); sim.Step(2); }

        /// <summary>The XP that one sale of one piece pays now.</summary>
        int Sell(string resource, int pieces = 1)
        {
            var before = sim.World.Find<Experience>().Get(player).Xp;
            sim.Send(new Command(TradeFeature.SellOf(resource, pieces), player));
            sim.Step(2);
            Assert.That(sim.World.Find<Purse>().Get(player).Message, Is.Null);
            return sim.World.Find<Experience>().Get(player).Xp - before;
        }

        [Test]
        public void PieceByPiecePaysTheXpOfOneSaleForEachKindAndVisit()
        {
            Game(Micro());
            Move(true);
            Assert.That(Enumerable.Range(0, 10).Sum(_ => Sell("iron")), Is.EqualTo(Sale), "ten keys, one sale's XP");
            Assert.That((Sell("copper"), Sell("copper"), Sell("iron", 5)), Is.EqualTo((Sale, 0, 0)), "another kind once");
            Move(false);
            Move(true);
            Assert.That((Sell("iron"), Sell("iron")), Is.EqualTo((Sale, 0)), "a new visit");
        }

        [Test]
        public void SellingEverythingPaysEachKindAsBefore()
        {
            Game(Micro());
            Move(true);
            var before = sim.World.Find<Experience>().Get(player).Xp;
            sim.Send(new Command(TradeFeature.Sell, player));
            sim.Step(2);
            Assert.That(sim.World.Find<Experience>().Get(player).Xp - before, Is.EqualTo(2 * Sale));
        }

        [Test]
        public void ALedgersSalesFromAfarFollowTheSameRule()
        {
            Game(Micro(new Placed("ledger", 3, 0)));
            Move(false);
            Assert.That((Sell("iron"), Sell("iron")), Is.EqualTo((Sale, 0)));
            Move(true);
            Assert.That((Sell("iron"), Sell("iron")), Is.EqualTo((Sale, 0)), "the station's visit counts for itself");
            Move(false);
            Assert.That((Sell("iron"), Sell("iron")), Is.EqualTo((Sale, 0)), "and it ended when the ship left the dock");
        }

        [Test]
        public void ALoadedGameStartsAVisitAnew()
        {
            Game(Micro());
            Move(true);
            Sell("iron");
            var save = GameSave.Capture(sim, player, null, 0);
            Game(save);   // what was sold in this visit is not saved
            Move(true);
            Assert.That((Sell("iron"), Sell("iron")), Is.EqualTo((Sale, 0)));
        }
    }
}
