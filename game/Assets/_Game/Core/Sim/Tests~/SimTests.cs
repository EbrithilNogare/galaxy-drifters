using System;
using GD.Core.Sim;
using NUnit.Framework;

namespace GD.Core.Sim.Tests
{
    /// <summary>A test feature that uses everything a real one does: commands in, the seeded random, a body, events out.
    /// "test.push" sets an entity's velocity toward a point; every tick each body drifts a little at random;
    /// a body that leaves the 100-unit square emits "test.out".</summary>
    sealed class Drift : ISystem
    {
        public void Tick(Simulation sim)
        {
            var bodies = sim.World.Bodies;
            foreach (var c in sim.Commands)
                if (c.Type == "test.push" && bodies.Has(c.Entity))
                {
                    ref var b = ref bodies.Get(c.Entity);
                    b.Vel = (c.Point - b.Pos) * 0.5f;
                }
            for (int id = 1; id < sim.World.NextId; id++)
            {
                if (!bodies.Has(id)) continue;
                ref var b = ref bodies.Get(id);
                b.Vel += new Vec2(sim.Rng.Range(-1f, 1f), sim.Rng.Range(-1f, 1f));
                if (MathF.Abs(b.Pos.X) > 100f || MathF.Abs(b.Pos.Y) > 100f) sim.Emit(new Event("test.out", id, point: b.Pos));
            }
        }
    }

    public class SimTests
    {
        internal static Simulation Make(ulong seed)
        {
            var sim = new Simulation(seed, new Drift(), new Motion());
            for (int i = 0; i < 5; i++) sim.World.Bodies.Set(sim.World.Create(), new Body { Pos = new Vec2(i * 10f, -i * 3f) });
            return sim;
        }

        /// <summary>The same commands at the same ticks, as a replay would send them.</summary>
        internal static void Play(Simulation sim, int ticks)
        {
            for (int t = 0; t < ticks; t++)
            {
                if (sim.Tick % 45 == 0) sim.Send(new Command("test.push", 1 + sim.Tick / 45 % 5, new Vec2(sim.Tick % 70, -sim.Tick % 50)));
                if (sim.Tick == 200) sim.World.Destroy(3);
                sim.Step();
            }
        }

        [TestCase(0f, 0), TestCase(0.7f, 21), TestCase(0.04f, 1), TestCase(0.05f, 2), TestCase(2.5f, 75), TestCase(28800f, 864000)]
        public void SecondsBecomeTheNearestTick(float seconds, int ticks) => Assert.That(Simulation.Ticks(seconds), Is.EqualTo(ticks));

        [Test]
        public void SameSeedAndCommandsGiveTheSameRun()
        {
            var a = Make(1234);
            var b = Make(1234);
            for (int t = 0; t < 600; t++)
            {
                Play(a, 1);
                Play(b, 1);
                Assert.That(a.Hash(), Is.EqualTo(b.Hash()), $"runs split at tick {a.Tick}");
                Assert.That(a.Events.Count, Is.EqualTo(b.Events.Count));
            }
            Assert.That(a.Tick, Is.EqualTo(600));
        }

        [Test]
        public void AnotherSeedGivesAnotherRun()
        {
            var a = Make(1);
            var b = Make(2);
            Play(a, 30);
            Play(b, 30);
            Assert.That(a.Hash(), Is.Not.EqualTo(b.Hash()));
        }

        [Test]
        public void CommandsAreReadInTheNextTickOnly()
        {
            var sim = Make(5);
            sim.Send(new Command("test.push", 2, new Vec2(1000f, 0f)));
            Assert.That(sim.Commands.Length, Is.Zero);
            sim.Step();
            Assert.That(sim.Commands.Length, Is.EqualTo(1));
            Assert.That(sim.World.Bodies.Get(2).Vel.X, Is.GreaterThan(400f));
            sim.Step();
            Assert.That(sim.Commands.Length, Is.Zero);
        }

        [Test]
        public void EventsLastOneTick()
        {
            var sim = new Simulation(3, new Drift(), new Motion());
            int id = sim.World.Create();
            sim.World.Bodies.Set(id, new Body { Pos = new Vec2(150f, 0f) });
            sim.Step();
            Assert.That(sim.Events.Items[0].Type, Is.EqualTo("test.out"));
            Assert.That(sim.Events.Items[0].Entity, Is.EqualTo(id));
            sim.World.Bodies.Get(id) = new Body();
            sim.Step();
            Assert.That(sim.Events.Count, Is.Zero);
        }

