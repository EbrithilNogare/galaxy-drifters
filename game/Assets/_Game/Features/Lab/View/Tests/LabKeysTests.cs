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
    /// <summary>A key of the Lab that would be refused is grey, and wakes up by itself when what was missing is there.</summary>
    public class LabKeysTests
    {
        [OneTimeSetUp]
        public void Bake() => Assert.IsEmpty(DataBake.Run(), "data/ has problems");

        [TearDown]
        public void Clean() => EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        [Test]
        public void UpgradeAndCraftAreGreyUntilTheyCanBePaid()
        {
            EditorSceneManager.OpenScene(ProjectSetup.BootScene);
            var root = Object.FindAnyObjectByType<GameRoot>();
            root.Show();
            root.Driver.Freeze();
            root.Driver.Step(2);
            var hud = Object.FindAnyObjectByType<HudView>();
            hud.Draw();
            var sim = root.Driver.Sim;
            var room = LabFeature.RoomOf(sim.World, 1);
            hud.Open(LabView.Screen);
            var screen = hud.FrameRoot.GetComponentInChildren<LabScreen>();
            bool Key(string card, string label)
            {
                screen.Pose(-1f, "Pick-" + card);
                screen.Refresh();
                return screen.GetComponentsInChildren<UiButton>().First(b => b.GetComponentsInChildren<UiText>().Any(t => t.Text == label.ToUpperInvariant())).Interactable;
            }

            room.Gas[0] = 0;
            Assert.IsFalse(Key("hydrogen", "Upgrade"), "no gas");
            Assert.IsFalse(Key("crafter", "Craft"), "no gas for a cell");
            room.Gas[0] = room.Capacity(0);
            room.Gas[1] = room.Capacity(1);
            Assert.IsTrue(Key("crafter", "Craft"), "the gas is there: nobody pressed anything");
            Assert.IsFalse(Key("hydrogen", "Upgrade"), "gas, but not enough Lode");
            sim.World.Find<Wallet>().Get(1).Lode = 5000;
            Assert.IsTrue(Key("hydrogen", "Upgrade"));
            sim.World.Ships.Get(1).CombatUntil = sim.Tick + 100;
            Assert.IsFalse(Key("hydrogen", "Upgrade"), "not in a fight");
        }
    }
}
