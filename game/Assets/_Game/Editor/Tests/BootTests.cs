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

        /// <summary>A press lands on the plane of the thing it points at (data/heights.json): the ship drawn 6 cells up is where the pointer is when the press is asked on that plane, and the flat plane would be off by the height.</summary>
        [Test]
        public void APressOnAThingDrawnHighLandsOnItsOwnPlane()
        {
            var cam = GameCamera.Create();
            try
            {
                var at = new Vector3(10f, 6f, 5f);
                var screen = (Vector2)cam.Camera.WorldToScreenPoint(at);
                Assert.IsTrue(cam.ToPlane(screen, out var onItsPlane, 6f));
                Assert.AreEqual(10f, onItsPlane.X, 1e-2f); Assert.AreEqual(5f, onItsPlane.Y, 1e-2f);
                Assert.IsTrue(cam.ToPlane(screen, out var flat));
                Assert.Greater((flat - onItsPlane).Length, 1f, "the flat plane is a few cells away from where a high ship is");
                cam.LookAt(new Vector3(3f, 6f, 2f));
                Assert.AreEqual(0f, cam.Focus.y, "the camera looks at the play plane whatever height its ship is drawn at");
            }
            finally { Object.DestroyImmediate(cam.gameObject); }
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
            var at = root.Bodies.Of(1).position;
            Assert.AreEqual(Vector3.zero, new Vector3(at.x, 0f, at.z), "the player starts at the origin");
            Assert.AreEqual(GD.Core.Sim.HeightTuning.Of(GD.App.View.GameData.Load()).Player, at.y, 1e-4f, "drawn at its own height (data/heights.json)");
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
        public void TheGritAndTheDebrisDriftAtTheirLayersParallax()
        {
            EditorSceneManager.OpenScene(ProjectSetup.BootScene);
            Object.FindAnyObjectByType<GameRoot>().Show();
            var motes = Object.FindObjectsByType<Motes>(FindObjectsSortMode.None).Select(m => m.Parallax).OrderBy(p => p).ToArray();
            Assert.AreEqual(new[] { 0.5f, 0.8f }, motes, "the layers of data/layers.json with perScreen and no kind are drawn as grit");
            var debris = Object.FindObjectsByType<Debris>(FindObjectsSortMode.None).Select(d => d.Parallax).OrderBy(p => p).ToArray();
            Assert.AreEqual(new[] { 0.45f, 0.75f }, debris, "the layers with kind debris are drawn as scrap");
            foreach (var m in Object.FindObjectsByType<Motes>(FindObjectsSortMode.None))
            {
                Assert.Greater(m.Count, 0);
                Assert.AreEqual("GD/Motes", m.GetComponent<MeshRenderer>().sharedMaterial.shader.name, "Resources/Motes.shader found");
            }
            foreach (var d in Object.FindObjectsByType<Debris>(FindObjectsSortMode.None))
            {
                Assert.Greater(d.Count, 0);
                Assert.AreEqual("GD/Debris", d.GetComponent<MeshRenderer>().sharedMaterial.shader.name, "Resources/Debris.shader found");
            }
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }

        [Test]
        public void ThePlayersShipHasAFireOnEveryEngine()
        {
            EditorSceneManager.OpenScene(ProjectSetup.BootScene);
            Object.FindAnyObjectByType<GameRoot>().Show();
            var fire = Object.FindAnyObjectByType<Exhaust>();
            Assert.NotNull(fire, "GameRoot fits the exhaust to the player's ship");
            var anchors = fire.GetComponentsInChildren<Transform>(true).Count(t => ModelParts.IsAnchor(t.name, "engine_"));
            Assert.Greater(anchors, 0, "the ship has engine anchors");
            Assert.AreEqual(anchors, fire.FlameCount, "one flame for each engine anchor");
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
