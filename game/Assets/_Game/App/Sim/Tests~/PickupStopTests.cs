using System;
using GD.Core.Sim;
using GD.Features.Flight.Sim;
using NUnit.Framework;

namespace GD.App.Sim.Tests
{
    /// <summary>After it has taken a rock the ship brakes and glides out the way it was going (user, 2026-12-22): it never flies back to the spot where it took it, which turned it right round.
    /// A ship slower than 9 cells a second was still on that spot a tick later and stopped; a faster one was past it.</summary>
    public class PickupStopTests
    {
        [Test]
        public void TheShipGlidesOutAfterAPickupAndNeverTurnsBack([Values("nano", "micro", "mids", "bigs", "maxs", "maxf")] string ship, [Values(1, 3)] int thruster, [Values(60f, 200f)] float from)
        {
            var data = AppSimTests.RepoData();
            var sim = NewGame.Create(1, data, out var player);
            sim.World.Ships.Get(player).Class = ship;
            sim.Step(2);
            ShipShape shape = default;
            foreach (var c in data.Get(Ships.Topic())) if (c.Id == ship) shape = c.Shape;
            Locker.Of(sim.World, player).Items.Add("thruster", thruster, shape.Engines);
            sim.Send(new Command("fit.place:cargo:1", player, new Vec2(0, 0)));   // room for the rock: no ship has a hold of its own
            for (var e = 0; e < shape.Engines; e++) sim.Send(new Command($"fit.place:thruster:{thruster}", player, new Vec2(shape.Inner + e, 0)));
            sim.Step(3);
            Assert.That(sim.World.Stats.Get(player).Speed, Is.GreaterThan(0f));

            var rock = sim.World.Bodies.Get(8).Pos;
            sim.World.Bodies.Get(player) = Body.At(rock + new Vec2(from * .6f, from * .8f));
            sim.Send(new Command(Pickups.Take, 8, Vec2.Zero));
            var ticks = 0;
            for (; ticks < 3000 && sim.World.Pickups.Get(8).Taken == 0; ticks++) sim.Step();
            Assert.That(sim.World.Pickups.Get(8).Taken, Is.Not.Zero, "the rock was never taken");

            var flying = sim.World.Find<Flying>();
            var going = sim.World.Bodies.Get(player).Vel;
            var nose = flying.Get(player).Heading;
            float turned = 0f, back = 0f;
            for (var i = 0; i < 300; i++)
            {
                sim.Step();
                var v = sim.World.Bodies.Get(player).Vel;
                turned = Math.Max(turned, Math.Abs(MathF.IEEERemainder(flying.Get(player).Heading - nose, 2f * MathF.PI)));
                back = Math.Min(back, (v.X * going.X + v.Y * going.Y) / going.Length);
            }
            TestContext.Out.WriteLine($"{ship} thruster {thruster}: took it at {going.Length:0.0} cells a second, flew back at {-back:0.00}, turned {turned * 57.3f:0} degrees");
            Assert.That(back, Is.GreaterThanOrEqualTo(-0.001f), $"flew back, having come at {going.Length:0.0} cells a second");
            Assert.That(turned, Is.LessThan(0.2f), "its nose swung round by this many radians");
            Assert.That(sim.World.Bodies.Get(player).Vel.Length, Is.LessThan(0.05f), "and it has come to rest");
            Assert.That(flying.Get(player).Going, Is.False);
        }
    }
}
