using System.Linq;
using GD.Core.Sim;
using GD.Data;
using GD.Features.Jump.Sim;
using GD.Features.Missions.Sim;
using GD.Features.Sol.Sim;
using NUnit.Framework;

namespace GD.App.Sim.Tests
{
    /// <summary>The Sunlighter base in the Fence (data/systems.json "landmarks"; docs/design/11-models.md): a landmark on the play plane, found by the find step of a mission that names its place, and the technology "crossing" that a mission can give (data/technologies.json).
    /// Neither the base nor the technology does anything yet: the mission is card "a pulse in the Fence" and the crossing card "black-hole-crossing".</summary>
    public class SunlighterBaseTests
    {
        const string Pulse = "pulse-test";

        static readonly DataSet Data = AppSimTests.RepoData();

        static Landmark Base() => StarSystem.Find(Data, "fence").Landmarks.Single();

        /// <summary>The repo's data with one more main mission after the Sieve: a find of the base from 160 cells that gives the crossing and asks level 14.</summary>
        static DataSet WithPulse(string technology = "crossing")
        {
            var files = AppSimTests.RepoFiles();
            var b = Base();
            var mission = "  { \"id\": \"" + Pulse + "\", \"thread\": \"milky\", \"name\": \"A pulse in the Fence\", \"kind\": \"find\", \"lode\": 0,\n" +
                "    \"to\": { \"system\": \"fence\", \"where\": \"The Fence\", \"x\": " + b.At.X + ", \"y\": " + b.At.Y + ", \"radius\": 160, \"who\": \"the base\" }, \"needs\": { \"level\": 14 },\n" +
                "    \"gives\": \"" + technology + "\", \"givesName\": \"Crossing\", \"ask\": \"Find it.\", \"learn\": \"It was waiting.\" }";
            files["missions"] = files["missions"].TrimEnd().TrimEnd(']') + ",\n" + mission + "\n]";
            return DataSet.Load(files, FeatureList.Topics());
        }

        static SaveData AfterTheSieve(string system) => new SaveData { System = system, Level = 14, Missions = new MissionsSave { Done = { "night-shift", "past-mars", "copper", "impossible-star", "sieve" } } };

        static Simulation Game(DataSet data, string system, out int player)
        {
            var sim = new Simulation(1, FeatureList.Systems(data, true, system));
            player = NewGame.Start(sim, data, AfterTheSieve(system), 0);
            sim.Step(2);
            return sim;
        }

        static ref Orders Orders(Simulation sim, int player) => ref sim.World.Find<Orders>().Get(player);
        static void Put(Simulation sim, int player, Vec2 at) => sim.World.Bodies.Get(player) = Body.At(at);

        [Test]
        public void TheBaseStandsOnlyInTheFenceTwoHundredCellsAcross()
        {
            Assert.That(DataSet.Check(AppSimTests.RepoFiles(), FeatureList.Topics()), Is.Empty);
            var all = Data.Get(StarSystem.Topic()).Where(s => s.Landmarks.Length > 0).ToArray();
            Assert.That(all.Select(s => s.Id), Is.EqualTo(new[] { "fence" }), "no other system has a landmark");
            Assert.That((Base().Id, Base().Model, Base().Cells), Is.EqualTo(("sunlighter-base", "base_sunlighter", 200f)));
        }

        [Test]
        public void ItStandsClearOfTheStationTheStartTheHomesTheStarAndTheJumpRing()
        {
            var fence = StarSystem.Find(Data, "fence");
            var b = Base();
            var half = b.Cells / 2f;
            foreach (var s in fence.Stations) Assert.That((b.At - s.At).Length, Is.GreaterThan(half + s.Cells / 2f + 40f), "room round the station");
            Assert.That((b.At - fence.Start).Length, Is.GreaterThan(half + 100f), "not on top of the start");
            foreach (var h in fence.Homes) Assert.That((b.At - h.At).Length, Is.GreaterThan(half + h.Radius), $"not in {h.Id}");
            Assert.That((b.At - fence.Middle).Length, Is.GreaterThan(half + 150f), "not over the star's place (the impossible star's find)");
            var ring = JumpTuning.Of(Data).RingStart * Chart.Radius(Data, fence);
            Assert.That((b.At - fence.Middle).Length + half, Is.LessThan(ring), "wholly inside the jump ring, so no arc crosses it");
        }

