using System.Collections.Generic;
using System.Linq;
using GD.App.Sim.Tests;
using GD.Core.Sim;
using GD.Data;
using GD.Features.IceField.Sim;
using NUnit.Framework;

namespace GD.Features.IceField.Tests
{
    /// <summary>The ice field (data/icefields.json): a lane is made from its entry alone, a ship that touches an ice rock is slowed to the lane's share of its top speed and one that does not is left alone, the player's and a
    /// pilot's alike; other things are not slowed; a system with no lane runs nothing; the data refuses what makes no sense. The Sim here is the ice system and Core's Motion only (no other feature).</summary>
    public class IceFieldTests
    {
        const string Lane = @"{ ""id"": ""t"", ""system"": ""t"", ""fromX"": 0, ""fromY"": 0, ""toX"": 300, ""toY"": 0, ""width"": 30, ""count"": 120, ""sizeMin"": 2.5, ""sizeMax"": 4.5, ""seed"": 3,
            ""slow"": 0.4, ""grip"": 8, ""touch"": 1.5, ""tint"": ""#cfe8f3"", ""glow"": 0.1 }";

        static Dictionary<string, string> Files(string lane = Lane)
        {
            var files = AppSimTests.RepoFiles();
            files["icefields"] = "[" + lane + "]";
            return files;
        }

        static DataSet Repo(string lane = Lane) => DataSet.Load(Files(lane), App.Sim.FeatureList.Topics());

        static IceLane TheLane(DataSet data) => data.Get(IceLane.Topic()).Single();

        static Simulation Game(DataSet data, string system, out int ship, Vec2 at, Vec2 vel, string cls = "nano")
        {
            var sim = new Simulation(1, IceFieldFeature.Systems(data, system)[0], new Motion());
            ship = sim.World.Create();
            sim.World.Bodies.Set(ship, Body.At(at));
            sim.World.Bodies.Get(ship).Vel = vel;
            sim.World.Ships.Set(ship, new Ship { Class = cls });
            return sim;
        }

        /// <summary>A point of the lane that touches ice, and one beside the band that touches none.</summary>
        static (Vec2 In, Vec2 Out) Spots(IceLane lane)
        {
            var inside = lane.Rocks[lane.Rocks.Length / 2].At;
            Vec2 free = default;
            for (float x = 10f; x < 290f; x += 0.5f)
                for (float y = -lane.Width / 2f; y <= lane.Width / 2f; y += 0.5f)
                    if (!lane.Touches(new Vec2(x, y))) { free = new Vec2(x, y); return (inside, free); }
            Assert.Fail("the lane has no gap at all");
            return (inside, free);
        }

        static float Top(DataSet data, string cls) => new ShipSpeeds(data).Cells(cls);

        [Test]
        public void ALaneIsMadeFromItsEntryAloneAndTheSameEveryTime()
        {
            var lane = TheLane(Repo());
            Assert.That(lane.Rocks, Has.Length.EqualTo(120));
            Assert.That(lane.Rocks.Select(r => r.At), Is.EqualTo(TheLane(Repo()).Rocks.Select(r => r.At)), "no random number of the Sim: the same lane for every game");
            foreach (var r in lane.Rocks)
            {
                Assert.That(lane.DistanceTo(r.At), Is.LessThanOrEqualTo(15.01f), "inside the band");
                Assert.That(r.Size, Is.InRange(2.5f, 4.5f));
                Assert.That(r.At.X, Is.InRange(-0.01f, 300.01f));
            }
            Assert.That(lane.Rocks.Select(r => r.Shape).Distinct().Count(), Is.EqualTo(3), "the three stones");
            var other = TheLane(Repo(Lane.Replace("\"seed\": 3", "\"seed\": 4")));
            Assert.That(other.Rocks[5].At, Is.Not.EqualTo(lane.Rocks[5].At), "another seed, another lane");
            var thirds = Enumerable.Range(0, 3).Select(k => lane.Rocks.Count(r => r.At.X >= k * 100f && r.At.X < (k + 1) * 100f)).ToArray();
            Assert.That(thirds, Is.All.InRange(30, 50), "spread along the lane, not in a heap");
        }

        [Test]
        public void AShipThatTouchesIceIsSlowedTowardTheLanesShareOfItsTopSpeedAndOneThatDoesNotIsLeftAlone()
        {
            var data = Repo();
            var lane = TheLane(data);
            var top = Top(data, "nano");
            var (touching, free) = Spots(lane);

            var sim = Game(data, "t", out var ship, touching, new Vec2(0f, top));
            sim.Step();
            var speed = sim.World.Bodies.Get(ship).Vel.Length;
            Assert.That(speed, Is.LessThan(top).And.GreaterThan(top * lane.Slow), "the first tick takes part of the excess: eased, not a wall");
            Assert.That(speed, Is.EqualTo(top * lane.Slow + (top - top * lane.Slow) / (1f + lane.Grip * Simulation.Dt)).Within(1e-3f));

            sim = Game(data, "t", out ship, free, new Vec2(0f, top));
            sim.Step(5);
            Assert.That(sim.World.Bodies.Get(ship).Vel.Length, Is.EqualTo(top).Within(1e-4f), "a ship in the gaps of the band is not touched");

            sim = Game(data, "t", out ship, new Vec2(150f, 400f), new Vec2(0f, top));
            sim.Step(5);
            Assert.That(sim.World.Bodies.Get(ship).Vel.Length, Is.EqualTo(top).Within(1e-4f), "far from the lane");
        }

