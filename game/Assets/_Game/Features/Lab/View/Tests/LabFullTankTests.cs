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
    /// <summary>A full tank gathers nothing more, so the game says it: the dot of the Lab button lights until the player looked, and the tank's display reads Full.</summary>
    public class LabFullTankTests
    {
        [OneTimeSetUp]
        public void Bake() => Assert.IsEmpty(DataBake.Run(), "data/ has problems");

        [TearDown]
        public void Clean() => EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        static string Fill => LabFeature.Fill + ":gas";

        [Test]
        public void AFullTankLightsTheDotOnceAndItsDisplaySaysFull()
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
            Assert.IsTrue(Object.FindObjectsByType<UiText>(FindObjectsSortMode.None).Any(t => t.Text == "FULL"), "the tank's display says so");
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
    }
}
