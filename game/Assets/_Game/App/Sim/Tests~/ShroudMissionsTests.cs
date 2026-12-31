using System;
using System.Collections.Generic;
using System.Linq;
using GD.Core.Sim;
using GD.Data;
using GD.Features.Jump.Sim;
using GD.Features.Mining.Sim;
using GD.Features.Missions.Sim;
using GD.Features.Sol.Sim;
using GD.Features.Trade.Sim;
using NUnit.Framework;

namespace GD.App.Sim.Tests
{
    /// <summary>The last three missions of Shroud on the real game (data/missions.json): To keep the relay (Pyrax to Folio Station), The Tesk price (Oolm Gel out of the salvage, for the Seal Key) and Go on (fly to the Leaving, for the third
    /// Sunlighter map, which opens no way yet). The hand-ins need no Tesk: the orders are Earth's, not the station's trade.</summary>
    public class ShroudMissionsTests
    {
        const string Relay = "to-keep-the-relay", Price = "tesk-price", GoOn = "go-on";
        static readonly DataSet Data = AppSimTests.RepoData();
        static readonly MainMission[] All = Data.Get(MainMission.Topic()).Where(m => !m.Side).ToArray();   // the main story's list
        static readonly string[] Order = All.Select(m => m.Id).ToArray();
        static SystemStation Folio => StarSystem.Find(Data, "setik").Stations.Single(s => s.Name == "Folio Station");
        static MainMission Mission(string id) => All.Single(m => m.Id == id);
        static string[] OldOrder => ShroudThreadsTests.OldOrder;
        Simulation sim;
        int player;

        void Game(string system, Vec2 at, IEnumerable<string> done, Action<SaveData> more = null)
        {
            var save = new SaveData { System = system, X = at.X, Y = at.Y, Level = 40, Xp = 220000, Missions = new MissionsSave { Done = done.ToList(), Track = MissionsFeature.Main } };
            more?.Invoke(save);
            Load(save);
        }

        void Load(SaveData save)
        {
            sim = NewGame.Create(1, Data, out player, save, 0);
            sim.Step(3);
        }

        /// <summary>The game saved as text, read back and built again at the same place.</summary>
        void Reload()
        {
            var rules = GameSave.Rules(Data);
            Load(Save.Read(Save.Write(GameSave.Capture(sim, player, new SaveData(), 0), rules), rules));
        }

        static IEnumerable<string> Before(string mission) => Order.TakeWhile(id => id != mission);
        Orders Now => sim.World.Find<Orders>().Get(player);
        string Next => MissionsFeature.Current(Data, Now)?.Id;
        bool IsOpen(string mission) => MissionsFeature.Side(Data.Get(MainMission.Topic()), Now, mission) != null;
        int Lode => sim.World.Find<Purse>().Get(player).Lode;
        int Antimatter => sim.World.Find<Antimatter>() is { } a && a.Has(player) ? a.Get(player).Amount : 0;
        Stock Cargo => sim.World.Find<Hold>().Get(player).Items;
        Stock Salvage => sim.World.Find<Salvage>().Get(player).Items;

        void Do(string command)
        {
            sim.Send(new Command(command, player));
            sim.Step(2);
        }

        void Give() => Do(MissionsFeature.GiveOf(MissionsFeature.Main));
        void At(Vec2 at) { sim.World.Bodies.Get(player) = Body.At(at); sim.Step(2); }

        /// <summary>Hands in all of the current collect mission at Folio Station.</summary>
        void Bring()
        {
            var m = MissionsFeature.Current(Data, Now);
            At(Folio.At);
            (m.Salvaged ? Salvage : Cargo).Add(m.Resource, m.N - Now.Progress);
            Give();
        }

        string FlagSystem()
        {
            var flags = new List<OrderFlag>();
            OrderFlags.Of(Data, Now, new Bearings("sol", null, r => Held.Count(sim.World, player, r)), flags);
            return OrderFlags.SystemOf(flags, MissionsFeature.Main);
        }

