using GD.Core.Sim;
using GD.Features.Flight.Sim;
using NUnit.Framework;

namespace GD.Features.Flight.Tests
{
    /// <summary>A ship with no speed (no engine fitted: the fitting feature writes a speed of 0, decisions 2026-12-19) cannot fly: a move order is refused and counted, a course in progress ends, nothing divides by 0.</summary>
    public class NoEngineTests
    {
        [Test]
        public void AShipWithNoSpeedRefusesTheOrderAndStaysPut()
        {
            var sim = FlightTests.Sim(out var ship);
            sim.World.Stats.Set(ship, new ShipStats { Speed = 0f });   // what the fitting feature writes for a ship with no engine
            FlightTests.MoveTo(sim, ship, 10, 0);
            int at = 0;
            Assert.That(FlightTests.Arrivals(sim, ship, 120, ref at), Is.EqualTo(0), "no arrival");
            ref var f = ref sim.World.Find<Flying>().Get(ship);
            Assert.That((f.Going, f.Refused), Is.EqualTo((false, 1)), "the order is refused and counted (the View says why)");
            var b = sim.World.Bodies.Get(ship);
            Assert.That((b.Pos, b.Vel), Is.EqualTo((Vec2.Zero, Vec2.Zero)));
        }

        [Test]
        public void ACourseEndsCleanlyWhenTheSpeedGoesToZeroMidFlight()
        {
            var sim = FlightTests.Sim(out var ship);
            sim.World.Stats.Set(ship, new ShipStats { Speed = 100f });
            FlightTests.MoveTo(sim, ship, 100, 0);
            sim.Step(60);
            Assert.That(sim.World.Bodies.Get(ship).Vel.Length, Is.GreaterThan(1f));
            sim.World.Stats.Set(ship, new ShipStats { Speed = 0f });
            int at = 0;
            Assert.That(FlightTests.Arrivals(sim, ship, 300, ref at), Is.EqualTo(0), "it did not arrive");
            var b = sim.World.Bodies.Get(ship);
            Assert.That(float.IsFinite(b.Pos.X) && float.IsFinite(b.Pos.Y) && float.IsFinite(b.Vel.X) && float.IsFinite(b.Vel.Y), Is.True, "no NaN");
            Assert.That((sim.World.Find<Flying>().Get(ship).Going, b.Vel.Length), Is.EqualTo((false, 0f)).Within(0.01f));
        }

        [Test]
        public void ANegativeSpeedIsNoSpeedEither()
        {
            var sim = FlightTests.Sim(out var ship);
            sim.World.Stats.Set(ship, new ShipStats { Speed = -5f });
            FlightTests.MoveTo(sim, ship, 10, 0);
            sim.Step(30);
            Assert.That(sim.World.Find<Flying>().Get(ship).Going, Is.False);
        }
    }
}
