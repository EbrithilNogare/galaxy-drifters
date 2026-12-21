using System.Linq;
using GD.App.View;
using GD.Core.Sim;
using GD.Core.View;
using GD.EditorTools;
using GD.Features.IceField.Editor;
using GD.Features.IceField.Sim;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace GD.Features.IceField.View.Tests
{
    /// <summary>The ice field's View on the real game: the model list is current, Sol draws no ice, a game in the Narrows draws every rock of its lane where the data puts it, tinted pale (blue above red), and a game
    /// built afresh in another system draws that system's ice (or none).</summary>
    public class IceFieldViewTests
    {
        [OneTimeSetUp]
        public void Bake() => Assert.IsEmpty(DataBake.Run(), "data/ has problems");

        [TearDown]
        public void Clean() => EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        /// <summary>The game started in <paramref name="system"/> (GameRoot.Restart's private carry-over: the Editor starts a game from its save only this way).</summary>
        public static GameRoot Game(string system, out IceFieldView view)
        {
            EditorSceneManager.OpenScene(ProjectSetup.BootScene);
            var root = Object.FindAnyObjectByType<GameRoot>();
            if (system != null)
                typeof(GameRoot).GetField("carried", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).SetValue(null, new SaveData { System = system });
            root.Show();
            root.Driver.Freeze();
            root.Driver.Step(2);
            Snapshot.DrawAll(root);
            view = Object.FindAnyObjectByType<IceFieldView>();
            view.Draw();
            return root;
        }

        [Test]
        public void TheModelListHasTheStones()
        {
            var set = AssetDatabase.LoadAssetAtPath<ModelSet>(IceSetup.Asset);
            Assert.NotNull(set, $"{IceSetup.Asset} is missing: run IceSetup");
            CollectionAssert.AreEqual(IceSetup.Wanted(), set.models.Select(e => e.id).ToArray(), "out of date: run IceSetup");
            foreach (var e in set.models) Assert.NotNull(e.model, e.id);
        }

        [Test]
        public void SolHasNoIce()
        {
            Game(null, out var view);
            Assert.AreEqual(0, view.Rocks);
        }

        [Test]
        public void TheNarrowsDrawsEveryRockOfItsLaneWhereTheDataPutsItAndPaleBlue()
        {
            var root = Game("narrows", out var view);
            var lane = IceFieldFeature.Of(root.Driver.Sim).Lanes.Single();
            Assert.AreEqual(lane.Rocks.Length, view.Rocks);
            var first = view.transform.GetChild(0);
            Assert.That(first.position.x, Is.EqualTo(lane.Rocks[0].At.X).Within(1e-3f));
            Assert.That(first.position.z, Is.EqualTo(lane.Rocks[0].At.Y).Within(1e-3f));
            var mat = first.GetComponentsInChildren<Renderer>().SelectMany(r => r.sharedMaterials).First(m => m && m.HasProperty("baseColorFactor"));
            var c = mat.GetColor("baseColorFactor");
            Assert.That(c.b, Is.GreaterThan(c.r), "pale blue-white, not a brown stone");
            Assert.That(c.b, Is.GreaterThan(0.3f));
        }

        [Test]
        public void ADrawnLaneIsNotDrawnAgainEveryFrame()
        {
            var root = Game("narrows", out var view);
            var made = view.transform.childCount;
            for (int i = 0; i < 3; i++) view.Draw();
            Assert.AreEqual(made, view.transform.childCount);
            Assert.AreEqual(made, view.Rocks);
        }
    }
}
