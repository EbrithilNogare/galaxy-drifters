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
        public void EveryShipClassHasItsModelForThePlayer()
        {
            var set = AssetDatabase.LoadAssetAtPath<ModelSet>(ShipSetup.Asset);
            Assert.NotNull(set, $"{ShipSetup.Asset} is missing: run ProjectSetup");
            CollectionAssert.AreEqual(ShipSetup.Wanted(), set.models.Select(e => e.id).ToArray(), "out of date: run ProjectSetup");
            foreach (var e in set.models) Assert.NotNull(e.model, $"no .glb for ship class {e.id}");
            Assert.AreEqual(GameRoot.ShipModels, System.IO.Path.GetFileNameWithoutExtension(ShipSetup.Asset), "GameRoot loads it by this name");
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

        /// <summary>data/ships.json `length` is what pickups use as the distance to stop at: it must be the real length of the model (the longer flat side of the drawn ship, with its detail layer), within 5%.</summary>
        [Test]
        public void EveryShipsLengthInTheDataIsItsModelsLength()
        {
            var parts = AssetDatabase.LoadAssetAtPath<GameObject>(DebugMenuSetup.ModelsRoot + "/parts.glb");
            var data = GameData.Load();
            foreach (var ship in data.Get(GD.Core.Sim.Ships.Topic()))
            {
                var body = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(DebugMenuSetup.ModelsRoot + "/Ships/" + ship.Id + ".glb"));
                try
                {
                    ModelParts.Fill(body, parts);
                    ModelParts.Show(body, Side.Outside, detail: true);
                    var size = ModelParts.BoundsOf(body).size;
                    Assert.AreEqual(Mathf.Max(size.x, size.z), ship.Length, ship.Length * 0.05f, $"{ship.Id}: data/ships.json length is {ship.Length}");
                }
                finally { Object.DestroyImmediate(body); }
            }
        }

        /// <summary>A ship drawn only from outside (an NPC) holds no deck copies; one that may be asked for its inside (the player's) has them.</summary>
        [Test]
        public void AnOutsideOnlyShipHoldsNoDecks()
        {
            var parts = AssetDatabase.LoadAssetAtPath<GameObject>(DebugMenuSetup.ModelsRoot + "/parts.glb");
            var path = DebugMenuSetup.ModelsRoot + "/Ships/" + new GD.Core.Sim.SaveData().Flying + ".glb";
            var full = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path));
            var npc = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path));
            try
            {
                ModelParts.Fill(full, parts);
                ModelParts.Fill(npc, parts, decks: false);
                int Nodes(GameObject g) => g.GetComponentsInChildren<Transform>(true).Length;
                int Meshes(GameObject g) => g.GetComponentsInChildren<Renderer>(true).Length;
                Debug.Log($"DECKS {path}: with decks {Nodes(full)} transforms, {Meshes(full)} renderers; outside only {Nodes(npc)} transforms, {Meshes(npc)} renderers");
                Assert.IsTrue(ModelParts.HasInside(full));
                Assert.AreEqual(0, ModelParts.Decks(npc));
                Assert.IsFalse(npc.GetComponentsInChildren<Transform>(true).Any(t => ModelParts.DeckOf(t.name) >= 0), "no deck layer");
                Assert.Less(Nodes(npc), Nodes(full) / 2, "the deck furniture is the bulk of the transforms");
                Assert.Less(Meshes(npc), Meshes(full));
                Assert.Greater(Meshes(npc), 0, "the hull is still there");
                Assert.AreEqual(Anchors(full, "engine_").Length, Anchors(npc, "engine_").Length, "the anchors stay");
            }
            finally { Object.DestroyImmediate(full); Object.DestroyImmediate(npc); }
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
                    var copies = nodes.Where(t => t.name.StartsWith("part:lab#", System.StringComparison.Ordinal)).ToArray();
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
