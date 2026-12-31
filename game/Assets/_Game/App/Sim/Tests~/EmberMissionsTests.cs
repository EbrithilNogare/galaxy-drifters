using System.Linq;
using GD.Core.Sim;
using GD.Data;
using GD.Features.Combat.Sim;
using GD.Features.Missions.Sim;
using GD.Features.Sol.Sim;
using GD.Features.Trade.Sim;
using NUnit.Framework;

namespace GD.App.Sim.Tests
{
    /// <summary>The first missions of Ember Reach on the real game (data/missions.json, thread ember): look round the Kilns (20 pieces of Krett books), sell 200 Aurelite at any station, get away from a pack that called the next one (the Shard Laser's technology).</summary>
    public class EmberMissionsTests
    {
        static readonly DataSet Data = AppSimTests.RepoData();
        static readonly string[] Order = Data.Get(MainMission.Topic()).Where(m => !m.Side).Select(m => m.Id).ToArray();   // the main story's list
        Simulation sim;
        int player;

        void Game(string mission, string system, Vec2 at, System.Action<SaveData> more = null)
        {
            var save = new SaveData { System = system, X = at.X, Y = at.Y, Level = 40, Xp = 220000 };
            save.Missions = new MissionsSave { Done = Order.TakeWhile(id => id != mission).ToList(), Track = MissionsFeature.Main };
            more?.Invoke(save);
            sim = NewGame.Create(1, Data, out player, save, 0);
            sim.Step(5);
        }

        Orders Now => sim.World.Find<Orders>().Get(player);
        int Pieces => sim.World.Find<BookPieces>().Get(player).Count[0];
        bool Done(string id) => Now.MainDone.Contains(id);

        [Test]
        public void LookingRoundTheKilnsGivesTwentyPiecesOfKrettBooksOnce()
        {
            Game("other-side", "kilns", new Vec2(-350, 120));
            Assert.That((Done("other-side"), Pieces), Is.EqualTo((false, 0)), "not at the place you arrive at");
            sim.World.Bodies.Get(player) = Body.At(new Vec2(-40, 30));
            sim.Step(2);
            Assert.That((Done("other-side"), Pieces), Is.EqualTo((true, 20)));
            var save = GameSave.Capture(sim, player, new SaveData(), 0);
            sim = NewGame.Create(1, Data, out player, save, 0);
            sim.Step(5);
            Assert.That(Pieces, Is.EqualTo(20), "a loaded game gives no second gift");
        }

        [Test]
        public void TheTrailInTheBurnIsFollowedMarkByMarkInItsOrderAndIsSaved()
        {
            var m = Data.Get(MainMission.Topic()).Single(x => x.Id == "map-wrecks");
            Game("map-wrecks", "burn", StarSystem.Find(Data, "burn").Start);
            Assert.That((Now.Progress, m.N), Is.EqualTo((0, 5)));
            void Fly(int mark) { sim.World.Bodies.Get(player) = Body.At(m.Marks[mark].At); sim.Step(2); }
            Fly(2);
            Assert.That(Now.Progress, Is.Zero, "the third mark means nothing before the first");
            Fly(0); Fly(1);
            Assert.That(Now.Progress, Is.EqualTo(2));
            var save = GameSave.Capture(sim, player, new SaveData(), 0);
            sim = NewGame.Create(1, Data, out player, save, 0);
            sim.Step(5);
            Assert.That(Now.Progress, Is.EqualTo(2), "the marks found are saved");
            Fly(2); Fly(3);
            Assert.That(Done("map-wrecks"), Is.False);
            Fly(4);
            Assert.That((Done("map-wrecks"), Techs.Has(sim.World, player, "ember-map")), Is.EqualTo((true, true)));
        }

