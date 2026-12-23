using System.Collections;
using System.Linq;
using GD.App.Sim;
using GD.App.View;
using GD.Core.Sim;
using GD.Core.View;
using GD.Data;
using GD.Features.Jump.Sim;
using GD.Features.Jump.View;
using GD.Features.Map.Sim;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace GD.App.Tests
{
    /// <summary>A jump in the running game (docs/design/05-energy-flight.md → Jumps between systems): the charge ends, the clock stops, the save of the next system waits while the ship flies off and the device save is held, no second jump
    /// comes, then Boot is built again from that save: the ship in the arc that faces back, one cell spent, the drive owned, the jump counted, nothing held. The data lays out Sol and the Narrows, so the made-up arc (charted over the real one) leads from Sol to Sol, drawn
    /// where the map draws the Narrows. Run once with the device save off (the Editor: the save goes over in memory) and once on (it is written, as on the web); the player's own PlayerPrefs save is put aside and back.</summary>
    public class JumpRestartTest
    {
        [UnityTest]
        public IEnumerator AJumpBuildsTheNextSystemFromItsSave() => Jump(false);

        [UnityTest]
        public IEnumerator AJumpWritesTheNextSystemsSaveOnTheDevice()
        {
            string[] keys = { DeviceSave.TextKey, DeviceSave.WrittenKey, DeviceSave.BackupKey };
            var kept = keys.Select(k => PlayerPrefs.HasKey(k) ? PlayerPrefs.GetString(k) : null).ToArray();
            foreach (var k in keys) PlayerPrefs.DeleteKey(k);
            try { yield return Jump(true); }
            finally
            {
                DeviceSave.Enabled = false;
                for (int i = 0; i < keys.Length; i++) { if (kept[i] != null) PlayerPrefs.SetString(keys[i], kept[i]); else PlayerPrefs.DeleteKey(keys[i]); }
                PlayerPrefs.Save();
            }
        }

        static IEnumerator Jump(bool device)
        {
            SceneManager.LoadScene("Boot");
            GameRoot root = null;
            for (int frame = 0; frame < 300 && (root == null || root.Driver == null || root.Driver.Sim == null); frame++) { yield return null; root = Object.FindAnyObjectByType<GameRoot>(); }
            Assert.NotNull(root, "Boot has no GameRoot");
            root.Driver.Freeze();
            var sim = root.Driver.Sim;
            var data = GameData.Load(out _, false);
            var plan = new MapPlan(data);
            var degrees = Travel.Drawn(plan, plan.SystemIndex("sol"), plan.SystemIndex("narrows"));
            var jumps = JumpFeature.Of(sim);
            jumps.Chart(new[] { new JumpGate("sol", "Sol", degrees) });
            var place = sim.World.Find<Place>().Get(1);
            sim.World.Bodies.Get(1) = Body.At(place.Middle + JumpFeature.Direction(degrees) * (0.9f * place.Radius));
            sim.Send(new Command(JumpFeature.DebugGrant, 1));
            root.Driver.Step(1);
            sim.World.Find<Cells>().Get(1).Count = 2;
            sim.Send(new Command(JumpFeature.Charge, 1));
            root.Driver.Step(jumps.ChargeTicks + 2);

            var trip = Object.FindAnyObjectByType<JumpTrip>();
            Assert.NotNull(trip.Next, "the save of the next system waits for the flight");
            Assert.IsTrue(DeviceSave.Blocked, "the device save is held while the ship flies off");
            Assert.IsTrue(root.Driver.Frozen);
            root.Driver.Step(30);
            Assert.AreEqual(1, JumpFeature.StateOf(sim.World, 1).Value.Jumps, "one jump, never a second");
            var arrival = place.Middle + JumpFeature.Direction(degrees + 180.0) * (0.9f * place.Radius);
            if (device) DeviceSave.Enabled = true;

            string written = null;
            var started = Time.unscaledTime;   // the flight's own clock (frame time): realtimeSinceStartup mixed in a second clock and failed by a frame on CI
            GameRoot next = null;
            while (Time.unscaledTime - started < 15f)
            {
                if (device && written == null && DeviceSave.Text != null) { written = DeviceSave.Text; DeviceSave.Enabled = false; }   // written: the new game reads it from memory, so no sync starts in a test
                next = Object.FindAnyObjectByType<GameRoot>();
                if (next != null && next != root && next.Driver != null && next.Driver.Sim != null) break;
                yield return null;
            }
            var path = JumpTuning.Of(data).Path;
            Assert.That(Time.unscaledTime - started, Is.GreaterThanOrEqualTo(path.Half - 0.05f), "the first half was flown first");
            Assert.That(next != null && next != root, "a new GameRoot was built");
            var landed = Object.FindAnyObjectByType<JumpView>();
            Assert.That(landed != null && landed.Flight != null && landed.Flight.Arriving, "the flight goes on in the new system, from its first frames");
            Assert.That(landed.Flight.Time, Is.GreaterThan(path.Half - 0.5f).And.LessThan(path.Brake), "where the old one left it");
            Assert.IsTrue(next.Driver.Frozen, "nothing hunts a ship that is not there yet");
            for (started = Time.unscaledTime; landed.Flight != null && Time.unscaledTime - started < 30f;) yield return null;
            Assert.IsTrue(landed.Flight == null && !next.Driver.Frozen, "it arrives and the clock runs");
            while (next.Driver.Sim.Tick <= 2) yield return null;
            var world = next.Driver.Sim.World;
            Assert.That((world.Bodies.Get(1).Pos - arrival).Length, Is.LessThan(0.5f), "in the arc that faces back, at 0.9 of the radius");
            Assert.AreEqual(1, world.Find<Cells>().Get(1).Count, "one cell spent");
            Assert.IsTrue(JumpFeature.StateOf(world, 1).Value.Owned, "the drive is the pilot's");
            Assert.AreEqual(1, GameSave.Capture(next.Driver.Sim, 1, null, 0).Achievements.Counts.Single(c => c.Id == "jumps").N, "the jump is counted");
            Assert.IsFalse(DeviceSave.Blocked, "nothing is held");
            if (!device) yield break;
            Assert.NotNull(written, "the next system's save was written on the device");
            var at = Json.Parse(written).Need("at");
            Assert.AreEqual("sol", at.Need("sys").AsString());
            Assert.That(at.Need("x").AsFloat(), Is.EqualTo(arrival.X).Within(1e-3f));
            Assert.That(at.Need("y").AsFloat(), Is.EqualTo(arrival.Y).Within(1e-3f));
        }
    }
}
