using GD.App.View;
using GD.Core.Sim;
using GD.EditorTools;
using GD.Features.Jump.Sim;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace GD.Features.Jump.View.Tests
{
    /// <summary>The countdown of a jump on the real game: the rail starts with the charge at the ship, grows with it, breaks when the charge is cancelled, is left standing when the jump is done, and the panel's number beats.</summary>
    public class JumpChargeTests
    {
        GameRoot root;
        JumpView view;
        JumpSystem jumps;

        [OneTimeSetUp]
        public void Bake() => Assert.IsEmpty(DataBake.Run(), "data/ has problems");

        [SetUp]
        public void Game()
        {
            EditorSceneManager.OpenScene(ProjectSetup.BootScene);
            root = Object.FindAnyObjectByType<GameRoot>();
            root.Show();
            root.Driver.Freeze();
            root.Driver.Step(2);
            view = Object.FindAnyObjectByType<JumpView>();
            var sim = root.Driver.Sim;
            jumps = JumpFeature.Of(sim);
            jumps.Chart(new[] { new JumpGate("narrows", "The Narrows", 90) });
            var place = sim.World.Find<Place>().Get(1);
            sim.World.Bodies.Get(1) = Body.At(place.Middle + JumpFeature.Direction(90) * (.9f * place.Radius));
            sim.World.Find<Cells>().Get(1).Count = 2;
            Send(JumpFeature.DebugGrant);
            Look();
        }

        [TearDown]
        public void Clean()
        {
            view.Flight?.Stop();
            JumpArrival.Drop();
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }

        void Send(string type) { root.Driver.Sim.Send(new Command(type, 1)); root.Driver.Step(1); }

        void Look(float dt = 0f) { view.Refresh(dt); root.Bodies.Draw(); view.Draw(); }

        [Test]
        public void TheRailStartsWithTheChargeAndGrowsWithItAtTheShipTowardTheNeighbour()
        {
            Assert.That((view.Rail, view.Count), Is.EqualTo(((JumpCharge)null, (RectTransform)null)), "nothing before the press");
            Send(JumpFeature.Charge);
            Look();
            Assert.That((view.Rail.Now, view.Rail.Shown), Is.EqualTo((JumpCharge.Phase.Charging, true)));
            Assert.That(view.Rail.Grown, Is.LessThan(.1f));
            Assert.That(view.Count, Is.Not.Null, "the panel counts");
            root.Driver.Step(jumps.ChargeTicks / 2);
            Look();
            Assert.That(view.Rail.Grown, Is.EqualTo(JumpCharge.Pairs / 2f).Within(.1f), "half the time, half the pairs");
            Assert.That(Vector3.Distance(view.Rail.Centre, root.Bodies.Of(1).position), Is.LessThan(.001f), "at the ship");
            Assert.That(Vector3.Distance(view.Rail.Way, Vector3.forward), Is.LessThan(.001f), "north, where the neighbour lies");
        }

        [Test]
        public void ACancelledChargeBreaksTheRailWhichIsGoneSoonAndTheNextChargeStartsAgain()
        {
            Send(JumpFeature.Charge);
            root.Driver.Step(jumps.ChargeTicks / 2);
            Look();
            Send(JumpFeature.Charge);
            Look(.05f);
            Assert.That((view.Rail.Now, view.Rail.Shown, view.Count), Is.EqualTo((JumpCharge.Phase.Broken, true, (RectTransform)null)));
            for (var t = 0f; t < JumpCharge.BreakSeconds + .1f; t += .1f) Look(.1f);
            Assert.That((view.Rail.Now, view.Rail.Shown), Is.EqualTo((JumpCharge.Phase.Off, false)));
            Send(JumpFeature.Charge);
            Look();
            Assert.That(view.Rail.Now, Is.EqualTo(JumpCharge.Phase.Charging));
            Assert.That(view.Rail.Grown, Is.LessThan(.1f));
        }

        [Test]
        public void ADoneJumpLeavesTheRailWholeAndItFades()
        {
            Send(JumpFeature.Charge);
            Look();
            for (var i = 0; i < jumps.ChargeTicks; i++) root.Driver.Sim.Step();   // not through the driver: App would hold the device's save for the next system
            Look(.05f);
            Assert.That((view.Rail.Now, view.Rail.Shown), Is.EqualTo((JumpCharge.Phase.Leaving, true)), "left standing, not broken");
            for (var t = 0f; t < JumpCharge.LeaveSeconds + .1f; t += .1f) Look(.1f);
            Assert.That(view.Rail.Shown, Is.False);
        }

        [Test]
        public void TheNumberBeatsWhenItChangesAndHarderInTheLastThreeSeconds()
        {
            Assert.That(JumpCharge.Beat(8, 0f), Is.GreaterThan(JumpCharge.Beat(8, .2f)));
            Assert.That(JumpCharge.Beat(8, .9f), Is.EqualTo(0f), "it rests before the next one");
            Assert.That(JumpCharge.Beat(3, 0f), Is.GreaterThan(JumpCharge.Beat(4, 0f)));
            Assert.That(JumpCharge.Beat(1, 0f), Is.GreaterThan(JumpCharge.Beat(3, 0f)));
            Send(JumpFeature.Charge);
            root.Driver.Step(Simulation.TickRate + 1);   // 9 has shown for a moment
            Look();
            Assert.That(view.Count.localScale.x, Is.GreaterThan(1.05f));
            root.Driver.Step(Simulation.TickRate * 2 / 3);
            Look();
            Assert.That(view.Count.localScale.x, Is.EqualTo(1f).Within(.001f));
        }
    }
}
