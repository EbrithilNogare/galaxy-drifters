using GD.App.View;
using GD.Core.Sim;
using GD.Core.View;
using NUnit.Framework;
using UnityEngine;

namespace GD.EditorTools.Tests
{
    /// <summary>The App tells the Sim the real time (Core's WallClock) at the first look and after a sleep, stays quiet while the two agree, and never tells a frozen clock.</summary>
    public class ClockTellerTests
    {
        const long Now = 1_800_000_000;
        GameObject host;

        [TearDown]
        public void Drop() => Object.DestroyImmediate(host);

        [Test]
        public void ItSpeaksOnlyWhenTheGameFellBehindAndNeverToAFrozenClock()
        {
            host = new GameObject("Clock");
            var driver = host.AddComponent<TickDriver>();
            var sim = new Simulation(1, new WallClock());
            var player = sim.World.Create();
            sim.World.Ships.Set(player, new Ship { Class = "nano" });
            driver.Run(sim);
            var teller = ClockTeller.Attach(host, driver, player);

            Assert.IsTrue(teller.Look(Now), "a new game knows no time");
            sim.Step(31);
            Assert.AreEqual(Now + 1, WallClock.Second(sim));
            Assert.IsFalse(teller.Look(Now + 1), "in step: no command");
            Assert.IsFalse(teller.Look(Now + 2), "a second is no news");
            Assert.IsTrue(teller.Look(Now + 3600), "the page was hidden for an hour");
            sim.Step(1);
            Assert.AreEqual(Now + 3600, WallClock.Second(sim));
            driver.Freeze();
            Assert.IsFalse(teller.Look(Now + 9000));
        }
    }
}