        [Test]
        public void TheyStandInTheOrderOfTheYearPlanAndThePayRises()
        {
            Assert.That(DataSet.Check(AppSimTests.RepoFiles(), FeatureList.Topics()), Is.Empty);
            var tail = new[] { "tesk-ledger", "voice-dark", Relay, Price, "their-harbour", "missing-sun", "what-is-left", "the-listener", "glass-hums", GoOn };
            Assert.That(OldOrder.Skip(OldOrder.Length - tail.Length), Is.EqualTo(tail), "the places in the file stay");
            Assert.That(Order.Skip(Order.Length - 6), Is.EqualTo(new[] { "out-dark", "lights-off", "tesk-ledger", Relay, Price, GoOn }), "the main story of Shroud");
            var from = tail.Skip(1).Select(id => Data.Get(MainMission.Topic()).Single(m => m.Id == id)).ToArray();
            for (var i = 1; i < from.Length; i++)
            {
                Assert.That(from[i].Lode, Is.GreaterThan(from[i - 1].Lode), from[i].Id);
                Assert.That(from[i].Antimatter, Is.GreaterThanOrEqualTo(from[i - 1].Antimatter), from[i].Id);
                Assert.That(from[i].Rec, Is.GreaterThanOrEqualTo(from[i - 1].Rec), from[i].Id);
            }
            Assert.That((Mission(Relay).Resource, Mission(Relay).N, Mission(Price).Resource, Mission(Price).N), Is.EqualTo(("pyrax", 150, "gel", 40)));
            Assert.That((Mission(Price).Gives, Mission(Price).GivesName, Mission(GoOn).Gives, Mission(GoOn).GivesName), Is.EqualTo(("seal-key", "Seal Key", "shroud-map", "Third Sunlighter map")));
        }

        [Test]
        public void SalvageAndAStationAwayFromHomeAreSaidOfTheRightMissions()
        {
            foreach (var m in All.Where(m => m.Kind == MainMission.Collect))
            {
                Assert.That(m.Salvaged, Is.EqualTo(Resource.Find(Data, m.Resource).Src != Resource.Asteroid), m.Id);
                var system = m.StationSystem ?? StartKit.Of(Data).SystemId;
                Assert.That(StarSystem.Find(Data, system).Stations.Select(s => s.Name), Does.Contain(m.Station), m.Id);
            }
        }

        [Test]
        public void ThePyraxGoesInTwoTripsFromWhoSpeaksNoTeskAndNoMoreIsTaken()
        {
            Game("setik", Folio.At, Before(Relay));
            Do(TradeFeature.Sell);
            Assert.That(sim.World.Find<Purse>().Get(player).Message, Is.EqualTo("They speak only Tesk."), "the shop stays shut");
            Give();
            Assert.That(Now.Message, Is.EqualTo("No Pyrax in the hold."));
            Assert.That(FlagSystem(), Is.EqualTo("leaving"));
            var market = sim.World.Find<Market>().Get(player);
            Assert.That(Mission(Relay).Lode, Is.GreaterThan(10 * market.Worth(Resource.Find(Data, "pyrax").Tier, 150)), "far above selling it");
            var (lode, antimatter) = (Lode, Antimatter);

            Cargo.Add("pyrax", 90);
            Give();
            Assert.That((Now.Progress, Cargo.Of("pyrax"), Lode), Is.EqualTo((90, 0, lode)), "paid with the last piece");
            Reload();
            Assert.That((Next, Now.Progress), Is.EqualTo((Relay, 90)));
            Cargo.Add("pyrax", 100);
            Assert.That(FlagSystem(), Is.EqualTo("setik"), "enough of it: to the station");
            Give();
            Assert.That((Next, Cargo.Of("pyrax"), Lode - lode, Antimatter - antimatter), Is.EqualTo((Price, 40, 62000, 30)));
            Give();
            Assert.That(Cargo.Of("pyrax"), Is.EqualTo(40));
        }

        [Test]
        public void TheGelComesOutOfTheSalvageAsksNoRoomAndPaysTheSealKeyOnce()
        {
            Game("setik", Folio.At, Before(Price));
            Assert.That(Readiness.Of(Mission(Price), Now).Cargo, Is.Zero);
            Assert.That(Readiness.Of(Mission(Relay), new Orders()).Cargo, Is.EqualTo(150), "ore still asks room");
            Give();
            Assert.That(Now.Message, Is.EqualTo("No Oolm Gel in your salvage."));
            Assert.That(FlagSystem(), Is.EqualTo("setik"));
            var (lode, antimatter) = (Lode, Antimatter);

            Salvage.Add("gel", 25);
            Give();
            Assert.That((Now.Progress, Salvage.Of("gel"), Techs.Has(sim.World, player, "seal-key")), Is.EqualTo((25, 0, false)));
            Reload();
            Assert.That((Next, Now.Progress, Salvage.Of("gel")), Is.EqualTo((Price, 25, 0)));
            Salvage.Add("gel", 60);
            Give();
            Assert.That((Next, Salvage.Of("gel"), Lode - lode, Antimatter - antimatter), Is.EqualTo((GoOn, 45, 64000, 30)));
            Assert.That(IsOpen("missing-sun"), Is.True);
            Assert.That(Techs.Has(sim.World, player, "seal-key"), Is.True);
            lode = Lode;
            Reload();
            Assert.That((Next, Lode, Salvage.Of("gel"), Techs.Has(sim.World, player, "seal-key")), Is.EqualTo((GoOn, lode, 45, true)));
        }

