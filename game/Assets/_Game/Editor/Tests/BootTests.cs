using System.Linq;
using GD.App.View;
using GD.Core.View;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace GD.EditorTools.Tests
{
    public class BootTests
    {
        /// <summary>GameRoot.Show() loads the baked data (git-ignored), which batch mode may not have written yet.</summary>
        [OneTimeSetUp]
        public void Bake() => Assert.IsEmpty(DataBake.Run(), "data/ has problems");

        [Test]
        public void BootComesFirstInTheBuild() =>
            Assert.AreEqual(ProjectSetup.BootScene, EditorBuildSettings.scenes.First().path);

        [Test]
        public void TheShipGetsEveryPart()
        {
            EditorSceneManager.OpenScene(ProjectSetup.BootScene);
            var root = Object.FindAnyObjectByType<GameRoot>();
            Assert.NotNull(root.Ship, "GameRoot has no ship");
            var body = Object.Instantiate(root.Ship);
            try
            {
                var nodes = body.GetComponentsInChildren<Transform>(true).Count(t => t.name.StartsWith("part:") && t.name.Contains("#"));
                Assert.Greater(nodes, 0, "the ship places no parts");
                Assert.AreEqual(nodes, ModelParts.Fill(body, root.Parts), "some parts are missing in parts.glb");
            }
            finally { Object.DestroyImmediate(body); }
        }

        [Test]
        public void TheShipIsASimEntityDrawnAtItsBody()
        {
            EditorSceneManager.OpenScene(ProjectSetup.BootScene);
            var root = Object.FindAnyObjectByType<GameRoot>();
            root.Show();
            var world = root.Driver.Sim.World;
            Assert.AreEqual(world.Bodies.Count, root.Bodies.Count, "every entity with a body is drawn, and nothing else is (whatever features are on)");
            Assert.IsTrue(world.Alive(1) && world.Bodies.Has(1), "the ship is entity 1 with a body");
            Assert.AreEqual(Vector3.zero, root.Bodies.Of(1).position, "the player starts at the origin");
            root.Driver.Step(3);
            Assert.AreEqual(3, root.Driver.Sim.Tick);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }

        [Test]
        public void TheGameCameraLooksAbout24DegreesFromStraightDownNorthUp()
        {
            var view = GameCamera.Create();
            try
            {
                var tilt = Vector3.Angle(view.transform.forward, Vector3.down);
                Assert.That(tilt, Is.InRange(23f, 25f), "tilt from straight down");
                Assert.Greater(view.transform.up.z, 0.9f, "north (+z, the Sim's +y) is up the screen");
                var cam = view.Camera;
                cam.targetTexture = new RenderTexture(160, 90, 0); // a screen size even in batch mode
                Assert.IsTrue(view.ToPlane(new Vector2(cam.pixelWidth / 2f, cam.pixelHeight / 2f), out var mid));
                Assert.That(mid.Length, Is.LessThan(0.01f), "the middle of the screen is the point it looks at");
                Assert.IsTrue(view.ToPlane(new Vector2(cam.pixelWidth / 2f, cam.pixelHeight), out var top));
                Assert.Greater(top.Y, 1f, "the top of the screen is north");
                Assert.NotNull(view.GetComponentInChildren<Starfield>(), "the starfield is behind the game");
            }
            finally { Object.DestroyImmediate(view.gameObject); }
        }

        [Test]
        public void TheNearMotesDriftAtTheirLayersParallax()
        {
            EditorSceneManager.OpenScene(ProjectSetup.BootScene);
            Object.FindAnyObjectByType<GameRoot>().Show();
            var motes = Object.FindAnyObjectByType<Motes>();
            Assert.NotNull(motes, "a layer of data/layers.json with perScreen is drawn as motes");
            Assert.AreEqual(0.7f, motes.Parallax, 1e-6f, "data/layers.json → motes");
            Assert.Greater(motes.Count, 0);
            Assert.AreEqual("GD/Motes", motes.GetComponent<MeshRenderer>().sharedMaterial.shader.name, "Resources/Motes.shader found");
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }

        [Test]
        public void TheDataBakeWritesEveryTopicOfDataIntoTheBundle()
        {
            Assert.IsEmpty(DataBake.Run(), "data/ has problems");
            var baked = AssetDatabase.LoadAssetAtPath<TextAsset>(DataBake.Output);
            Assert.NotNull(baked, $"{DataBake.Output} was not imported");
            Assert.AreEqual(DataBake.Files(), GD.Data.Bundle.Read(baked.text));
        }
    }
}
