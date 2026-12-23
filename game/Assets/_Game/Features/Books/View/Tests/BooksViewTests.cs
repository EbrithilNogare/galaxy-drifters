using System.Linq;
using GD.App.View;
using GD.Core.Sim;
using GD.Core.View;
using GD.EditorTools;
using GD.Features.Books.Editor;
using GD.Features.Books.Sim;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace GD.Features.Books.View.Tests
{
    /// <summary>The old wrecks with pieces of books on the real game: the model list is current, every wreck is drawn where it lies and named, taking one says how many pieces, and it goes.</summary>
    public class BooksViewTests
    {
        [OneTimeSetUp]
        public void Bake() => Assert.IsEmpty(DataBake.Run(), "data/ has problems");

        [TearDown]
        public void Clean() => EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        static GameRoot Game(string system, out BooksView view)
        {
            EditorSceneManager.OpenScene(ProjectSetup.BootScene);
            var root = Object.FindAnyObjectByType<GameRoot>();
            typeof(GameRoot).GetField("carried", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).SetValue(null, new SaveData { System = system });
            root.Show();
            root.Driver.Freeze();
            root.Driver.Step(6);
            Snapshot.DrawAll(root);
            view = Object.FindAnyObjectByType<BooksView>();
            view.Draw();
            return root;
        }

        [Test]
        public void TheModelListIsCurrent()
        {
            var set = AssetDatabase.LoadAssetAtPath<ModelSet>(BooksSetup.Asset);
            Assert.NotNull(set, $"{BooksSetup.Asset} is missing: run BooksSetup");
            CollectionAssert.AreEqual(BooksSetup.Wanted(), set.models.Select(e => e.id).ToArray(), "out of date: run BooksSetup");
            foreach (var e in set.models) Assert.NotNull(e.model, e.id);
        }

        [Test]
        public void SolHasNoneAndTheSwallowFive()
        {
            Game("sol", out var view);
            Assert.AreEqual(0, view.Shown);
            Game("swallow", out view);
            Assert.AreEqual(5, view.Shown);
        }

        [Test]
        public void TakingAWreckSaysHowManyPiecesAndItGoes()
        {
            var root = Game("swallow", out var view);
            var sim = root.Driver.Sim;
            var store = sim.World.Find<BookWreck>();
            var wreck = Enumerable.Range(1, sim.World.NextId - 1).First(id => store.Has(id));
            Assert.That(Vector3.Distance(root.Bodies.Of(wreck).position, SimSpace.ToWorld(sim.World.Bodies.Get(wreck).Pos)), Is.LessThan(5f), "drawn where it lies");
            sim.World.Bodies.Get(1) = Body.At(sim.World.Bodies.Get(wreck).Pos);
            sim.Send(new Command(Pickups.Take, wreck));
            root.Driver.Step(40);
            var notes = Object.FindAnyObjectByType<PickupNotes>();
            notes.Draw();
            Assert.That(notes.TextAt(0), Does.Contain("5").And.Contain("Krett books").IgnoreCase);
            root.Driver.Step(90);
            view.Draw();
            Assert.AreEqual(4, view.Shown);
        }
    }
}
