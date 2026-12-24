using GD.App.View;
using GD.EditorTools;
using GD.Features.Hud.View;
using GD.Features.Lab.Sim;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace GD.Features.Lab.View.Tests
{
    /// <summary>The cell store of the Lab screen's room shows what is in it: a cradle for each cell it holds, a cell for each one stored.</summary>
    public class LabStoreTests
    {
        [OneTimeSetUp]
        public void Bake() => Assert.IsEmpty(DataBake.Run(), "data/ has problems");

        [TearDown]
        public void Clean() => EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        [Test]
        public void TheQueueCarriesWhatEachWaitingJobMakes()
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
            var room = LabFeature.RoomOf(root.Driver.Sim.World, 1);
            int cell = room.Plan.RecipeOf(LabPlan.CellId), parts = room.Plan.RecipeOf(LabPlan.PartsId);
            foreach (var (queue, on) in new[] { (new int[0], new string[0]), (new[] { cell }, new string[0]), (new[] { cell, parts, cell }, new[] { "parts", "cell" }) })
            {
                for (var i = 0; i < queue.Length; i++) room.Queue[i] = queue[i];
                room.QueueCount = queue.Length; room.Version++;
                screen.Tick(0f, true);
                CollectionAssert.AreEqual(on, screen.QueueThings, "the job in the crafter is not on the conveyor");
            }
        }

        [Test]
        public void TheStoreShowsAsManyCellsAsAreStored()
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
            var room = LabFeature.RoomOf(root.Driver.Sim.World, 1);
            for (var level = 1; level <= 5; level++)
            {
                room.Level[room.Plan.PartOf("store")] = level;
                foreach (var stored in new[] { 0, 1, room.CellCapacity / 2, room.CellCapacity })
                {
                    room.Cells = stored; room.Version++;
                    screen.Tick(0f, true);
                    Assert.AreEqual((stored, room.CellCapacity), screen.StoreCells, $"level {level}: a cradle for each cell it holds, a cell for each one stored");
                }
            }
        }
    }
}
