using System.Linq;
using GD.Core.Sim;
using GD.Data;
using GD.Features.Lab.Sim;
using GD.Features.SystemRules.Sim;
using NUnit.Framework;

namespace GD.App.Sim.Tests
{
    /// <summary>The research that the xenon collector's level 9 opens, in the whole game: it can be studied only then, and brings twice the xenon in a dark system, in no other, and also for the hours the game was closed there.</summary>
    public class DarkXenonTests
    {
        const string Id = "darkxenon";
        static readonly DataSet Data = AppSimTests.RepoData();

        static Simulation Game(string system, int xenonLevel, bool done, out LabRoom room, long away = 0, int pilot = 40)
        {
            var save = new SaveData { System = system, Level = pilot, Xp = 280 * pilot * (pilot - 1) / 2 };
            var plan = new LabPlan(Data);
            var first = NewGame.Create(1, Data, out var p, save, 0);
            first.Step(2);
            var lab = LabFeature.RoomOf(first.World, p);
            for (var g = 0; g < plan.Gases; g++) { lab.Level[g] = g == plan.PartOf(Xenon.Gas) ? xenonLevel : 5; lab.Gas[g] = 0; }
            if (done) lab.Finished[plan.TopicOf(Id)] = true;
            save.Lab = LabFeature.Export(first.World, p, 1000);
            var sim = NewGame.Create(1, Data, out p, save, 1000 + away);
            room = LabFeature.RoomOf(sim.World, p);
            return sim;
        }

        static long Gathers(string system, bool done, string gas = Xenon.Gas) { Game(system, 9, done, out var room).Step(1); return room.Gain(room.Plan.PartOf(gas)); }

        [Test]
        public void ItBringsTwiceTheXenonInADarkSystemOnly()
        {
            Assert.That(Gathers("lohun", true), Is.EqualTo(2 * Gathers("lohun", false)), "the Oolm's dark");
            Assert.That(Gathers("uloh", true), Is.EqualTo(2 * Gathers("uloh", false)), "the Umbra's");
            Assert.That(Gathers("sol", true), Is.EqualTo(Gathers("sol", false)), "a lit system");
            Assert.That(Gathers("lohun", true, "neon"), Is.EqualTo(Gathers("lohun", false, "neon")), "no other gas");
        }

        [Test]
        public void TheHoursTheGameWasClosedInTheDarkCountToo()
        {
            Game("lohun", 9, true, out var with, 3600);
            Game("lohun", 9, false, out var without, 3600);
            var tank = with.Plan.PartOf(Xenon.Gas);
            Assert.That(without.Gas[tank], Is.GreaterThan(0));
            Assert.That(with.Gas[tank], Is.EqualTo(2 * without.Gas[tank]));
        }

        [TestCase(8, false)]
        [TestCase(9, true)]
        public void TheXenonCollectorsLevelNineOpensIt(int level, bool opens)
        {
            var sim = Game("lohun", level, false, out var room);
            sim.Send(new Command(LabFeature.StudyOf(Id), 1));
            sim.Step(1);
            Assert.That(room.ResTopic == room.Plan.TopicOf(Id), Is.EqualTo(opens));
            if (!opens) { Assert.That(room.Message, Is.EqualTo("Needs the xenon collector at level 9.")); return; }
            room.ResLeft = 1;
            var before = room.Gain(room.Plan.PartOf(Xenon.Gas));
            sim.Step(2);
            Assert.That((room.Finished[room.Plan.TopicOf(Id)], room.Gain(room.Plan.PartOf(Xenon.Gas))), Is.EqualTo((true, 2 * before)), "from the tick it is done");
        }

        [Test]
        public void EveryRuleAResearchNamesIsARuleOfASystem()
        {
            var rules = Data.Get(SystemRule.Topic()).Select(r => r.Id).ToArray();
            foreach (var r in Data.Get(Research.Topic())) if (r.In != null) Assert.That(rules, Does.Contain(r.In), r.Id);
        }
    }
}
