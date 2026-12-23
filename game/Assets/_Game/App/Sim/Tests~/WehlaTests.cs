using System.Linq;
using GD.Core.Sim;
using GD.Data;
using GD.Features.Missions.Sim;
using GD.Features.Sol.Sim;
using GD.Features.Trade.Sim;
using GD.Features.Webs.Sim;
using NUnit.Framework;

namespace GD.App.Sim.Tests
{
    /// <summary>Wehla, the Wenna home (docs/design/03-universe-zones.md → Wehla): behind the Burn, calm until you shoot, a station that speaks Wenna, a great web, their books; and the missions of the Ember arm west of the Swallow.</summary>
    public class WehlaTests
    {
        static readonly DataSet Data = AppSimTests.RepoData();
        static StarSystem Wehla => StarSystem.Find(Data, "wehla");
        Simulation sim;
        int player;

        void Game(string system, Vec2 at, string next)
        {
            var save = new SaveData { System = system, X = at.X, Y = at.Y, Level = 20, Xp = 60000 };
            save.Missions = new MissionsSave { Done = Data.Get(MainMission.Topic()).Select(m => m.Id).TakeWhile(id => id != next).ToList(), Track = MissionsFeature.Main };
            sim = NewGame.Create(1, Data, out player, save, 0);
            sim.Step(5);
        }

        bool Done(string id) => sim.World.Find<Orders>().Get(player).MainDone.Contains(id);

        [Test]
        public void ItLiesBehindTheBurnAndItsStationSpeaksWenna()
        {
            Assert.That(DataSet.Check(AppSimTests.RepoFiles(), FeatureList.Topics()), Is.Empty);
            Assert.That((Wehla.Zone, Wehla.Stations.Single().Race), Is.EqualTo(("frontier", "wenna")));
            Assert.That(Travel.Gates(Data, "wehla").Select(g => g.Target), Is.EqualTo(new[] { "burn" }), "Ulwen is not built yet");
            Assert.That(TradeFeature.ShopAt(Data, Wehla.Stations[0].Name), Is.Not.Null);
            Assert.That((Wehla.Stations[0].At - Wehla.Start).Length - Wehla.Stations[0].Cells / 2f, Is.InRange(0f, 40f));
        }

        [Test]
        public void TheHeartOfTheWebGivesTheSilkCargoAndTwentyWennaPieces()
        {
            Game("wehla", Wehla.Start, "slowly-wehla");
            var web = Data.Get(Web.Topic()).Single(w => w.Id == "wehla-heart");
            sim.World.Bodies.Get(player) = Body.At(web.At + new Vec2(40f, 0f));
            sim.Step(3);
            Assert.That((web.Holds(sim.World.Bodies.Get(player).Pos), Done("slowly-wehla")), Is.EqualTo((true, false)), "in the web, not at its heart");
            sim.World.Bodies.Get(player) = Body.At(web.At);
            sim.Step(3);
            var pieces = sim.World.Find<BookPieces>().Get(player);
            Assert.That((Done("slowly-wehla"), pieces.Count[System.Array.IndexOf(pieces.Races, "wenna")], pieces.Count[0]), Is.EqualTo((true, 20, 0)));
            Assert.That(Techs.Has(sim.World, player, "silk-cargo"), Is.True);
        }

        [Test]
        public void TheBurnIsDoneAtItsWesternFront()
        {
            var front = Data.Get(MainMission.Topic()).Single(m => m.Id == "burn").Goal.At;
            Game("burn", StarSystem.Find(Data, "burn").Start, "burn");
            Assert.That(Done("burn"), Is.False);
            sim.World.Bodies.Get(player) = Body.At(front);
            sim.Step(2);
            Assert.That(Done("burn"), Is.True);
        }
    }
}