        [Test]
        public void AureliteSoldAtAStationCountsAndOtherOreDoesNot()
        {
            var flint = StarSystem.Find(Data, "kilns").Stations.Single(s => s.Name == "Flint Station").At;
            Game("home-aurelite", "kilns", flint, s => s.Lab.Done.Add("krett"));
            var hold = sim.World.Find<Hold>().Get(player).Items;
            hold.Add("iron", 30); hold.Add("aurelite", 150);
            sim.Send(new Command(TradeFeature.Sell, player));
            sim.Step(2);
            Assert.That((Now.Progress, Done("home-aurelite")), Is.EqualTo((150, false)));
            var save = GameSave.Capture(sim, player, new SaveData(), 0);
            sim = NewGame.Create(1, Data, out player, save, 0);
            sim.Step(5);
            Assert.That(Now.Progress, Is.EqualTo(150), "the count is saved");
            sim.World.Find<Hold>().Get(player).Items.Add("aurelite", 90);
            sim.Send(new Command(TradeFeature.Sell, player));
            sim.Step(2);
            Assert.That(Done("home-aurelite"), Is.True);
        }

        /// <summary>Fights a pack in Trikk until it calls the next one, held in place and whole.</summary>
        void UntilTheCall()
        {
            Game("three-four", "trikk", new Vec2(-330, 40));
            for (int i = 0; i < 120 * Simulation.TickRate && Now.Progress == 0; i++) Held(new Vec2(-330, 40));
            Assert.That(Now.Progress, Is.EqualTo(1), "the pack called");
        }

        void Held(Vec2 at)
        {
            sim.World.Bodies.Get(player) = Body.At(at);
            ref var f = ref sim.World.Find<Fighter>().Get(player); f.Hp = f.HpMax;
            sim.Step();
        }

        [Test]
        public void AwayFromAPackThatCalledTheNextOneGivesTheShardLaser()
        {
            UntilTheCall();
            Assert.That(Techs.Has(sim.World, player, "shard-laser"), Is.False);
            for (int i = 0; i < 3 * Simulation.TickRate; i++) Held(new Vec2(-330, 40));
            Assert.That(Done("three-four"), Is.False, "still in the fight");
            for (int i = 0; i < 40 * Simulation.TickRate && !Done("three-four"); i++) Held(new Vec2(75, 320));
            Assert.That((Done("three-four"), Techs.Has(sim.World, player, "shard-laser")), Is.EqualTo((true, true)));
        }

        [Test]
        public void AShipLostInThatFightStartsItOver()
        {
            UntilTheCall();
            sim.World.Find<Fighter>().Get(player).Hp = 0.01f;
            for (int i = 0; i < 20 * Simulation.TickRate && Now.Progress == 1; i++) { sim.World.Bodies.Get(player) = Body.At(new Vec2(-330, 40)); sim.Step(); }
            Assert.That((Now.Progress, Done("three-four")), Is.EqualTo((0, false)));
        }

        [Test]
        public void TheShardLaserIsNotForSaleBeforeItsMission()
        {
            var at = StarSystem.Find(Data, "trikk").Stations[0].At;
            string Buy(string next)
            {
                Game(next, "trikk", at, s => { s.Lab.Done.Add("krett"); s.Lab.Parts = 9; s.Lode = 1000000; });
                sim.World.Find<Salvage>().Get(player).Items.Add("teeth", 100);
                sim.Send(new Command(TradeFeature.BuyOf("shard", 3), player));
                sim.Step(2);
                return sim.World.Find<Purse>().Get(player).Message;
            }
            Assert.That(Buy("three-four"), Is.EqualTo("Needs a technology from a mission."));
            Assert.That(Buy(null), Is.Null, "every mission done");
        }

        [Test]
        public void EveryTechnologyAModuleAsksForIsGivenByAMission()
        {
            foreach (var m in Data.Get(ModuleKind.Topic()).Where(m => m.Tech != null))
                Assert.That(Data.Get(MainMission.Topic()).Any(x => x.Gives == m.Tech), Is.True, m.Id);
        }
    }
}