        [Test]
        public void MotionMovesByVelocityAtThirtyTicksASecond()
        {
            var sim = new Simulation(1, new Motion());
            int id = sim.World.Create();
            sim.World.Bodies.Set(id, new Body { Vel = new Vec2(3f, -6f) });
            sim.Step(Simulation.TickRate);
            ref var b = ref sim.World.Bodies.Get(id);
            Assert.That(b.Pos.X, Is.EqualTo(3f).Within(1e-4f));
            Assert.That(b.Pos.Y, Is.EqualTo(-6f).Within(1e-4f));
            Assert.That((b.Pos - b.Prev).X, Is.EqualTo(3f / 30f).Within(1e-5f));
        }

        [Test]
        public void ABodyMadeAtAPointWasThereTheTickBefore()
        {
            var b = Body.At(new Vec2(40f, -7f), new Vec2(1f, 0f));
            Assert.That(b.Prev, Is.EqualTo(b.Pos), "the View draws it there from the first frame, not sliding in from the origin");
            Assert.That(b.Pos, Is.EqualTo(new Vec2(40f, -7f)));
            Assert.That(b.Vel, Is.EqualTo(new Vec2(1f, 0f)));
        }

        [Test]
        public void DestroyedEntitiesLeaveEveryStoreAndTheirNumberIsNotReused()
        {
            var sim = new Simulation(1);
            var cargo = sim.World.AddStore((ulong h, in int v) => SimHash.Mix(h, (ulong)v));
            int a = sim.World.Create();
            sim.World.Bodies.Set(a, new Body());
            cargo.Set(a, 7);
            sim.World.Destroy(a);
            Assert.That(sim.World.Alive(a) || sim.World.Bodies.Has(a) || cargo.Has(a), Is.False);
            Assert.That(sim.World.Create(), Is.Not.EqualTo(a));
            Assert.That(sim.World.Alive(0), Is.False);
        }

        [Test]
        public void AStoreRefusesNumbersThatAreNotAlive()
        {
            var world = new Simulation(1).World;
            int a = world.Create();
            world.Destroy(a);
            Assert.Throws<ArgumentOutOfRangeException>(() => world.Bodies.Set(a, new Body()), "dead");
            Assert.Throws<ArgumentOutOfRangeException>(() => world.Bodies.Set(a + 1, new Body()), "never made");
            Assert.Throws<ArgumentOutOfRangeException>(() => world.Bodies.Set(0, new Body()), "zero");
            Assert.That(world.Bodies.Has(a), Is.False);
        }

        [Test]
        public void EveryStoreIsInTheHashAndWritesItsOwnState()
        {
            Simulation Run(int cargo)
            {
                var sim = new Simulation(1);
                var store = sim.World.AddStore((ulong h, in int v) => SimHash.Mix(h, (ulong)v), (in int v, GD.Data.Json e) => e.Add("cargo", GD.Data.Json.Of(v)));
                int id = sim.World.Create();
                store.Set(id, cargo);
                sim.World.Ships.Set(id, new Ship { Class = "nano" });
                return sim;
            }
            Assert.That(Run(3).Hash(), Is.Not.EqualTo(Run(4).Hash()), "a feature's component changes the hash");
            Assert.That(Run(3).Hash(), Is.EqualTo(Run(3).Hash()));
            var e = GD.Data.Json.Obj();
            Run(5).World.Describe(1, e);
            Assert.That(e.ToString(), Is.EqualTo("{\"ship\":\"nano\",\"cargo\":5}"), "Core's ship, then the feature's cargo: stores in the order they were added");
        }

        [NonParallelizable] [Test]
        public void ATickAllocatesNothing()
        {
            var sim = Make(9);
            Play(sim, 100);   // buffers grow here
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int t = 0; t < 1000; t++) sim.Step();
            Assert.That(GC.GetAllocatedBytesForCurrentThread() - before, Is.Zero);
        }

        [Test]
        public void AStoreCountsItsComponents()
        {
            var world = new World();
            var a = world.Create(); var b = world.Create();
            Assert.That(world.Bodies.Count, Is.Zero);
            world.Bodies.Set(a, Body.At(Vec2.Zero)); world.Bodies.Set(b, Body.At(Vec2.Zero)); world.Bodies.Set(b, Body.At(new Vec2(1, 1)));
            Assert.That(world.Bodies.Count, Is.EqualTo(2), "setting twice is one");
            world.Destroy(a);
            Assert.That(world.Bodies.Count, Is.EqualTo(1));
        }
    }
}
