using GD.App.Sim;
using GD.App.Sim.Tests;
using GD.Core.Sim;
using GD.Data;
using GD.Features.Missions.Sim;
using NUnit.Framework;

namespace GD.Features.Missions.Tests
{
    /// <summary>The one rule of the hand-in command (<see cref="HandIn.Of"/>, asked by the Sim and by the Missions screen) and the worth of cargo at a price with a fraction.</summary>
    public class HandInTests
    {
        static readonly DataSet Data = AppSimTests.RepoData();

        static Simulation Game(out int player, DataSet data = null)
        {
            var sim = NewGame.Create(1, data ?? Data, out player);
            sim.Step(2);
            sim.World.Bodies.Get(player) = Body.At(sim.World.Bodies.Get(2).Pos);
            return sim;
        }

        static ref Orders Orders(Simulation sim, int player) => ref sim.World.Find<Orders>().Get(player);
        static Stock Hold(Simulation sim, int player) => sim.World.Find<Hold>().Get(player).Items;

        static HandIn Ask(Simulation sim, int player, string order) =>
            HandIn.Of(sim.World, ContractTuning.Of(Data), Data.Get(MainMission.Topic()), "sol", player, order, Orders(sim, player));

        static void Do(Simulation sim, int player, string type)
        {
            sim.Send(new Command(type, player));
            sim.Step(2);
        }

        [Test]
        public void EnoughCargoGivesOnlyWhatIsWanted()
        {
            var sim = Game(out var p);
            Hold(sim, p).Add("iron", 200);
            var hand = Ask(sim, p, MissionsFeature.Main);
            Assert.That((hand.Ok, hand.Station, hand.Resource, hand.Left, hand.Take), Is.EqualTo((true, "Earth Station", "iron", 115, 115)));
            Do(sim, p, MissionsFeature.GiveOf(MissionsFeature.Main));
            Assert.That(Hold(sim, p).Of("iron"), Is.EqualTo(85));
        }

        [Test]
        public void TooLittleCargoGivesAPartAndNoneIsRefused()
        {
            var sim = Game(out var p);
            Assert.That(Ask(sim, p, MissionsFeature.Main).Refusal, Is.EqualTo(HandInRefusal.NoCargo));
            Do(sim, p, MissionsFeature.GiveOf(MissionsFeature.Main));
            Assert.That(Orders(sim, p).Message, Is.EqualTo("No Iron in the hold."));
            Hold(sim, p).Add("iron", 15);
            Assert.That((Ask(sim, p, MissionsFeature.Main).Ok, Ask(sim, p, MissionsFeature.Main).Take), Is.EqualTo((true, 15)));
            Do(sim, p, MissionsFeature.GiveOf(MissionsFeature.Main));
            Assert.That((Orders(sim, p).Progress, Ask(sim, p, MissionsFeature.Main).Left), Is.EqualTo((15, 100)));
        }

        [Test]
        public void AwayFromTheStationNothingIsGiven()
        {
            var sim = Game(out var p);
            Hold(sim, p).Add("iron", 200);
            sim.World.Bodies.Get(p) = Body.At(new Vec2(0, 300));
            var hand = Ask(sim, p, MissionsFeature.Main);
            Assert.That((hand.Refusal, hand.Station), Is.EqualTo((HandInRefusal.Station, "Earth Station")));
            Do(sim, p, MissionsFeature.GiveOf(MissionsFeature.Main));
            Assert.That((Orders(sim, p).Message, Hold(sim, p).Of("iron")), Is.EqualTo(("Hand it in at Earth Station.", 200)));
        }

        [Test]
        public void SeveralOrdersAtOneDockShareTheSameCargo()
        {
            var sim = Game(out var p);
            Do(sim, p, MissionsFeature.AcceptOf(0));
            Do(sim, p, MissionsFeature.AcceptOf(0));
            var first = Orders(sim, p).Active[0].N;
            Hold(sim, p).Add("iron", first + 10);
            foreach (var order in new[] { MissionsFeature.Main, "c0", "c1" }) Assert.That(Ask(sim, p, order).Ok, Is.True, order);
            Assert.That(Ask(sim, p, "c2").Refusal, Is.EqualTo(HandInRefusal.NoOrder));
            Do(sim, p, MissionsFeature.GiveOf("c0"));
            Assert.That((Ask(sim, p, MissionsFeature.Main).Take, Ask(sim, p, "c0").Take), Is.EqualTo((10, 10)), "c1 is now c0");
            Do(sim, p, MissionsFeature.GiveOf(MissionsFeature.Main));
            Assert.That((Ask(sim, p, MissionsFeature.Main).Refusal, Ask(sim, p, "c0").Refusal), Is.EqualTo((HandInRefusal.NoCargo, HandInRefusal.NoCargo)));
        }

        [Test]
        public void APriceWithAFractionIsCutToTheSameLodeInASaleAndInAMission()
        {
            var files = AppSimTests.RepoFiles();
            var trade = files["trade"];
            files["trade"] = trade.Replace("[0, 1, 2,", "[0, 1.9, 2,");
            Assert.That(files["trade"], Is.Not.EqualTo(trade), "data/trade.json changed its form");
            var data = DataSet.Load(files, FeatureList.Topics());
            var sim = Game(out var p, data);
            var market = sim.World.Find<Market>().Get(p);
            Hold(sim, p).Add("iron", 3);
            var lode = sim.World.Find<Wallet>().Get(p).Lode;
            Do(sim, p, "trade.sell:iron:3");
            var sold = sim.World.Find<Wallet>().Get(p).Lode - lode;
            Assert.That((sold, MissionsFeature.Worth(data, market, "iron", 3)), Is.EqualTo((5, 5)), "3 x 1.9 = 5.7");
            var t = ContractTuning.Of(data);
            Assert.That(MissionsFeature.Pay(data, t, market, "iron", 3), Is.EqualTo(6), "3 x 1.9 x 1.2 = 6.84");
        }
    }
}
