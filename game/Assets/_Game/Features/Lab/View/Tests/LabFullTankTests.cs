using System.Linq;
using GD.App.View;
using GD.Core.Sim;
using GD.EditorTools;
using GD.Features.Hud.View;
using GD.Features.Lab.Sim;
using GD.UI;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace GD.Features.Lab.View.Tests
{
    /// <summary>A full tank gathers nothing more, so the game says it: the dot of the Lab button lights until the player looked, and the amount on the tank's display turns orange.</summary>
    public class LabFullTankTests
    {
        [OneTimeSetUp]
        public void Bake() => Assert.IsEmpty(DataBake.Run(), "data/ has problems");

        [TearDown]
        public void Clean() => EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        static string Fill => LabFeature.Fill + ":gas";

        [Test]
        public void AFullTankLightsTheDotOnceAndItsAmountTurnsOrange()
        {
            EditorSceneManager.OpenScene(ProjectSetup.BootScene);
            var root = Object.FindAnyObjectByType<GameRoot>();
            root.Show();
            root.Driver.Freeze();
            root.Driver.Step(2);
            var hud = Object.FindAnyObjectByType<HudView>();
            hud.Draw();
            var sim = root.Driver.Sim;
            bool Dot() => hud.Slots.HasBadge(LabView.Screen, sim, 1);
            Assert.IsFalse(Dot(), "a new lab has room in its tanks");

            sim.Send(new Command(Fill, 1));
            root.Driver.Step(2);
            Assert.IsTrue(LabFeature.RoomOf(sim.World, 1).Full(0));
            Assert.IsTrue(Dot(), "a tank is full");

            hud.Open(LabView.Screen);
            var screen = hud.FrameRoot.GetComponentInChildren<LabScreen>();
            screen.Tick(0f, true);
            screen.Refresh();
            var texts = Object.FindObjectsByType<UiText>(FindObjectsSortMode.None);
            var amount = LabFeature.RoomOf(sim.World, 1).Units(0).ToString();
            Assert.IsTrue(texts.Any(t => t.Text == amount && ((Color32)t.Color).Equals(Palette.Chosen)), "how much there is to spend, in orange");
            Assert.IsFalse(texts.Any(t => t.Text == "FULL"), "never a word instead of the amount");
            hud.Close();
            Assert.IsFalse(Dot(), "seen: it does not nag");

            sim.Send(new Command(LabFeature.CraftOf("cell"), 1));   // takes hydrogen: there is room again
            root.Driver.Step(2);
            Assert.IsFalse(LabFeature.RoomOf(sim.World, 1).Full(0));
            Assert.IsFalse(Dot());
            sim.Send(new Command(Fill, 1));
            root.Driver.Step(2);
            Assert.IsTrue(Dot(), "full again: news again");
        }

        /// <summary>A phone's battery: the dashes in a lit pipe need no more than 30 pictures of the room a second, and a room where nothing moves needs none.</summary>
        [Test]
        public void WhileAPipeRunsTheRoomIsDrawnThirtyTimesASecondAndARestingRoomNotAtAll()
        {
            EditorSceneManager.OpenScene(ProjectSetup.BootScene);
            var root = Object.FindAnyObjectByType<GameRoot>();
            root.Show();
            root.Driver.Freeze();
            root.Driver.Step(2);
            var hud = Object.FindAnyObjectByType<HudView>();
            hud.Draw();
            hud.Open(LabView.Screen);
            var screen = hud.FrameRoot.GetComponentInChildren<LabScreen>();
            int Second() { for (var i = 0; i < 5; i++) screen.Tick(1f / 60f); var from = screen.Draws; for (var i = 0; i < 60; i++) screen.Tick(1f / 60f); return screen.Draws - from; }
            Assert.AreEqual(0, Second(), "nothing moves");
            LabFeature.RoomOf(root.Driver.Sim.World, 1).Gas[0] = 1_000_000;
            screen.Pick("hydrogen");   // its pipe is lit
            screen = hud.FrameRoot.GetComponentInChildren<LabScreen>();
            Assert.That(Second(), Is.InRange(28, 32));
        }
    }
}
