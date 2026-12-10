using System.Collections.Generic;
using GD.App.Sim;
using GD.Core.Sim;
using GD.Data;
using NUnit.Framework;

namespace GD.App.Sim.Tests
{
    public class AppSimTests
    {
        static DataSet NoData() => DataSet.Load(new Dictionary<string, string>(), FeatureList.Topics());

        [Test]
        public void NoFeatureHasTopicsYet() => Assert.That(FeatureList.Topics(), Is.Empty);

        [Test]
        public void ThePlayersShipStartsStillAtTheCentre()
        {
            var sim = NewGame.Create(1, NoData(), out var player);
            ref var b = ref sim.World.Bodies.Get(player);
            Assert.That((b.Pos, b.Prev, b.Vel), Is.EqualTo((Vec2.Zero, Vec2.Zero, Vec2.Zero)));
        }

        [Test]
        public void ANewGameHasThePlayersShipAsABodyAndTicks()
        {
            var sim = NewGame.Create(1, NoData(), out var player);
            Assert.That(sim.World.Alive(player) && sim.World.Bodies.Has(player));
            sim.World.Bodies.Get(player).Vel = new Vec2(3, 0);
            sim.Step(30);
            Assert.That(sim.Tick, Is.EqualTo(30));
            Assert.That(sim.World.Bodies.Get(player).Pos.X, Is.EqualTo(3f).Within(1e-3f), "Motion is on");
        }

        [Test]
        public void TheSameSeedGivesTheSameGame() =>
            Assert.That(NewGame.Create(5, NoData(), out _).Hash(), Is.EqualTo(NewGame.Create(5, NoData(), out _).Hash()));

        [Test]
        public void TheDataProbeReadsItsRecords() => Assert.That(DataProbe.Run(), Is.EqualTo("ok entries=2"));
    }
}
