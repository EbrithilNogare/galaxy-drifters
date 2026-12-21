using System.Collections;
using GD.App.View;
using GD.Core.Sim;
using GD.Features.Mining.Sim;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace GD.App.Tests
{
    /// <summary>The PlayMode smoke test (docs/testing.md, runner 2): the game starts and runs. The test framework fails it on any
    /// error or exception in the log, so it only has to let Boot run.</summary>
    public class BootSmokeTest
    {
        [UnityTest]
        public IEnumerator BootRuns300FramesWithNoErrorInTheLog()
        {
            SceneManager.LoadScene("Boot");
            var started = Time.realtimeSinceStartup;
            for (var frame = 0; frame < 300 || Time.realtimeSinceStartup - started < 0.5f; frame++) yield return null;

            var root = Object.FindAnyObjectByType<GameRoot>();
            Assert.NotNull(root, "Boot has no GameRoot");
            var sim = root.Driver.Sim;
            Assert.Greater(sim.Tick, 0, "the clock steps the Sim");
            foreach (var id in root.Bodies.Entities)
                Assert.IsTrue(sim.World.Alive(id) && sim.World.Bodies.Has(id), $"entity {id} is drawn but has no body in the Sim");
            var rocks = sim.World.Find<Rock>();   // Mining draws only the rocks near the ship (data/mining.json near): a far rock may be undrawn, nothing else may
            for (var id = 1; id < sim.World.NextId; id++)
                if (sim.World.Bodies.Has(id) && (rocks == null || !rocks.Has(id))) Assert.IsTrue(root.Bodies.Drawn(id), $"entity {id} has a body but is not drawn");
            Assert.IsTrue(root.Bodies.Drawn(1), "the player's ship is drawn");

            sim.Send(new Command(Commands.MoveTo, 1, new Vec2(5, 5))); // the command path; what a feature does with it is the feature's test
            var tick = sim.Tick;
            root.Driver.Freeze();
            root.Driver.Step(30);
            Assert.AreEqual(tick + 30, sim.Tick, "a frozen clock moves only by Step");
            yield return null;
            Assert.AreEqual(tick + 30, sim.Tick);
        }
    }
}
