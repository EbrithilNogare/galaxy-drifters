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
    /// <summary>The ice field's View on the real game: the model list is current, Sol draws no ice, a game in the Narrows draws only the arcs of its ring that the camera sees, their rocks where the data puts them,
    /// tinted pale (blue above red), and switches them off again when the camera leaves.</summary>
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

        /// <summary>The camera looks at the ring's rock 0 (due east of the star) or away from the ring, and the ice is drawn.</summary>
        static IceRing Look(GameRoot root, IceFieldView view, bool atTheRing)
        {
            var ring = IceFieldFeature.Of(root.Driver.Sim).Rings.Single();
            Object.FindAnyObjectByType<GameCamera>().LookAt(SimSpace.ToWorld(atTheRing ? ring.Rocks[0].At : ring.Middle));
            view.Draw();
            return ring;
        }

        [Test]
        public void TheNarrowsDrawsTheArcsOfItsRingThatTheCameraSeesWhereTheDataPutsThemAndPaleBlue()
        {
            var root = Game("narrows", out var view);
            var ring = Look(root, view, true);
            Assert.That(view.Arcs, Is.GreaterThan(20), "the ring is cut into arcs");
            Assert.That(view.ArcsShown, Is.InRange(1, view.Arcs / 4), "only those near the camera are drawn");
            Assert.That(view.Rocks, Is.InRange(1, ring.Count / 4));
            var first = view.transform.GetChild(0).GetChild(0);   // the first arc holds rock 0
            Assert.That(first.position.x, Is.EqualTo(ring.Rocks[0].At.X).Within(1e-3f));
            Assert.That(first.position.z, Is.EqualTo(ring.Rocks[0].At.Y).Within(1e-3f));
            var mat = first.GetComponentsInChildren<Renderer>().SelectMany(r => r.sharedMaterials).First(m => m && m.HasProperty("baseColorFactor"));
            var c = mat.GetColor("baseColorFactor");
            Assert.That(c.b, Is.GreaterThan(c.r), "pale blue-white, not a brown stone");
            Assert.That(c.b, Is.GreaterThan(0.3f));
        }

        [Test]
        public void ADrawnArcIsKeptAndSwitchedOffWhileTheCameraIsAway()
        {
            var root = Game("narrows", out var view);
            Look(root, view, true);
            int made = view.transform.childCount, shown = view.ArcsShown;
            for (int i = 0; i < 3; i++) view.Draw();
            Assert.AreEqual(made, view.transform.childCount, "not made again every frame");
            Look(root, view, false);
            Assert.AreEqual(0, view.ArcsShown, "at the star the ring is far out of the picture");
            Look(root, view, true);
            Assert.AreEqual(shown, view.ArcsShown);
            Assert.AreEqual(made, view.transform.childCount, "the same stones again");
        }
    }
}
