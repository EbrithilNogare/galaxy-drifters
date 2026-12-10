using System.Linq;
using GD.App.View;
using GD.Core.View;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace GD.EditorTools.Tests
{
    /// <summary>The player's ship model as GameRoot builds it (the Nano, a thruster on each engine slot) and every ship model's lab drawn
    /// once. Which way the nose points is flight's (Features/Flight/View/Tests).</summary>
    public class ShipModelTests
    {
        static GameObject PlayersShip(out GameRoot root)
        {
            EditorSceneManager.OpenScene(ProjectSetup.BootScene);
            root = Object.FindAnyObjectByType<GameRoot>();
            var body = Object.Instantiate(root.Ship);
            ModelParts.Fill(body, root.Parts);
            return body;
        }

        static Transform[] Anchors(GameObject body, string prefix) =>
            body.GetComponentsInChildren<Transform>(true).Where(t => ModelParts.IsAnchor(t.name, prefix)).ToArray();

        [Test]
        public void ThePlayersModelIsTheShipANewGameFlies()
        {
            Object.DestroyImmediate(PlayersShip(out var root));
            Assert.AreEqual(new GD.Core.Sim.SaveData().Flying, root.Ship.name, "ProjectSetup's ShipModel");
        }

        [Test]
        public void TheShipGetsAThrusterOnEachEngineSlot()
        {
            var body = PlayersShip(out var root);
            try
            {
                var engines = Anchors(body, "engine_").Length;
                Assert.Greater(engines, 0);
                Assert.AreEqual(engines, ModelParts.Mount(body, root.Parts, "engine_", "part:thruster"));
                Assert.IsTrue(Anchors(body, "engine_").All(a => a.GetComponentsInChildren<Renderer>().Any(r => r.enabled)), "the thrusters are drawn");
            }
            finally { Object.DestroyImmediate(body); }
        }

        /// <summary>A ship's file has a "lab" anchor (where the room is, its scale the size) and the lab part placed on it: the game draws
        /// the placed copy and puts nothing on the anchor, so the lab is drawn once.</summary>
        [Test]
        public void EveryShipDrawsItsLabOnce()
        {
            var parts = AssetDatabase.LoadAssetAtPath<GameObject>(DebugMenuSetup.ModelsRoot + "/parts.glb");
            var ships = AssetDatabase.FindAssets("glob:\"*.glb\"", new[] { DebugMenuSetup.ModelsRoot + "/Ships" }).Select(AssetDatabase.GUIDToAssetPath).ToArray();
            Assert.IsNotEmpty(ships);
            foreach (var path in ships)
            {
                var body = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path));
                try
                {
                    ModelParts.Fill(body, parts);
                    var nodes = body.GetComponentsInChildren<Transform>(true);
                    var anchors = nodes.Where(t => ModelParts.IsAnchor(t.name, "lab_")).ToArray();
                    var copies = nodes.Where(t => t.name.StartsWith("part:lab#")).ToArray();
                    Assert.AreEqual(anchors.Length, copies.Length, $"{path}: one placed lab per lab anchor");
                    foreach (var a in anchors)
                    {
                        Assert.AreEqual(0, a.childCount, $"{path}: nothing is put on {a.name}");
                        Assert.IsTrue(copies.Any(c => (c.position - a.position).sqrMagnitude < 1e-6f), $"{path}: the lab copy sits on {a.name}");
                    }
                }
                finally { Object.DestroyImmediate(body); }
            }
        }
    }
}
