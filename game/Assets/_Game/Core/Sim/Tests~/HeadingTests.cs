using System;
using NUnit.Framework;

namespace GD.Core.Sim.Tests
{
    /// <summary>Heading: the one place that wraps angles, turns a nose toward the flight and blends two ticks of it for the View.</summary>
    public class HeadingTests
    {
        const float Pi = MathF.PI;

        [Test]
        public void WrapKeepsAnAngleInMinusPiExclusiveToPiInclusive()
        {
            Assert.That(Heading.Wrap(0f), Is.EqualTo(0f));
            Assert.That(Heading.Wrap(Pi), Is.EqualTo(Pi).Within(1e-6f), "pi stays pi");
            Assert.That(Heading.Wrap(-Pi), Is.EqualTo(Pi).Within(1e-6f), "-pi is pi: the range is open at the bottom");
            Assert.That(Heading.Wrap(Pi + 0.1f), Is.EqualTo(-Pi + 0.1f).Within(1e-5f));
            Assert.That(Heading.Wrap(-Pi - 0.1f), Is.EqualTo(Pi - 0.1f).Within(1e-5f));
            Assert.That(Heading.Wrap(5f * Pi + 0.25f), Is.EqualTo(-Pi + 0.25f).Within(1e-4f), "several turns");
        }

        [Test]
        public void OfIsTheDirectionAndNorthForNothing()
        {
            Assert.That(Heading.Of(new Vec2(0f, 3f)), Is.EqualTo(Heading.North).Within(1e-6f));
            Assert.That(Heading.Of(new Vec2(2f, 0f)), Is.EqualTo(0f).Within(1e-6f));
            Assert.That(Heading.Of(new Vec2(0f, 0f)), Is.EqualTo(Heading.North));
            Assert.That(Heading.Of(new Vec2(0f, 1e-5f)), Is.EqualTo(Heading.North), "nearly nothing");
        }

        [Test]
        public void FollowTurnsTheShortWayAcrossPi()
        {
            float previous = 0f, heading = 3.0f;   // just short of pi, the flight just past it (-3.0 is 0.28 further round)
            var velocity = new Vec2(MathF.Cos(-3.0f), MathF.Sin(-3.0f)) * 5f;
            Heading.Follow(ref previous, ref heading, velocity, 1f / Simulation.Dt, 1f);   // turn share 1: all the way in one tick
            Assert.That(previous, Is.EqualTo(3.0f));
            Assert.That(heading, Is.EqualTo(-3.0f).Within(1e-4f), "through pi, not back through zero");
            heading = 3.0f;
            Heading.Follow(ref previous, ref heading, velocity, 1f, 1f);   // a small share: a small step the same way (up, past pi)
            Assert.That(Heading.Wrap(heading - 3.0f), Is.GreaterThan(0f).And.LessThan(0.02f));
        }

        [Test]
        public void FollowKeepsTheNoseOfAShipThatBarelyMoves()
        {
            float previous = 0f, heading = 1.0f;
            Heading.Follow(ref previous, ref heading, new Vec2(0.5f, 0f), 10f, 1f);
            Assert.That((previous, heading), Is.EqualTo((1.0f, 1.0f)));
        }

        [Test]
        public void BlendGoesTheShortWayRoundAndHitsItsEnds()
        {
            Assert.That(Heading.Blend(3.0f, -3.0f, 0f), Is.EqualTo(3.0f).Within(1e-6f));
            Assert.That(Math.Abs(Heading.Wrap(Heading.Blend(3.0f, -3.0f, 1f) - -3.0f)), Is.LessThan(1e-4f));
            Assert.That(Math.Abs(Heading.Wrap(Heading.Blend(3.0f, -3.0f, 0.5f) - Pi)), Is.LessThan(1e-4f), "half way is pi, not zero");
            Assert.That(Heading.Blend(0.2f, 0.6f, 0.25f), Is.EqualTo(0.3f).Within(1e-6f));
        }
    }
}