        [Test]
        public void GoOnEndsTheStoryInTheLeavingAndItsMapOpensNoWay()
        {
            var goal = Mission(GoOn).Goal;
            var leaving = StarSystem.Find(Data, goal.SystemId);
            Game(goal.SystemId, leaving.Start, Before(GoOn), s => s.Home = "narrows");
            Assert.That((Next, FlagSystem()), Is.EqualTo((GoOn, "leaving")), "not done where you arrive");
            var warn = leaving.Hole.Radius * Data.Get(JumpTuning.Topic()).Single().WarnFactor;
            Assert.That(goal.At.Length - goal.Radius, Is.GreaterThan(warn), "the place is clear of the hole's question");
            var (lode, antimatter) = (Lode, Antimatter);
            At(goal.At);
            Assert.That((Next, Lode - lode, Antimatter - antimatter), Is.EqualTo(((string)null, 90000, 45)));
            Assert.That(Techs.Has(sim.World, player, "shroud-map"), Is.True);
            Assert.That(JumpFeature.Of(sim).LeadsOn(sim.World, player), Is.False, "the Halo is not built");
            Assert.That(Data.Get(StarSystem.Topic()).Any(s => s.Hole?.On?.Technology == "shroud-map"), Is.False);
            Reload();
            Assert.That((Next, Techs.Has(sim.World, player, "shroud-map"), JumpFeature.Of(sim).LeadsOn(sim.World, player)), Is.EqualTo(((string)null, true, false)));
        }

        /// <summary>Saves made before these missions were in the game (none of the three done), with the mission that was current then: what is done stays done with what it gave, nothing is paid twice, the new orders come first and the
        /// story then goes on where it was.</summary>
        [TestCase("tesk-ledger")]
        [TestCase("voice-dark")]
        [TestCase("their-harbour")]
        [TestCase("the-listener")]
        [TestCase(null)]
        public void AnOldSaveKeepsWhatItDidAndGoesOnWhereItWas(string was)
        {
            var done = OldOrder.Where(id => id != Relay && id != Price && id != GoOn).TakeWhile(id => id != was).ToArray();
            Game("setik", Folio.At, done, s => { s.Lode = 777; s.Missions.Track = was == null ? "" : MissionsFeature.Main; });
            Assert.That(Now.MainDone.Concat(Now.SideDone), Is.EquivalentTo(done));
            Assert.That((Lode, Antimatter), Is.EqualTo((777, 0)), "nothing is paid again");
            Assert.That(Techs.Has(sim.World, player, "umbra-harbour"), Is.EqualTo(done.Contains("their-harbour")), "an opened harbour stays open");
            Assert.That((Techs.Has(sim.World, player, "seal-key"), Techs.Has(sim.World, player, "shroud-map")), Is.EqualTo((false, false)));
            var first = Order.First(id => !done.Contains(id));
            Assert.That(Next, Is.EqualTo(first));
            if (was == "voice-dark" || was == "the-listener") Assert.That(IsOpen(was), Is.True, "what was current then is open beside the story");
            if (was == "tesk-ledger") { Assert.That(first, Is.EqualTo(was), "before the new ones nothing changes"); return; }

            Assert.That(first, Is.EqualTo(Relay));
            Bring();
            Bring();
            Assert.That((Next, Lode, Antimatter), Is.EqualTo((GoOn, 777 + 62000 + 64000, 60)));
            Assert.That(Now.MainDone.Count + Now.SideDone.Count, Is.EqualTo(done.Length + 2));
            if (was != null) Assert.That(IsOpen(was), Is.True, "the harbour waited for The Tesk price");
        }
    }
}
