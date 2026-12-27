using System;
using GD.Core.Sim;
using GD.Features.Flight.Sim;
using GD.Features.Jump.Sim;
using NUnit.Framework;

namespace GD.App.Sim.Tests
{
    /// <summary>A charging jump takes the ship's helm (Core's <see cref="Helm"/>): on the whole game the ship brakes to a stop inside its arc and faces the neighbour, and no move order steers it until the charge is over.</summary>
    public class JumpHelmTests
    {
        const int Second = Simulation.TickRate;

        static Simulation Game(out int player, out JumpGate gate, out Place place)
        {
            var sim = NewGame.Create(1, AppSimTests.RepoData(), out player);
            sim.Step(3);
            var id = player;
            gate = JumpFeature.Of(sim).Gates[0];
            place = sim.World.Find<Place>().Get(id);
            sim.World.Bodies.Set(id, Body.At(place.Middle + JumpFeature.Direction(gate.Degrees) * (.9f * place.Radius)));
            sim.World.Find<Cells>().Get(id).Count = 2;
            sim.Send(new Command(JumpFeature.DebugGrant, id));
            sim.Step(1);
            return sim;
        }

        static float Off(float heading, float degrees) => Math.Abs(Heading.Wrap(heading - degrees * MathF.PI / 180f));

        static Flying FlyingOf(Simulation sim, int id) => sim.World.Find<Flying>().Get(id);

        [Test]
        public void AFlyingShipBrakesToAStopFacingTheNeighbourAndHearsNoOrderUntilTheChargeIsCancelled()
        {
            var sim = Game(out var player, out var gate, out var place);
            var at = sim.World.Bodies.Get(player).Pos;
            var away = at - JumpFeature.Direction(gate.Degrees) * 200f;
            sim.Send(new Command(Commands.MoveTo, player, away));   // flying back toward the star
            sim.Step(3 * Second);
            var speed = sim.World.Bodies.Get(player).Vel.Length;
            Assert.That(speed, Is.GreaterThan(5f), "under way");
            Assert.That(Off(FlyingOf(sim, player).Heading, gate.Degrees), Is.GreaterThan(2.5f), "with its back to the neighbour");
            var pressed = sim.World.Bodies.Get(player).Pos;

            sim.Send(new Command(JumpFeature.Charge, player));
            sim.Step(1);
            Assert.That((sim.World.Helms.Has(player), FlyingOf(sim, player).Going), Is.EqualTo((true, false)), "the course is forgotten");
            sim.Step(2 * Second);
            var body = sim.World.Bodies.Get(player);
            Assert.That(body.Vel.Length, Is.LessThan(.2f), "at rest within two seconds");
            Assert.That((body.Pos - pressed).Length, Is.LessThan(speed / JumpTuning.Of(AppSimTests.RepoData()).Brake + .5f), "after a short braking way");
            Assert.That(Off(FlyingOf(sim, player).Heading, gate.Degrees), Is.LessThan(.01f), "the nose toward the neighbour");

            var rest = sim.World.Bodies.Get(player).Pos;
            sim.Send(new Command(Commands.MoveTo, player, away));
            sim.Step(Second);
            sim.Send(new Command(Commands.Stop, player));
            sim.Send(new Command(Commands.MoveTo, player, rest + new Vec2(0f, 50f)));
            sim.Step(Second);
            Assert.That((sim.World.Bodies.Get(player).Pos - rest).Length, Is.LessThan(.1f), "orders steer nothing");
            Assert.That(JumpFeature.StateOf(sim.World, player).Value.Charging, Is.True);

            sim.Send(new Command(JumpFeature.Charge, player));
            sim.Send(new Command(Commands.MoveTo, player, away));
            sim.Step(1);
            Assert.That((sim.World.Helms.Has(player), FlyingOf(sim, player).Going), Is.EqualTo((false, true)), "cancelled: the order of the same tick is obeyed");
            sim.Step(Second);
            Assert.That((sim.World.Bodies.Get(player).Pos - rest).Length, Is.GreaterThan(3f), "it flies again");
        }

        [TestCase(1f, 0f, TestName = "AtTheRimFlyingOut")]
        [TestCase(-1f, 0f, TestName = "AtTheRingsInnerEdgeFlyingIn")]
        [TestCase(0f, 1f, TestName = "AtTheArcsSideFlyingOut")]
        public void AShipFlyingOutOfItsArcBrakesInsideItAndJumps(float out_, float side)
        {
            var sim = Game(out var player, out var gate, out var place);
            var tuning = JumpTuning.Of(AppSimTests.RepoData());
            var degrees = gate.Degrees + side * (tuning.ArcDegrees / 2f - .2f);
            var far = (out_ > 0f ? 1f : out_ < 0f ? tuning.RingStart : .9f) * place.Radius - out_ * .5f;
            var body = Body.At(place.Middle + JumpFeature.Direction(degrees) * far);
            body.Vel = JumpFeature.Direction(degrees) * (out_ * 30f) + JumpFeature.Direction(degrees + 90f) * (side * 30f);
            sim.World.Bodies.Set(player, body);
            sim.Send(new Command(JumpFeature.Charge, player));
            for (var i = 0; i < JumpFeature.Of(sim).ChargeTicks - 1; i++)
            {
                sim.Step(1);
                Assert.That(JumpFeature.Of(sim).GateOf(sim.World, player), Is.EqualTo(0), $"in the arc at tick {i}");
            }
            Assert.That(sim.World.Bodies.Get(player).Vel.Length, Is.LessThan(.2f));
            sim.Step(1);
            Assert.That(JumpFeature.StateOf(sim.World, player).Value.Jumps, Is.EqualTo(1));
            Assert.That(sim.World.Helms.Has(player), Is.False, "the helm is back with the jump done");
        }

        [Test]
        public void AClickOnAThingOutOfReachSteersAChargingShipNeitherNowNorLater()
        {
            var sim = Game(out var player, out var gate, out _);
            sim.Send(new Command(JumpFeature.Charge, player));
            sim.Step(1);
            var at = sim.World.Bodies.Get(player).Pos;
            var rock = sim.World.Create();
            sim.World.Bodies.Set(rock, Body.At(at + new Vec2(40f, 0f)));
            sim.World.Pickups.Set(rock, new Pickup { Radius = 1f });
            sim.Send(new Command(Pickups.Take, rock));
            sim.Step(2 * Second);
            Assert.That((sim.World.Bodies.Get(player).Pos - at).Length, Is.LessThan(.1f));
            sim.Send(new Command(JumpFeature.Charge, player));
            sim.Step(2 * Second);
            Assert.That((sim.World.Bodies.Get(player).Pos - at).Length, Is.LessThan(.1f), "the walk-up was dropped");
        }
    }
}
