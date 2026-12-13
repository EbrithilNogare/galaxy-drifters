using System.Linq;
using GD.App.View;
using GD.Core.Sim;
using GD.Core.View;
using GD.EditorTools;
using GD.Features.Hud.View;
using GD.Features.Lab.Sim;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace GD.Features.Lab.View.Tests
{
    /// <summary>The Lab screen on the real game: it opens from the HUD on the whole room with a plate on every machine the ship's model has an anchor for, the zoom runs from the whole ship to the lab, a press on a machine
    /// takes the camera to it and opens its panel (Room goes back), a press sends the Sim's command, the dot of the Lab button lights while something finished and goes out when the screen has been open, and on a phone every button is a finger high.</summary>
    public class LabViewTests
    {
        [OneTimeSetUp]
        public void Bake() => Assert.IsEmpty(DataBake.Run(), "data/ has problems");

        [TearDown]
        public void Clean() => EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        static HudView Game(out GameRoot root)
        {
            EditorSceneManager.OpenScene(ProjectSetup.BootScene);
            root = Object.FindAnyObjectByType<GameRoot>();
            root.Show();
            root.Driver.Freeze();
            root.Driver.Step(2);
            foreach (var sol in Object.FindObjectsByType<GD.Features.Sol.View.SolView>(FindObjectsSortMode.None)) sol.Draw();
            var hud = Object.FindAnyObjectByType<HudView>();
            hud.Draw();
            return hud;
        }

        static LabScreen Open(HudView hud)
        {
            hud.Open(LabView.Screen);
            return hud.FrameRoot.GetComponentInChildren<LabScreen>();
        }

        [Test]
        public void TheScreenOpensOnTheRoomWithAPlateOnEveryMachine()
        {
            var screen = Open(Game(out _));
            Assert.IsNotNull(screen, "the Lab button opens the lab's own screen, not the HUD's 'not built yet'");
            var ids = screen.PlateIds.ToList();
            CollectionAssert.AreEquivalent(new[] { "hydrogen", "helium", "neon", "xenon", "crafter", "desk", "specimen", "store", "rack" }, ids);
            Assert.IsNotEmpty(screen.GetComponentsInChildren<Button>(true).Where(b => b.name.EndsWith("Research")), "the menu on the right is always open");
            var copy = GameObject.Find("Lab picture ship");
            Assert.IsNotNull(copy);
            foreach (Transform layer in copy.transform)
            {
                if (ModelParts.DeckOf(layer.name) >= 0) continue;
                foreach (var r in layer.GetComponentsInChildren<Renderer>(true)) Assert.IsFalse(r.enabled, "the interior model shows nothing of the outside: " + r.name);
            }
        }

        [Test]
        public void TheZoomGoesFromTheWholeShipToTheLabAndAPressOnAMachineSelectsItWithoutMovingTheCamera()
        {
            var screen = Open(Game(out _));
            screen.Pose(0f, "Collect");
            Assert.AreEqual(0f, screen.Zoom);
            screen.Pose(0.3f, null);
            Assert.That(screen.Zoom, Is.InRange(0.1f, 0.9f), "in the middle of the zoom");
            screen.Pose(10f, null);
            Assert.AreEqual(1f, screen.Zoom);
            var cam = Object.FindObjectsByType<Camera>(FindObjectsSortMode.None).First(c => c.name.StartsWith("Lab picture"));
            var (at, size) = (cam.transform.position, cam.orthographicSize);
            screen.Pick("desk");
            Assert.AreEqual((LabScreen.TabResearch, "desk"), (screen.Tab, screen.Chosen));
            screen.Tick(1f, true);
            Assert.AreEqual(at, cam.transform.position, "a press selects; the camera stays on the room");
            Assert.AreEqual(size, cam.orthographicSize);
            screen.Pick("specimen");
            Assert.AreEqual("desk", screen.Chosen, "the specimen tube is the desk's research");
            screen.Pick("rack");
            Assert.AreEqual(LabScreen.TabCraft, screen.Tab);
            screen.Pick("xenon");
            Assert.AreEqual(LabScreen.TabCollect, screen.Tab);
            screen.Pose(10f, "Flow");
            Assert.IsTrue(screen.FlowOn);
            screen.Pose(10f, "Room");
            Assert.IsFalse(screen.FlowOn);
        }

        [Test]
        public void APressOnAddToQueueSendsOneCraftCommandForEveryItemAndTheSimDecides()
        {
            var hud = Game(out var root);
            var sim = root.Driver.Sim;
            sim.Send(new Command(LabFeature.AwayOf(3600), 1));
            root.Driver.Step(2);
            var screen = Open(hud);
            screen.Pose(10f, "Craft");
            var add = screen.GetComponentsInChildren<Button>().First(b => b.name.EndsWith("Add to queue"));
            add.onClick.Invoke();
            root.Driver.Step(2);
            Assert.AreEqual(1, LabFeature.RoomOf(sim.World, 1).QueueCount);
        }

        [Test]
        public void TheDotOfTheLabButtonLightsWhileSomethingFinishedAndGoesOutOnceTheScreenWasOpen()
        {
            var hud = Game(out var root);
            var sim = root.Driver.Sim;
            Assert.IsFalse(hud.Slots.HasBadge("Lab", sim, 1), "a new lab: nothing has finished");
            sim.Send(new Command(LabFeature.AwayOf(7200), 1));
            root.Driver.Step(2);
            sim.Send(new Command(LabFeature.CraftOf("cell"), 1));
            root.Driver.Step(2);
            sim.Send(new Command(LabFeature.AwayOf(600), 1));
            root.Driver.Step(2);
            Assert.AreEqual(1, LabFeature.RoomOf(sim.World, 1).DoneCount);
            Assert.IsTrue(hud.Slots.HasBadge("Lab", sim, 1), "a cell was crafted");
            var screen = Open(hud);
            screen.Refresh();
            hud.Close();
            Assert.IsFalse(hud.Slots.HasBadge("Lab", sim, 1), "seen");
        }

        [Test]
        public void OnAPhoneEveryButtonOfTheScreenIsAtLeastThePhoneTapHeightHigh()
        {
            var hud = Game(out _);
            var min = hud.Slots.TapMin;
            hud.DrawThrough(Object.FindAnyObjectByType<Camera>(), 2340, 1080, true);
            foreach (var tab in new[] { "Collect", "Craft", "Research" })
            {
                var screen = Open(hud);
                screen.Pose(10f, tab);
                var buttons = screen.GetComponentsInChildren<Button>(true);
                Assert.Greater(buttons.Length, 3, tab);
                foreach (var b in buttons) Assert.GreaterOrEqual(((RectTransform)b.transform).rect.height, min, tab + ": " + b.name);
            }
        }
    }
}