        [Test]
        public void ItIsNoEntityNoStationAndNoEnemyOfItsOwn()
        {
            var sim = Game(Data, "fence", out _);
            var stations = sim.World.Find<Station>();
            Assert.That(Enumerable.Range(1, sim.World.NextId - 1).Count(stations.Has), Is.EqualTo(1), "the one station is Stile's");
            var inside = Enumerable.Range(2, sim.World.NextId - 2).Count(id => sim.World.Bodies.Has(id) && (sim.World.Bodies.Get(id).Pos - Base().At).Length < 1f);
            Assert.That(inside, Is.EqualTo(0), "no entity stands at its middle: it is drawn, not simulated");
        }

        [Test]
        public void AFindStepThatNamesItsPlaceFindsItFromItsRangeAndOnlyInTheFence()
        {
            var data = WithPulse();
            Assert.That(DataSet.Check(AppSimTests.RepoFiles(), FeatureList.Topics()), Is.Empty);
            var mission = data.Get(MainMission.Topic()).Single(m => m.Id == Pulse);
            var sim = Game(data, "fence", out var p);
            Assert.That(MissionsFeature.Current(data, Orders(sim, p)).Id, Is.EqualTo(Pulse));
            Put(sim, p, Base().At + new Vec2(161f, 0));
            sim.Step(3);
            Assert.That(Orders(sim, p).MainDone, Does.Not.Contain(Pulse), "just beyond its range");
            Put(sim, p, Base().At + new Vec2(159f, 0));
            sim.Step(3);
            Assert.That(Orders(sim, p).MainDone, Does.Contain(Pulse), "within it");
            var narrows = Game(data, "narrows", out var q);
            Put(narrows, q, mission.Goal.At);
            narrows.Step(5);
            Assert.That(Orders(narrows, q).MainDone, Does.Not.Contain(Pulse), "the same point in another system finds nothing");
        }

        [Test]
        public void TheCrossingIsATechnologyOfLevel14ThatNobodyOwnsUntilAMissionGivesIt()
        {
            var tech = Technology.Find(Data, "crossing");
            Assert.That((tech.Name, tech.Level), Is.EqualTo(("Black-hole crossing", 14)));
            var none = new Orders { MainDone = new System.Collections.Generic.List<string>() };
            Assert.That(MissionsFeature.Owns(Data.Get(MainMission.Topic()), none, "crossing"), Is.False, "locked on a new game");
            var data = WithPulse();
            var missions = data.Get(MainMission.Topic());
            var mission = missions.Single(m => m.Id == Pulse);
            Assert.That((mission.Gives, mission.Needs.Level), Is.EqualTo(("crossing", tech.Level)), "the mission asks the technology's level");
            var sim = Game(data, "fence", out var p);
            Assert.That(MissionsFeature.Owns(missions, Orders(sim, p), "crossing"), Is.False, "before the mission is done");
            Put(sim, p, Base().At);
            bool gave = false;
            for (int i = 0; i < 4; i++) { sim.Step(); foreach (var e in sim.Events.Items) gave |= e.Type == MissionsFeature.GaveOf("crossing"); }
            Assert.That(gave, Is.True, "Missions says the event another feature can listen for");
            Assert.That(MissionsFeature.Owns(missions, Orders(sim, p), "crossing"), Is.True, "after it");
            Assert.That(MissionsFeature.Owns(missions, Orders(sim, p), "jump-drive"), Is.True, "Past Mars is done in this save");
        }

        [Test]
        public void EveryMissionThatGivesATechnologyAsksItsLevelAndAnUnknownOneIsRefused()
        {
            foreach (var m in Data.Get(MainMission.Topic()).Where(m => m.Gives != null))
                Assert.That(m.Needs.Level, Is.GreaterThanOrEqualTo(Technology.Find(Data, m.Gives).Level), m.Id);
            var files = AppSimTests.RepoFiles();
            files["missions"] = files["missions"].Replace("\"gives\": \"jump-drive\"", "\"gives\": \"warp-drive\"");
            Assert.That(DataSet.Check(files, FeatureList.Topics()), Is.Not.Empty, "a mission gives only what data/technologies.json lists");
        }

        [Test]
        public void AnOldSaveFromTheFenceLoadsAndTheBaseChangesNothingInTheWorld()
        {
            var save = AfterTheSieve("fence");
            save.X = Base().At.X; save.Y = Base().At.Y;
            var rules = GameSave.Rules(Data);
            var back = Save.Read(Save.Write(save, rules), rules);
            Assert.That((back.System, back.X, back.Y), Is.EqualTo(("fence", Base().At.X, Base().At.Y)));
            var sim = NewGame.Create(1, Data, out var p, back, 0);
            sim.Step(5);
            Assert.That(sim.World.Bodies.Get(p).Pos.X, Is.EqualTo(Base().At.X).Within(5f), "the pilot stands where the save says, with no wall in the way");
        }
    }
}
