using GD.App.View;
using GD.Core.Sim;
using GD.Core.View;
using GD.EditorTools;
using GD.Features.Mining.Sim;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace GD.Features.Mining.View.Tests
{
    /// <summary>The line written by the ship when ore is taken (Core/View <see cref="PickupNotes"/>): it counts up in step with the hold's count, says only what fitted, stays in its place and goes.</summary>
    public class PickupNotesTests
    {
        [OneTimeSetUp]
        public void Bake() => Assert.IsEmpty(DataBake.Run(), "data/ has problems");

        [TearDown]
        public void Clean() => EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        static GameRoot Game(out PickupNotes notes)
        {
            EditorSceneManager.OpenScene(ProjectSetup.BootScene);
            var root = Object.FindAnyObjectByType<GameRoot>();
            root.Show();
            root.Driver.Freeze();
            root.Driver.Step(1);
            notes = Object.FindAnyObjectByType<PickupNotes>();
            notes.Use(1920, 1080, false);
            return root;
        }

        static void Take(GameRoot root, int rock)
        {
            var sim = root.Driver.Sim;
            sim.World.Bodies.Get(1) = Body.At(sim.World.Bodies.Get(rock).Pos + new Vec2(-6f, 0f));
            sim.Send(new Command(Pickups.Take, rock));
            root.Driver.Step(1);
            for (var i = 0; i < 300 && sim.World.Find<Errand>().Get(1).Count > 0; i++) root.Driver.Step(1);
        }

        static string Name(GameRoot root, int rock) => Resource.Find(GameData.Load(), root.Driver.Sim.World.Find<Rock>().Get(rock).Ore).Name;

        [Test]
        public void ARockTakenWritesItsOreByTheShipCountingUpInStepWithTheHoldAndGoesAgain()
        {
            var root = Game(out var notes);
            var sim = root.Driver.Sim;
            var name = Name(root, 8);
            Take(root, 8);
            var total = sim.World.Find<Hold>().Get(1).Items.Total;
            Assert.Greater(total, 1);
            notes.Draw();
            Assert.AreEqual(1, notes.Shown);
            Assert.That(notes.Block.GetComponent<Canvas>().renderMode, Is.EqualTo(RenderMode.WorldSpace), "it follows the ship, so it is in the 3D scene");
            Assert.Greater(notes.Coming(sim), 0, "the pieces are still coming in");
            root.Driver.Step(40);
            notes.Draw();
            Assert.That(notes.TextAt(0), Is.EqualTo("+" + total + " " + name).IgnoreCase);
            Assert.AreEqual(0, notes.Coming(sim), "all counted");
            var at = notes.Block.position;
            notes.Draw();
            Assert.That(notes.Block.position, Is.EqualTo(at), "nothing moved: the block stands where it stood");
            root.Driver.Step(200);
            notes.Draw();
            Assert.AreEqual(0, notes.Shown, "faded and gone");
        }

        [Test]
        public void OnlyWhatFittedIsCountedAndASecondThingGetsItsOwnPlace()
        {
            var root = Game(out var notes);
            var sim = root.Driver.Sim;
            sim.Send(new Command(Sim.Mining.Fill, 1));
            root.Driver.Step(1);
            Take(root, 8);
            notes.Draw();
            Assert.AreEqual(0, notes.Shown, "a full hold takes nothing: no line (HOLD FULL stands under the ship)");
            var items = sim.World.Find<Hold>().Get(1).Items;
            items.Add(sim.World.Find<Rock>().Get(8).Ore, -3);
            Take(root, 8);
            root.Driver.Step(40);
            notes.Draw();
            Assert.That(notes.TextAt(0), Is.EqualTo("+3 " + Name(root, 8)).IgnoreCase);
            items.Add(sim.World.Find<Rock>().Get(8).Ore, -2);
            Take(root, 8);
            notes.Draw();
            Assert.AreEqual(1, notes.Shown, "the same ore again adds to its line");
            root.Driver.Step(40);
            notes.Draw();
            Assert.That(notes.TextAt(0), Is.EqualTo("+5 " + Name(root, 8)).IgnoreCase);
            notes.Add(Resource.Find(GameData.Load(), "scrap"), "Cargo", 2, 28, 8, false);
            notes.Draw();
            Assert.AreEqual(2, notes.Shown, "another thing: its own line, the first stays");
            Assert.That(notes.TextAt(0), Does.StartWith("+5").IgnoreCase);
            Assert.AreEqual(0, notes.Coming(sim), "salvage does not go in the hold");
        }
    }
}
