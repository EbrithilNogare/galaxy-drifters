using System.Linq;
using GD.App.Sim;
using GD.App.Sim.Tests;
using GD.Core.Sim;
using GD.Data;
using GD.Features.Missions.Sim;
using NUnit.Framework;

namespace GD.Features.Missions.Tests
{
    /// <summary>The sixth main mission, "A pulse in the Fence" (data/missions.json, kind find, secret): it opens after The Sieve, being within 160 of the Sunlighter base finishes it and it gives crossing.</summary>
    public class PulseTests
    {
        static readonly DataSet Data = AppSimTests.RepoData();
        static readonly MainMission Mission = Data.Get(MainMission.Topic()).Single(m => m.Id == "pulse");
        static readonly string[] Before = { "night-shift", "past-mars", "copper", "impossible-star", "sieve" };

        static Simulation Game(string system, out int player, string[] done = null)
        {
            var save = new SaveData { System = system, Missions = new MissionsSave() };
            save.Missions.Done.AddRange(done ?? Before);
            var sim = new Simulation(1, FeatureList.Systems(Data, true, system));
            player = NewGame.Start(sim, Data, save, 0);
            sim.Step(2);
            return sim;
        }

        static ref Orders Orders(Simulation sim, int player) => ref sim.World.Find<Orders>().Get(player);
        static void Put(Simulation sim, int player, Vec2 at) => sim.World.Bodies.Get(player) = Body.At(at);

        [Test]
        public void ItIsTheSixthMissionASecretFindAtTheSunlighterBaseThatGivesCrossingAtTheTechnologysLevel()
        {
            Assert.That(Data.Get(MainMission.Topic()).Where(m => m.Arc == "milky").Select(m => m.Id).Last(), Is.EqualTo("pulse"));
            Assert.That((Mission.Kind, Mission.Secret, Mission.Gives, Mission.Goal.SystemId, Mission.Goal.Radius), Is.EqualTo(("find", true, "crossing", "fence", 160f)));
            Assert.That(Mission.Needs.Level, Is.EqualTo(Data.Get(Technology.Topic()).Single(t => t.Id == "crossing").Level));
        }

        [Test]
        public void ItOpensWhenTheSieveIsDoneNotBefore()
        {
            var sim = Game("fence", out var p);
            Assert.That(MissionsFeature.Current(Data, Orders(sim, p)).Id, Is.EqualTo("pulse"));
            var early = Game("fence", out var q, Before.Take(4).ToArray());
            Assert.That(MissionsFeature.Current(Data, Orders(early, q)).Id, Is.EqualTo("sieve"));
        }

        [Test]
        public void FlyingWithin160OfTheBaseFinishesItGivesCrossingAndKeepsTheHistory()
        {
            var sim = Game("fence", out var p);
            var missions = Data.Get(MainMission.Topic());
            Assert.That(MissionsFeature.Owns(missions, Orders(sim, p), "crossing"), Is.False);
            var lode = sim.World.Find<Wallet>().Get(p).Lode;
            Put(sim, p, Mission.Goal.At + new Vec2(Mission.Goal.Radius + 1f, 0));
            sim.Step(3);
            Assert.That(Orders(sim, p).MainDone, Does.Not.Contain("pulse"), "just outside: not yet");
            Put(sim, p, Mission.Goal.At + new Vec2(Mission.Goal.Radius - 1f, 0));
            sim.Step(3);
            var o = Orders(sim, p);
            Assert.That(o.MainDone, Does.Contain("pulse"));
            Assert.That(MissionsFeature.Owns(missions, o, "crossing"), Is.True);
            Assert.That(sim.World.Find<Wallet>().Get(p).Lode, Is.EqualTo(lode + Mission.Lode));
            Assert.That(Mission.Learn, Does.StartWith("Something older than Earth"));
        }

        [Test]
        public void ElsewhereInTheFenceFarFromTheBaseDoesNothing()
        {
            var sim = Game("fence", out var p);
            Put(sim, p, new Vec2(-25f, -250f));
            sim.Step(5);
            Assert.That(Orders(sim, p).MainDone, Does.Not.Contain("pulse"));
            var other = Game("narrows", out var q);
            Put(other, q, Mission.Goal.At);
            other.Step(5);
            Assert.That(Orders(other, q).MainDone, Does.Not.Contain("pulse"));
        }
    }
}
