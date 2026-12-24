using System.Collections.Generic;
using System.Linq;
using GD.App.Sim.Tests;
using GD.Core.Sim;
using GD.Data;
using GD.Features.IceField.Sim;
using NUnit.Framework;

namespace GD.Features.IceField.Tests
{
    /// <summary>The ice field (data/icefields.json): a ring is made from its entry alone, closed all round, a ship that touches an ice rock is slowed to the ring's share of its top speed and one that does not is left alone, the player's and a
    /// pilot's alike; other things are not slowed; a system with no ring runs nothing; the data refuses what makes no sense. The Sim here is the ice system and Core's Motion only (no other feature).</summary>
    public class IceFieldTests
    {
        const string Ring = @"{ ""id"": ""t"", ""system"": ""t"", ""x"": 20, ""y"": -10, ""radius"": 150, ""width"": 10, ""count"": 300, ""sizeMin"": 2.5, ""sizeMax"": 4.5, ""seed"": 3,
            ""slow"": 0.4, ""grip"": 8, ""touch"": 1.5, ""tint"": ""#cfe8f3"", ""glow"": 0.1 }";

        static Dictionary<string, string> Files(string ring = Ring)
        {
            var files = AppSimTests.RepoFiles();
            files["icefields"] = "[" + ring + "]";
            return files;
        }

        static DataSet Repo(string ring = Ring) => DataSet.Load(Files(ring), App.Sim.FeatureList.Topics());

        static IceRing TheRing(DataSet data) => data.Get(IceRing.Topic()).Single();

        static Simulation Game(DataSet data, string system, out int ship, Vec2 at, Vec2 vel, string cls = "nano")
        {
            var sim = new Simulation(1, IceFieldFeature.Systems(data, system)[0], new Motion());
            ship = sim.World.Create();
            sim.World.Bodies.Set(ship, Body.At(at));
            sim.World.Bodies.Get(ship).Vel = vel;
            sim.World.Ships.Set(ship, new Ship { Class = cls });
            return sim;
        }

        /// <summary>A point of the ring that touches ice, and one of the band's edge that touches none.</summary>
        static (Vec2 In, Vec2 Out) Spots(IceRing ring)
        {
            for (var a = 0.0; a < 6.28; a += 0.001)
                foreach (var side in new[] { -1f, 1f })
                {
                    var free = At(ring, a, side * ring.Width / 2f);
                    if (!ring.Touches(free)) return (ring.Rocks[ring.Count / 2].At, free);
                }
            Assert.Fail("the band has no free place at all");
            return default;
        }

        /// <summary>The point <paramref name="off"/> cells outside the ring's middle line at an angle (radians).</summary>
        static Vec2 At(IceRing ring, double angle, float off) => ring.Middle + new Vec2((float)System.Math.Cos(angle), (float)System.Math.Sin(angle)) * (ring.Radius + off);

        /// <summary>The rocks looked at one by one: what <see cref="IceRing.Touches"/> must say without looking at all of them.</summary>
        static bool Slow(IceRing ring, Vec2 p) => ring.Rocks.Any(r => (p - r.At).Length <= r.Radius + ring.Touch);

        static float Top(DataSet data, string cls) => new ShipSpeeds(data).Cells(cls);

        [Test]
        public void ARingIsMadeFromItsEntryAloneAndTheSameEveryTime()
        {
            var ring = TheRing(Repo());
            Assert.That(ring.Rocks, Has.Length.EqualTo(300));
            Assert.That(ring.Rocks.Select(r => r.At), Is.EqualTo(TheRing(Repo()).Rocks.Select(r => r.At)), "no random number of the Sim: the same ring for every game");
            foreach (var r in ring.Rocks)
            {
                Assert.That(ring.DistanceTo(r.At), Is.LessThanOrEqualTo(5.01f), "inside the band");
                Assert.That(r.Size, Is.InRange(2.5f, 4.5f));
            }
            Assert.That(ring.Rocks.Select(r => r.Shape).Distinct().Count(), Is.EqualTo(3), "the three stones");
            var other = TheRing(Repo(Ring.Replace("\"seed\": 3", "\"seed\": 4")));
            Assert.That(other.Rocks[5].At, Is.Not.EqualTo(ring.Rocks[5].At), "another seed, another ring");
        }

        [Test]
        public void TheRingIsClosedAllRoundForEverySeed()
        {
            var real = DataSet.Load(AppSimTests.RepoFiles(), App.Sim.FeatureList.Topics()).Get(IceRing.Topic());
            var made = Enumerable.Range(0, 20).Select(s => TheRing(Repo(Ring.Replace("\"seed\": 3", "\"seed\": " + s))));
            foreach (var ring in real.Concat(made))
                for (int i = 0; i < ring.Count; i++)
                {
                    IceRock a = ring.Rocks[i], b = ring.Rocks[(i + 1) % ring.Count];
                    Assert.That((a.At - b.At).Length, Is.LessThan(a.Radius + b.Radius + 2f * ring.Touch), $"{ring.Id} seed {ring.Seed}: no way between rock {i} and the next without touching one");
                }
        }

        [Test]
        public void TheRocksNearAShipAreFoundWithoutLookingAtAllOfThemAndNothingFarFromTheRingIsTouched()
        {
            var ring = TheRing(Repo());
            for (int i = 0; i < 3000; i++)
            {
                var p = At(ring, i * 0.0137 - 7.0, i % 41 * 0.5f - 10f);
                Assert.That(ring.Touches(p), Is.EqualTo(Slow(ring, p)), $"at {p}");
            }
            for (var a = -3.2; a < 3.2; a += 0.01)
            {
                Assert.That(Enumerable.Range(-20, 41).Any(k => ring.Touches(At(ring, a, k * 0.5f))), $"the way out at {a} radians crosses ice");
                foreach (var off in new[] { -ring.Radius, -100f, -10f, 10f, 100f }) Assert.That(ring.Touches(At(ring, a, off)), Is.False, $"{off} cells from the ring");
            }
        }

