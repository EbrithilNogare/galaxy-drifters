using System;
using GD.Features.Jump.Sim;
using NUnit.Framework;

namespace GD.Features.Jump.Tests
{
    /// <summary>The flight between two systems in numbers (<see cref="JumpPath"/>).</summary>
    public class JumpPathTests
    {
        static readonly JumpPath Path = new JumpPath(10f, 3f, 3f);

        [Test]
        public void ItStartsAndEndsStandingAndFliesFlatOutBetween()
        {
            Assert.That((Path.Speed(0f), Path.Speed(3f), Path.Speed(5f), Path.Speed(7f), Path.Speed(10f)), Is.EqualTo((0f, 1f, 1f, 1f, 0f)));
            Assert.That((Path.Rise(0f), Path.Rise(5f), Path.Rise(10f), Path.Lean(0f), Path.Lean(5f), Path.Lean(10f)), Is.EqualTo((0f, 1f, 0f, 0f, 0f, 0f)), "the camera and the ship end where they began");
        }

        [Test]
        public void TheOldSystemGoesBlackInTheFirstThirdAndTheNewOneComesInTheLast()
        {
            Assert.That((Path.Dark(0f), Path.Dark(10f / 3f), Path.Dark(5f), Path.Dark(20f / 3f), Path.Dark(10f)), Is.EqualTo((0f, 1f, 1f, 1f, 0f)).Within(1e-3f));
            for (var t = 0f; t < 10f; t += .05f) Assert.That(Math.Abs(Path.Dark(t + .05f) - Path.Dark(t)), Is.LessThan(.03f), $"no sudden change at {t}");
            Assert.That(Path.Dark(5f - .1f), Is.EqualTo(1f), "black at the half, where the next system is built");
        }

        [Test]
        public void TheWayIsTheSumOfTheSpeed()
        {
            double way = 0;
            const int steps = 20000;
            for (int i = 0; i < steps; i++)
            {
                way += Path.Speed((i + .5f) * 10f / steps) * JumpPath.Fastest * 10.0 / steps;
                if (i % 1000 == 999) Assert.That(Path.Way((i + 1) * 10f / steps), Is.EqualTo(way).Within(.5));
            }
            Assert.That(Path.Way(5f), Is.EqualTo(Path.Length / 2f).Within(.01f), "the two halves are the same");
            Assert.That((Path.Way(-1f), Path.Way(20f)), Is.EqualTo((0f, Path.Length)));
        }
    }
}
