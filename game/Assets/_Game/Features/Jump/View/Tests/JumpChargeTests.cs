using GD.App.View;
using GD.Core.Sim;
using GD.EditorTools;
using GD.Features.Jump.Sim;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace GD.Features.Jump.View.Tests
{
    /// <summary>The countdown of a jump on the real game: the light starts with the charge at the ship, grows with it, fades when the charge is cancelled, is left where it is when the jump is done, and the panel's number beats.</summary>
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
        public void TheLightStartsWithTheChargeAndGrowsWithItAtTheShipTowardTheNeighbour()
        {
            Assert.That((view.Charge, view.Count), Is.EqualTo(((JumpCharge)null, (RectTransform)null)), "nothing before the press");
            Send(JumpFeature.Charge);
            Look();
            Assert.That((view.Charge.Now, view.Charge.Shown), Is.EqualTo((JumpCharge.Phase.Charging, true)));
            Assert.That(view.Charge.Grown, Is.LessThan(.01f));
            Assert.That(view.Count, Is.Not.Null, "the panel counts");
            root.Driver.Step(jumps.ChargeTicks / 2);
            Look();
            Assert.That(view.Charge.Grown, Is.EqualTo(.5f).Within(.01f), "half the time, half grown");
            Assert.That(Vector3.Distance(view.Charge.Centre, root.Bodies.Of(1).position), Is.LessThan(.001f), "at the ship");
            Assert.That(Vector3.Distance(view.Charge.Way, Vector3.forward), Is.LessThan(.001f), "north, where the neighbour lies");
        }

        [Test]
        public void ACancelledChargeFadesOutSoonAndTheNextChargeStartsAgain()
        {
            Send(JumpFeature.Charge);
            root.Driver.Step(jumps.ChargeTicks / 2);
            Look();
            Send(JumpFeature.Charge);
            Look(.05f);
            Assert.That((view.Charge.Now, view.Charge.Shown, view.Count), Is.EqualTo((JumpCharge.Phase.Cancelled, true, (RectTransform)null)));
            for (var t = 0f; t < JumpCharge.CancelSeconds + .1f; t += .1f) Look(.1f);
            Assert.That((view.Charge.Now, view.Charge.Shown), Is.EqualTo((JumpCharge.Phase.Off, false)));
            Send(JumpFeature.Charge);
            Look();
            Assert.That(view.Charge.Now, Is.EqualTo(JumpCharge.Phase.Charging));
            Assert.That(view.Charge.Grown, Is.LessThan(.01f));
        }

        [Test]
        public void ADoneJumpLeavesTheLightWhereItWasAndItFades()
        {
            Send(JumpFeature.Charge);
            Look();
            for (var i = 0; i < jumps.ChargeTicks; i++) root.Driver.Sim.Step();   // not through the driver: App would hold the device's save for the next system
            Look(.05f);
            Assert.That((view.Charge.Now, view.Charge.Shown), Is.EqualTo((JumpCharge.Phase.Leaving, true)), "left, not cancelled");
            for (var t = 0f; t < JumpCharge.LeaveSeconds + .1f; t += .1f) Look(.1f);
            Assert.That(view.Charge.Shown, Is.False);
        }

        [Test]
        public void APressHeldOrFreshSteersNothingWhileItChargesAndTheHeldOneSteersAsSoonAsItIsCancelled()
        {
            var sim = root.Driver.Sim;
            var pointer = Object.FindAnyObjectByType<GD.Core.View.PointerInput>();
            var at = sim.World.Bodies.Get(1).Pos;
            var far = at + new Vec2(60f, -40f);
            float Gone() => (sim.World.Bodies.Get(1).Pos - at).Length;
            Send(JumpFeature.Charge);
            pointer.Steer(far, true, false);
            root.Driver.Step(10);
            pointer.Steer(far, false, false);
            root.Driver.Step(10);
            Assert.That(Gone(), Is.LessThan(.1f), "a held press steers nothing");
            Send(JumpFeature.Charge);
            pointer.Steer(far, false, false);   // the same press, the pointer not moved
            root.Driver.Step(20);
            Assert.That(Gone(), Is.GreaterThan(2f), "still held when the helm is back: it flies there");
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
