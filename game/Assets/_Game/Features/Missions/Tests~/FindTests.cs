using System.Linq;
using GD.App.Sim;
using GD.App.Sim.Tests;
using GD.Core.Sim;
using GD.Data;
using GD.Features.Missions.Sim;
using NUnit.Framework;

namespace GD.Features.Missions.Tests
{
    /// <summary>The fourth main mission, "An impossible star" (data/missions.json, kind find): nothing to load and no station; being inside its place in the right system finishes it by itself.</summary>
    public class FindTests
    {
        static readonly DataSet Data = AppSimTests.RepoData();
        static readonly MainMission Mission = Data.Get(MainMission.Topic()).Single(m => m.Id == "impossible-star");

        static SaveData After(string system) => new SaveData { System = system, Missions = new MissionsSave { Done = { "night-shift", "past-mars", "copper" } } };

        static Simulation Game(string system, out int player)
        {
            var sim = new Simulation(1, FeatureList.Systems(Data, true, system));
            player = NewGame.Start(sim, Data, After(system), 0);
            sim.Step(2);
            return sim;
        }

        static ref Orders Orders(Simulation sim, int player) => ref sim.World.Find<Orders>().Get(player);
        static void Put(Simulation sim, int player, Vec2 at) => sim.World.Bodies.Get(player) = Body.At(at);

        [Test]
        public void TheImpossibleStarIsTheFourthMissionAFindInTheFenceWithNoCargoAndNoStation()
        {
            Assert.That(Data.Get(MainMission.Topic()).Select(m => m.Id).Take(4), Is.EqualTo(new[] { "night-shift", "past-mars", "copper", "impossible-star" }));
            Assert.That((Mission.Kind, Mission.Delivers, Mission.Loads, Mission.Cargo, Mission.Station), Is.EqualTo(("find", true, false, (string)null, "")));
            Assert.That((Mission.Goal.SystemId, Mission.Goal.Who), Is.EqualTo(("fence", "the impossible star")));
            Assert.That(Mission.Lode, Is.GreaterThan(0));
            var fence = GD.Features.Sol.Sim.StarSystem.Find(Data, "fence");
            Assert.That((Mission.Goal.At - fence.Middle).Length, Is.LessThan(Mission.Goal.Radius), "the place holds the star of the Fence");
        }

        [Test]
        public void FlyingIntoThePlaceFinishesItPaysAndTheHandInKeyHasNothingToDo()
        {
            var sim = Game("fence", out var p);
            Assert.That(MissionsFeature.Current(Data, Orders(sim, p)).Id, Is.EqualTo("impossible-star"));
            sim.Send(new Command(MissionsFeature.GiveOf(MissionsFeature.Main), p));
            sim.Step(2);
            Assert.That(Orders(sim, p).Message, Does.Contain("fly to the impossible star"));
            var lode = sim.World.Find<Wallet>().Get(p).Lode;
            Put(sim, p, Mission.Goal.At + new Vec2(Mission.Goal.Radius + 1f, 0));
            sim.Step(3);
            Assert.That(Orders(sim, p).MainDone.Count, Is.EqualTo(3), "just outside the place: not yet");
            Put(sim, p, Mission.Goal.At + new Vec2(Mission.Goal.Radius - 1f, 0));
            sim.Step(3);
            var o = Orders(sim, p);
            Assert.That(o.MainDone, Is.EqualTo(new[] { "night-shift", "past-mars", "copper", "impossible-star" }));
            Assert.That(sim.World.Find<Wallet>().Get(p).Lode, Is.EqualTo(lode + Mission.Lode));
            Assert.That(MissionsFeature.Current(Data, o), Is.Null, "the chain stops here until the Sieve is built");
        }

        [Test]
        public void TheSamePointInAnotherSystemDoesNothing()
        {
            var sim = Game("narrows", out var p);
            Put(sim, p, Mission.Goal.At);
            sim.Step(5);
            Assert.That(Orders(sim, p).MainDone.Count, Is.EqualTo(3));
        }
    }
}
