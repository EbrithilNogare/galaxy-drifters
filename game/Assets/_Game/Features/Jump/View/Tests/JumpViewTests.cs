using System.Linq;
using GD.App.View;
using GD.Core.Sim;
using GD.EditorTools;
using GD.Features.Hud.View;
using GD.Features.Jump.Sim;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace GD.Features.Jump.View.Tests
{
    /// <summary>The jump panel on the real game: with no gates charted nothing shows; with Sol's Narrows arc and the ship in its arc the panel shows the key and the name, a press without the drive says why
    /// in the amber line, with the drive the key starts the charge and says Stop, and the Map card's note follows the drive.</summary>
    public class JumpViewTests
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
            Assert.IsNotNull(view, "the jump View is not started by App/View/FeatureList.cs");
            jumps = JumpFeature.Of(root.Driver.Sim);
        }

        [TearDown]
        public void Clean() => EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        void InTheArc(float degrees)
        {
            var sim = root.Driver.Sim;
            var place = sim.World.Find<Place>().Get(1);
            sim.World.Bodies.Get(1) = Body.At(place.Middle + JumpFeature.Direction(degrees) * (0.9f * place.Radius));
            sim.World.Find<Cells>().Get(1).Count = 2;
            root.Driver.Step(1);
            view.Refresh();
        }

        void Press()
        {
            view.Key.Button.onClick.Invoke();
            root.Driver.Step(1);
            view.Refresh();
        }

        /// <summary>Sol gets a black hole in its middle for the test, and the ship the crossing and cells; it flies <paramref name="dx"/> cells east of the middle (the warning ring is 2.5 radii of 15).</summary>
        JumpDrive Hole(float dx, bool crossing = true)
        {
            var sim = root.Driver.Sim;
            var place = sim.World.Find<Place>().Get(1);
            jumps.Chart(jumps.Gates, jumps.Uncharted, new JumpHole(place.Middle, 15f, "kilns", "The Kilns"));
            sim.World.Find<JumpDrive>().Set(1, new JumpDrive { Crosses = crossing });
            sim.World.Find<Cells>().Get(1).Count = 2;
            return At(dx);
        }

        JumpDrive At(float dx)
        {
            var sim = root.Driver.Sim;
            sim.World.Bodies.Get(1) = Body.At(sim.World.Find<Place>().Get(1).Middle + new Vec2(dx, 0f));
            root.Driver.Step(1);
            view.Refresh();
            return JumpFeature.StateOf(sim.World, 1).Value;
        }

        [Test]
        public void TheKeyJStartsAndStopsTheChargeAsTheJumpKeyDoesAndOnlyWhileThatKeyIsThere()
        {
            var sim = root.Driver.Sim;
            sim.Send(new Command(JumpFeature.DebugGrant, 1));
            root.Driver.Step(1);
            bool Charging() => (JumpFeature.StateOf(sim.World, 1) ?? default).Charging;
            void J() { view.PressKey(); root.Driver.Step(1); view.Refresh(); }
            view.Refresh();
            J();
            Assert.That((view.Key, Charging(), (JumpFeature.StateOf(sim.World, 1) ?? default).Notices), Is.EqualTo(((UI.UiButton)null, false, 0)), "outside an arc there is no key, and J does nothing");
            InTheArc(jumps.Gates[0].Degrees);
            J();
            Assert.That(Charging(), Is.True, "J starts the charge");
            J();
            Assert.That(Charging(), Is.False, "and stops it");
            var hud = Object.FindAnyObjectByType<HudView>();
            hud.Draw();
            hud.Open("Map");
            hud.Draw();
            J();
            Assert.That(Charging(), Is.False, "an open screen covers the key: J does nothing");
        }

        [Test]
        public void TheHolesQuestionShowsWhileTheSimAsksAndItsKeysSendTheAnswers()
        {
            Assert.That(Hole(100f).Asking, Is.False);
            Assert.That(view.Asking, Is.False, "far from the hole: no question");
            Assert.That(At(30f).Asking, Is.True, "in the warning ring the Sim asks");
            Assert.That(view.Asking, Is.True, "the question shows");
            Assert.That(view.Cross, Is.Not.Null);
            Assert.That(view.NotNow, Is.Not.Null);
            Assert.That(view.Key, Is.Null, "no jump key with it");
            view.Cross.Button.onClick.Invoke();
            root.Driver.Step(1);
            view.Refresh();
            var d = JumpFeature.StateOf(root.Driver.Sim.World, 1).Value;
            Assert.That((d.Armed, d.Asking, view.Asking), Is.EqualTo((true, false, false)), "Cross arms the crossing and the question closes");
            At(100f);   // leave the ring
            Assert.That(At(30f).Asking, Is.True, "a new approach asks again");
            view.NotNow.Button.onClick.Invoke();
            root.Driver.Step(1);
            view.Refresh();
            d = JumpFeature.StateOf(root.Driver.Sim.World, 1).Value;
            Assert.That((d.Armed, d.Asking, view.Asking), Is.EqualTo((false, false, false)), "Not now closes it and arms nothing");
        }

        [Test]
        public void AHoleWithTwoWaysHasAKeyForEachAndTheWayOnWantsACell()
        {
            Hole(100f);
            var sim = root.Driver.Sim;
            var place = sim.World.Find<Place>().Get(1);
            jumps.Chart(jumps.Gates, jumps.Uncharted, new JumpHole(place.Middle, 15f, "drain", "The Drain", true, new JumpOn("leaving", "The Leaving", null)));
            At(30f);
            Assert.That((view.Cross.Label, view.CrossOn.Label, view.CrossOn.Interactable), Is.EqualTo((UI.UiFont.Normalize("The Drain"), UI.UiFont.Normalize("The Leaving"), true)));
            view.CrossOn.Button.onClick.Invoke();
            root.Driver.Step(1);
            view.Refresh();
            var d = JumpFeature.StateOf(sim.World, 1).Value;
            Assert.That((d.Armed, d.On, view.Asking), Is.EqualTo((true, true, false)), "the way on is armed");
            At(100f);
            sim.World.Find<Cells>().Get(1).Count = 0;
            At(30f);
            Assert.That((view.Cross.Interactable, view.CrossOn.Interactable), Is.EqualTo((true, false)), "without a cell only the free way back");
        }

        [Test]
        public void TheCoverOfAJumpGoesOverToTheNextSystemOnceAndClearsThere()
        {
            JumpArrival.Drop();
            JumpArrival.Cover("lens", 1f, 0.4f);
            Assert.That(view.Arrive(), Is.False, "no jump is leaving: nothing is handed over");
            JumpArrival.Cover("lens", 1f, 0.4f);
            JumpArrival.Go();
            Assert.That(view.Arrive(), Is.True);
            Assert.That((view.Looks.Showing, view.Looks.Covered, view.Looks.Fx.Name), Is.EqualTo((true, true, "lens")), "covered from the first frame");
            Assert.That(view.Looks.Buffer.Opaque(), Is.True, "not one texel of the new system shows");
            view.Refresh(0.04f);
            Assert.That(view.Looks.Buffer.Opaque(), Is.False, "it starts to clear");
            Assert.That(view.Looks.Showing, Is.True);
            view.Refresh(0.04f);
            for (var i = 0; i < 20; i++) view.Refresh(0.04f);   // 0.9 s: more than flashSeconds
            Assert.That(view.Looks.Showing, Is.False, "cleared: never locks the game");
            Assert.That(view.Arrive(), Is.False, "read once");
            JumpArrival.Cover("nonsense", 0f, 0f);
            JumpArrival.Go();
            Assert.That(view.Arrive(), Is.False, "an unknown look hands nothing over");
        }

        [Test]
        public void TheFlightIsDarkRoundTheShipInItsMiddleAndGivesEverythingBack()
        {
            var ship = root.Bodies.Of(1);
            Material[] Worn() => ship.GetComponentsInChildren<Renderer>(true).SelectMany(r => r.sharedMaterials).ToArray();
            var sky = Object.FindAnyObjectByType<GD.Core.View.Nebula>().GetComponent<Renderer>();
            var was = Worn();
            var flight = view.Begin(0f, 0f);
            flight.Fly(.01f);
            Assert.That(flight.Dark, Is.LessThan(.01f), "it starts in the system as it was");
            flight.Fly(1.6f);
            Assert.That(flight.Dark, Is.InRange(.4f, .6f), "about half gone after a sixth");
            Assert.That(sky.enabled, Is.True);
            flight.Fly(2.4f);
            Assert.That((flight.Dark, sky.enabled), Is.EqualTo((1f, false)), "black, and the sky is not even drawn");
            Assert.That(Worn().Select(m => m.renderQueue), Is.All.GreaterThanOrEqualTo(3100), "the ship is drawn over the dark");
            flight.Stop();
            Assert.That(Worn(), Is.EqualTo(was), "its own materials again");
            Assert.That(sky.enabled, Is.True);
            var into = view.Begin(0f, jumps.Tuning.Path.Half);
            Assert.That(into.Dark, Is.EqualTo(1f), "the next system is covered from its first frame");
            into.Stop();
        }

        string[] Texts(Component of) => of.GetComponentsInChildren<UI.UiText>(true).Select(x => x.Text).ToArray();

        [Test]
        public void AnArcWithATollSaysItBeforeTheJumpAndWhatWasPaidInTheNextSystemOnce()
        {
            var t = jumps.Tuning;
            string Say(string words, params int[] lode) => UI.UiFont.Normalize(string.Format(words, lode.Select(n => (object)(UI.UiWords.Spaced(n) + UI.UiWords.LD)).ToArray()));
            var purse = root.Driver.Sim.World.Find<GD.Core.Sim.Wallet>().Get(1).Free;
            jumps.Chart(new[] { new JumpGate("narrows", "The Narrows", 120, purse), new JumpGate("shallows", "The Shallows", 240) });
            root.Driver.Sim.Send(new Command(JumpFeature.DebugGrant, 1));
            InTheArc(120);
            Assert.That(Texts(view.Card), Has.Some.EqualTo(Say(t.Toll, purse)));
            var high = view.Card.sizeDelta.y;
            InTheArc(240);
            Assert.That(Texts(view.Card).Any(x => x.Contains("TOLL")), Is.False, "no toll, no line");
            Assert.That(view.Card.sizeDelta.y, Is.LessThanOrEqualTo(high));
            jumps.Chart(new[] { new JumpGate("narrows", "The Narrows", 120, purse + 1000) });
            InTheArc(120);
            Assert.That(Texts(view.Card), Has.Some.EqualTo(Say(t.TollShort, purse + 1000, purse)), "who has less reads what they will pay");
            Press();
            Assert.That(Texts(view.Card), Has.Some.EqualTo(Say(t.TollShort, purse + 1000, purse)), "also while it charges");
            JumpArrival.Drop();
            root.Driver.Step(jumps.ChargeTicks);
            view.Refresh();
            JumpArrival.Go();
            Assert.That(JumpArrival.TakeWord(), Is.EqualTo(string.Format(t.TollPaid, UI.UiWords.Spaced(purse) + UI.UiWords.LD)));
            Assert.That(JumpArrival.TakeWord(), Is.Null, "once");
        }

        [Test]
        public void WithoutTheCrossingTheHoleAsksNothingAndShowsNoPanel()
        {
            Hole(30f, crossing: false);
            Assert.That(view.Asking, Is.False);
        }

        [Test]
        public void ASystemWithNoArcShowsNoPanelAnywhereOnTheRing()
        {
            Assert.That(jumps.Gates.Select(g => g.Target), Is.EquivalentTo(new[] { "narrows", "shallows" }), "Sol has two arcs today: the Narrows and the Shallows, both built");
            jumps.Chart(new JumpGate[0]);   // a system none of whose neighbours is built
            for (int deg = 0; deg < 360; deg += 30)
            {
                InTheArc(deg);
                Assert.That(view.Key, Is.Null, $"{deg}°");
            }
        }

        [Test]
        public void InTheArcThePanelShowsAPressWithoutTheDriveSaysWhyAndWithItTheChargeStarts()
        {
            jumps.Chart(new[] { new JumpGate("narrows", "The Narrows", 120) });
            InTheArc(0);
            Assert.That(view.Key, Is.Null, "east is no arc");
            InTheArc(120);
            Assert.That(view.Key, Is.Not.Null, "the Narrows' arc");
            Assert.That(view.Card.GetComponentsInChildren<GD.UI.UiText>(true), Has.Some.Property("Text").EqualTo(GD.UI.UiFont.Normalize("The Narrows")));
            var hud = Object.FindAnyObjectByType<HudView>();
            Assert.That(hud.Slots.JumpNote(root.Driver.Sim, 1, "narrows"), Is.EqualTo(jumps.Tuning.NoDrive), "the Map's note: no drive");
            Press();
            Assert.That((view.LineShown, view.LineNotice), Is.EqualTo((true, JumpFeature.NoDrive)));
            root.Driver.Sim.Send(new Command(JumpFeature.DebugGrant, 1));
            root.Driver.Step(1);
            Press();
            Assert.That(JumpFeature.StateOf(root.Driver.Sim.World, 1).Value.Charging, Is.True);
            Assert.That(view.Key.GetComponentsInChildren<UnityEngine.UI.Image>(true), Has.Some.Property("name").EqualTo("Icon Stop"), "the key shows the stop mark while it charges");
            Assert.That(hud.Slots.JumpNote(root.Driver.Sim, 1, "narrows"), Is.Null, "with the drive nothing stands in the way");
            Assert.That(hud.Slots.JumpCourse(root.Driver.Sim, 1, "narrows"), Is.Not.Null, "and the Map can set a course to the arc");
            Assert.That(hud.Slots.JumpCourse(root.Driver.Sim, 1, "fence"), Is.Null);
            Assert.That(hud.Slots.JumpNote(root.Driver.Sim, 1, "fence"), Is.EqualTo(jumps.Tuning.Uncharted));
            Press();
            Assert.That((JumpFeature.StateOf(root.Driver.Sim.World, 1).Value.Charging, view.LineNotice), Is.EqualTo((false, JumpFeature.Stopped)));
        }
    }
}