        [Test]
        public void AShipThatTouchesIceIsSlowedTowardTheRingsShareOfItsTopSpeedAndOneThatDoesNotIsLeftAlone()
        {
            var data = Repo();
            var ring = TheRing(data);
            var top = Top(data, "nano");
            var (touching, free) = Spots(ring);

            var sim = Game(data, "t", out var ship, touching, new Vec2(0f, top));
            sim.Step();
            var speed = sim.World.Bodies.Get(ship).Vel.Length;
            Assert.That(speed, Is.LessThan(top).And.GreaterThan(top * ring.Slow), "the first tick takes part of the excess: eased, not a wall");
            Assert.That(speed, Is.EqualTo(top * ring.Slow + (top - top * ring.Slow) / (1f + ring.Grip * Simulation.Dt)).Within(1e-3f));

            sim = Game(data, "t", out ship, free, new Vec2(0f, top));
            sim.Step(5);
            Assert.That(sim.World.Bodies.Get(ship).Vel.Length, Is.EqualTo(top).Within(1e-4f), "a ship beside the rocks of the band is not touched");

            sim = Game(data, "t", out ship, new Vec2(20f, 400f), new Vec2(0f, top));
            sim.Step(5);
            Assert.That(sim.World.Bodies.Get(ship).Vel.Length, Is.EqualTo(top).Within(1e-4f), "far from the ring");
        }

        [Test]
        public void ASlowShipIsNotSpedUpAndAFastOneEndsAtTheCapWhileItKeepsTouching()
        {
            var data = Repo();
            var ring = TheRing(data);
            var top = Top(data, "nano");
            var (touching, _) = Spots(ring);
            var sim = Game(data, "t", out var ship, touching, new Vec2(0f, top * 0.2f));
            sim.Step();
            Assert.That(sim.World.Bodies.Get(ship).Vel.Length, Is.EqualTo(top * 0.2f).Within(1e-4f), "below the cap: nothing happens");

            // held on one rock (the test puts the ship back each tick): the speed settles at the cap
            sim = Game(data, "t", out ship, touching, new Vec2(top, 0f));
            for (int i = 0; i < 40; i++) { sim.World.Bodies.Get(ship).Pos = touching; sim.Step(); }
            Assert.That(sim.World.Bodies.Get(ship).Vel.Length, Is.EqualTo(top * ring.Slow).Within(top * 0.01f));
        }

        [Test]
        public void APilotIsSlowedLikeThePlayerAndWhatIsNoShipIsNot()
        {
            var data = Repo();
            var ring = TheRing(data);
            var top = Top(data, "mili");
            var (touching, _) = Spots(ring);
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
            var ring = TheRing(data);
            var (touching, _) = Spots(ring);
            var sim = Game(data, "t", out var ship, touching, new Vec2(10f, 0f));
            var stats = sim.World.Stats;
            stats.Set(ship, new ShipStats { Speed = Ships.PixelsPerCell * 5f });   // 5 cells a second
            for (int i = 0; i < 60; i++) { sim.World.Bodies.Get(ship).Pos = touching; sim.Step(); }
            Assert.That(sim.World.Bodies.Get(ship).Vel.Length, Is.EqualTo(5f * ring.Slow).Within(0.05f));
        }

        [Test]
        public void ASystemWithNoRingRunsNothingAndOnlyItsOwnRingsCount()
        {
            var data = Repo();
            Assert.That(IceFieldFeature.RingsOf(data, "sol"), Is.Empty);
            var top = Top(data, "nano");
            var (touching, _) = Spots(TheRing(data));
            var sim = Game(data, "sol", out var ship, touching, new Vec2(0f, top));
            sim.Step(10);
            Assert.That(sim.World.Bodies.Get(ship).Vel.Length, Is.EqualTo(top).Within(1e-4f), "the ring belongs to system t, not to the one this Sim was made for");
            Assert.That(IceFieldFeature.Of(sim).Rings, Is.Empty);
        }

        [TestCase("\"slow\": 0.4", "\"slow\": 1.2", "slow")]
        [TestCase("\"slow\": 0.4", "\"slow\": 0", "slow")]
        [TestCase("\"count\": 300", "\"count\": 0", "count")]
        [TestCase("\"count\": 300", "\"count\": 150", "count", TestName = "ARingWithGapsIsRefused")]
        [TestCase("\"sizeMax\": 4.5", "\"sizeMax\": 1.5", "sizeMax")]
        [TestCase("\"width\": 10", "\"width\": 80", "width")]
        [TestCase("\"radius\": 150", "\"radius\": 5", "radius")]
        [TestCase("\"tint\": \"#cfe8f3\"", "\"tint\": \"pale\"", "tint")]
        [TestCase("\"grip\": 8", "\"grip\": 80", "grip")]
        [TestCase("\"touch\": 1.5", "\"touch\": -1", "touch")]
        [TestCase("\"glow\": 0.1", "\"glow\": 2", "glow")]
        public void TheDataRefusesWhatMakesNoSense(string from, string to, string field)
        {
            Assert.That(Ring, Does.Contain(from));
            Assert.That(DataSet.Check(Files(Ring.Replace(from, to)), App.Sim.FeatureList.Topics()), Has.Some.Contains(field));
            Assert.That(DataSet.Check(Files(), App.Sim.FeatureList.Topics()), Is.Empty);
        }
    }
}
