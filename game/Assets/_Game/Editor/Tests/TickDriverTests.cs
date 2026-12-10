using GD.Core.Sim;
using GD.Core.View;
using NUnit.Framework;
using UnityEngine;

namespace GD.EditorTools.Tests
{
    public class TickDriverTests
    {
        TickDriver driver;

        [SetUp]
        public void Make()
        {
            driver = new GameObject("Clock").AddComponent<TickDriver>();
            driver.Run(new Simulation(1, new GD.Core.Sim.Motion()));
        }

        [TearDown]
        public void Drop() => Object.DestroyImmediate(driver.gameObject);

        [Test]
        public void TimeLeftOverCarriesToTheNextFrameAndAlphaSaysHowFar()
        {
            Assert.AreEqual(0, driver.Advance(Simulation.Dt * 0.5f));
            Assert.That(driver.Alpha, Is.EqualTo(0.5f).Within(1e-3f));
            Assert.AreEqual(1, driver.Advance(Simulation.Dt * 0.75f), "the half left over plus this make one tick");
            Assert.That(driver.Alpha, Is.EqualTo(0.25f).Within(1e-3f));
            Assert.AreEqual(1, driver.Sim.Tick);
        }

        [Test]
        public void ASlowFrameRunsAtMostFiveTicksAndDropsTheRest()
        {
            Assert.AreEqual(TickDriver.MaxTicksPerFrame, driver.Advance(1f));
            Assert.That(driver.Alpha, Is.GreaterThanOrEqualTo(0f).And.LessThan(1f));
            Assert.AreEqual(0, driver.Advance(0f), "no backlog is kept");
            Assert.AreEqual(TickDriver.MaxTicksPerFrame, driver.Sim.Tick);
        }

        [Test]
        public void AFrozenClockMovesOnlyByStep()
        {
            driver.Freeze();
            Assert.AreEqual(0, driver.Advance(1f));
            driver.Step(3);
            Assert.AreEqual(3, driver.Sim.Tick);
            Assert.AreEqual(1f, driver.Alpha);
        }
    }
}