        [Test]
        public void ASlowShipIsNotSpedUpAndAFastOneEndsAtTheCapWhileItKeepsTouching()
        {
            var data = Repo();
            var lane = TheLane(data);
            var top = Top(data, "nano");
            var (touching, _) = Spots(lane);
            var sim = Game(data, "t", out var ship, touching, new Vec2(0f, top * 0.2f));
            sim.Step();
            Assert.That(sim.World.Bodies.Get(ship).Vel.Length, Is.EqualTo(top * 0.2f).Within(1e-4f), "below the cap: nothing happens");

            // held on one rock (the test puts the ship back each tick): the speed settles at the cap
            sim = Game(data, "t", out ship, touching, new Vec2(top, 0f));
            for (int i = 0; i < 40; i++) { sim.World.Bodies.Get(ship).Pos = touching; sim.Step(); }
            Assert.That(sim.World.Bodies.Get(ship).Vel.Length, Is.EqualTo(top * lane.Slow).Within(top * 0.01f));
        }

        [Test]
        public void APilotIsSlowedLikeThePlayerAndWhatIsNoShipIsNot()
        {
            var data = Repo();
            var lane = TheLane(data);
            var top = Top(data, "mili");
            var (touching, _) = Spots(lane);
            var sim = Game(data, "t", out var player, new Vec2(150f, 400f), Vec2.Zero);
            var pilot = sim.World.Create();
            sim.World.Bodies.Set(pilot, Body.At(touching)); sim.World.Bodies.Get(pilot).Vel = new Vec2(top, 0f);
            sim.World.Npcs.Set(pilot, new Npc { Class = "mili" });
            var wreck = sim.World.Create();
            sim.World.Bodies.Set(wreck, Body.At(touching)); sim.World.Bodies.Get(wreck).Vel = new Vec2(top, 0f);
            sim.Step();
            Assert.That(sim.World.Bodies.Get(pilot).Vel.Length, Is.LessThan(top * 0.99f), "a pilot (Npc) is slowed");
            Assert.That(sim.World.Bodies.Get(wreck).Vel.Length, Is.EqualTo(top).Within(1e-4f), "no ship, no pilot: left alone");
        }

        [Test]
        public void AShipWithFittedStatsIsCappedByItsOwnTopSpeedNotTheClasss()
        {
            var data = Repo();
            var lane = TheLane(data);
            var (touching, _) = Spots(lane);
            var sim = Game(data, "t", out var ship, touching, new Vec2(10f, 0f));
            var stats = sim.World.Stats;
            stats.Set(ship, new ShipStats { Speed = Ships.PixelsPerCell * 5f });   // 5 cells a second
            for (int i = 0; i < 60; i++) { sim.World.Bodies.Get(ship).Pos = touching; sim.Step(); }
            Assert.That(sim.World.Bodies.Get(ship).Vel.Length, Is.EqualTo(5f * lane.Slow).Within(0.05f));
        }

        [Test]
        public void ASystemWithNoLaneRunsNothingAndOnlyItsOwnLanesCount()
        {
            var data = Repo();
            Assert.That(IceFieldFeature.LanesOf(data, "sol"), Is.Empty);
            var top = Top(data, "nano");
            var (touching, _) = Spots(TheLane(data));
            var sim = Game(data, "sol", out var ship, touching, new Vec2(0f, top));
            sim.Step(10);
            Assert.That(sim.World.Bodies.Get(ship).Vel.Length, Is.EqualTo(top).Within(1e-4f), "the lane belongs to system t, not to the one this Sim was made for");
            Assert.That(IceFieldFeature.Of(sim).Lanes, Is.Empty);
        }

        [TestCase("\"slow\": 0.4", "\"slow\": 1.2", "slow")]
        [TestCase("\"slow\": 0.4", "\"slow\": 0", "slow")]
        [TestCase("\"count\": 120", "\"count\": 0", "count")]
        [TestCase("\"sizeMax\": 4.5", "\"sizeMax\": 1.5", "sizeMax")]
        [TestCase("\"width\": 30", "\"width\": 2", "width")]
        [TestCase("\"toX\": 300", "\"toX\": 5", "toX")]
        [TestCase("\"tint\": \"#cfe8f3\"", "\"tint\": \"pale\"", "tint")]
        [TestCase("\"grip\": 8", "\"grip\": 80", "grip")]
        [TestCase("\"touch\": 1.5", "\"touch\": -1", "touch")]
        [TestCase("\"glow\": 0.1", "\"glow\": 2", "glow")]
        public void TheDataRefusesWhatMakesNoSense(string from, string to, string field)
        {
            Assert.That(Lane, Does.Contain(from));
            Assert.That(DataSet.Check(Files(Lane.Replace(from, to)), App.Sim.FeatureList.Topics()), Has.Some.Contains(field));
            Assert.That(DataSet.Check(Files(), App.Sim.FeatureList.Topics()), Is.Empty);
        }
    }
}
