using GD.App.Sim.Tests;
using GD.Core.Sim;
using GD.Features.Levels.Sim;
using NUnit.Framework;

namespace GD.Features.Levels.Tests
{
    /// <summary>Levels: level n needs n x perLevel XP for the next (data/levels.json); an event the data names pays its XP. Built on its own (no Mining, no Trade): the events are made by hand.</summary>
    public class LevelsTests
    {
        sealed class Maker : ISystem
        {
            public string Type;
            public int Entity;
            public void Tick(Simulation sim) { if (Type != null) { sim.Emit(new Event(Type, Entity)); Type = null; } }
        }

        [Test]
        public void TheThresholdsAre55Then110Then165AndSoOn()
        {
            Assert.That((LevelsFeature.LevelOf(0, 55, out var h, out var n), h, n), Is.EqualTo((1, 0, 55)));
            Assert.That((LevelsFeature.LevelOf(54, 55, out h, out n), h, n), Is.EqualTo((1, 54, 55)));
            Assert.That((LevelsFeature.LevelOf(55, 55, out h, out n), h, n), Is.EqualTo((2, 0, 110)));
            Assert.That((LevelsFeature.LevelOf(164, 55, out h, out n), h, n), Is.EqualTo((2, 109, 110)));
            Assert.That((LevelsFeature.LevelOf(165, 55, out h, out n), h, n), Is.EqualTo((3, 0, 165)));
        }

        static int PerLevel() => LevelTuning.Of(AppSimTests.RepoData()).PerLevel;

        [Test]
        public void AnEventOfTheDataPaysItsXpAndTheLevelUpIsAnnouncedOnce()
        {
            var data = AppSimTests.RepoData();
            var per = PerLevel();
            var maker = new Maker();
            var sim = new Simulation(1, maker, new LevelsSystem(data));
            var player = sim.World.Create();
            sim.World.Ships.Set(player, new Ship { Class = "nano" });
            var ups = 0;
            for (int i = 0; i < per + 1; i++)
            {
                maker.Type = "ore.taken"; maker.Entity = player;
                sim.Step();
                foreach (var e in sim.Events.Items) if (e.Type == LevelsFeature.Up) ups++;
            }
            ref var x = ref sim.World.Find<Experience>().Get(player);
            Assert.That((x.Xp, x.Level, ups), Is.EqualTo((per + 1, 2, 1)), "1 XP a rock: perLevel rocks make level 2");
            maker.Type = "something.else"; maker.Entity = player;
            sim.Step();
            Assert.That(sim.World.Find<Experience>().Get(player).Xp, Is.EqualTo(per + 1), "an event the data does not name pays nothing");
        }

        [Test]
        public void TheGrantCommandAddsXpAtOnceAndAnnouncesTheLevel()
        {
            var sim = new Simulation(1, new LevelsSystem(AppSimTests.RepoData()));
            var player = sim.World.Create();
            sim.World.Ships.Set(player, new Ship { Class = "nano" });
            sim.Step();
            sim.Send(new Command(LevelsFeature.Grant, player, new Vec2(PerLevel() + 5, 0)));
            sim.Step(2);
            var x = sim.World.Find<Experience>().Get(player);
            Assert.That((x.Level, x.Xp), Is.EqualTo((2, PerLevel() + 5)));
        }

        [Test]
        public void TheXpEarnedInAllWhenALevelBeginsIsWhatMakesThatLevel()
        {
            var tuning = LevelTuning.Of(AppSimTests.RepoData());
            for (var n = 1; n <= tuning.Last + 5; n++)
            {
                var total = (int)LevelsFeature.TotalAt(n, tuning.PerLevel);
                Assert.That((LevelsFeature.LevelOf(total, tuning.PerLevel, out var have, out _), have), Is.EqualTo((n, 0)));
            }
        }

        [Test]
        public void TheLastLevelOpensAfterEveryShipAndMark()
        {
            var data = AppSimTests.RepoData();
            var last = LevelTuning.Of(data).Last;
            foreach (var ship in data.Get(Ships.Topic())) Assert.That(ship.Level, Is.LessThanOrEqualTo(last), ship.Id);
            foreach (var mark in data.Get(Mark.Topic())) Assert.That(mark.Level, Is.LessThanOrEqualTo(last), mark.Name);
        }

        [Test]
        public void TheLevelIsAlsoCoreRankForFeaturesThatOnlyReadIt()
        {
            var sim = new Simulation(1, new LevelsSystem(AppSimTests.RepoData()));
            var player = sim.World.Create();
            sim.World.Ships.Set(player, new Ship { Class = "nano" });
            sim.Step();
            Assert.That(sim.World.Find<Rank>().Get(player).Level, Is.EqualTo(1));
            sim.Send(new Command(LevelsFeature.Grant, player, new Vec2(PerLevel() + 5, 0)));
            sim.Step(2);
            Assert.That(sim.World.Find<Rank>().Get(player).Level, Is.EqualTo(2));
        }
    }
}
