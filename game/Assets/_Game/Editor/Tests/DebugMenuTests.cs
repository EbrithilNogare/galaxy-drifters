using System.Collections.Generic;
using System.Linq;
using GD.Core.View;
using GD.DebugMenu;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace GD.EditorTools.Tests
{
    public class DebugMenuTests
    {
        static ModelCatalog Catalog => AssetDatabase.LoadAssetAtPath<ModelCatalog>(DebugMenuSetup.CatalogPath);
        static MaterialCatalog Materials => AssetDatabase.LoadAssetAtPath<MaterialCatalog>(MaterialSetup.CatalogPath);

        [Test]
        public void CatalogHoldsEveryModelOfTheFolderAndNothingElse()
        {
            Assert.NotNull(Catalog, "no catalog: run node tools/unity.js run GD.EditorTools.DebugMenuSetup.Run");
            var inFolder = DebugMenuSetup.Scan().Select(e => e.path).ToArray();
            var inCatalog = Catalog.entries.Select(e => e.path).ToArray();
            CollectionAssert.IsEmpty(inFolder.Except(inCatalog), "models missing in the catalog (run DebugMenuSetup.Run)");
            CollectionAssert.IsEmpty(inCatalog.Except(inFolder), "catalog names models that are gone (run DebugMenuSetup.Run)");
            Assert.AreEqual(inCatalog.Length, inCatalog.Distinct().Count(), "a model is listed twice");
        }

        [Test]
        public void EveryEntryHasAModelAHomeFolderAndAReadableName()
        {
            foreach (var e in Catalog.entries)
            {
                Assert.NotNull(e.model, $"{e.path} has no model");
                Assert.AreEqual($"{DebugMenuSetup.ModelsRoot}/{e.path}", AssetDatabase.GetAssetPath(e.model), "the model is not the file named by path");
                Assert.IsTrue(e.path.StartsWith(e.group + "/", System.StringComparison.Ordinal), $"{e.path} is not in the group {e.group}");
                Assert.IsNotEmpty(e.name);
                Assert.IsFalse(e.name.Contains("_"), $"{e.name} is a file name, not a readable name");
            }
            CollectionAssert.Contains(Catalog.entries.Select(e => e.name), "Max Fighter");
        }

        [Test]
        public void EveryShipAndEveryOtherModelFindsItsParts()
        {
            var parts = AssetDatabase.LoadAssetAtPath<GameObject>($"{DebugMenuSetup.ModelsRoot}/parts.glb");
            foreach (var e in Catalog.entries)
            {
                var body = Object.Instantiate(e.model);
                try
                {
                    var nodes = body.GetComponentsInChildren<Transform>(true).Count(t => t.name.StartsWith("part:", System.StringComparison.Ordinal) && t.name.Contains("#"));
                    Assert.AreEqual(nodes, ModelParts.Fill(body, e.Library(parts)), $"{e.path}: a part is missing in {(e.parts ? AssetDatabase.GetAssetPath(e.parts) : "parts.glb")}");
                    Assert.Greater(ModelParts.BoundsOf(body).size.magnitude, 0f, $"{e.path} draws nothing");
                }
                finally { Object.DestroyImmediate(body); }
            }
            var lab = Catalog.entries.First(x => x.path == "Lab/lab.glb");
            Assert.AreEqual($"{DebugMenuSetup.ModelsRoot}/Lab/lab_parts.glb", AssetDatabase.GetAssetPath(lab.parts), "the Lab room's stacks and liquids come from its own library");
            Assert.IsFalse(Catalog.entries.Any(x => x.path.EndsWith(DebugMenuSetup.PartsSuffix, System.StringComparison.Ordinal)), "a library is not a model to look at");
        }

        static int Drawn(Transform t) => t.GetComponentsInChildren<Renderer>(true).Count(r => r.enabled);
        static IEnumerable<Transform> Layers(GameObject body, string mark) => body.transform.Cast<Transform>().Where(t => t.name.Contains(mark));

        [Test]
        public void AShipDrawsItsOutsideOrItsInsideNeverBothAndTheDefaultIsOutside()
        {
            var parts = AssetDatabase.LoadAssetAtPath<GameObject>($"{DebugMenuSetup.ModelsRoot}/parts.glb");
            var ships = Catalog.entries.Where(e => e.group == "Ships").ToArray();
            Assert.GreaterOrEqual(ships.Length, 3, "the ships are missing in the catalog");
            foreach (var e in ships)
            {
                var body = Object.Instantiate(e.model);
                try
                {
                    ModelParts.Fill(body, parts);   // the default: the outside, no detail layer
                    var decks = Layers(body, "_floor_").ToArray();
                    var detail = Layers(body, "_detail").Single();
                    var hull = body.transform.Cast<Transform>().Single(t => !decks.Contains(t) && t != detail);
                    Assert.IsTrue(ModelParts.HasInside(body), $"{e.name} has no decks");
                    Assert.IsTrue(decks.All(d => d.GetComponentsInChildren<Renderer>(true).Length > 1), $"{e.name}: a deck has no furniture parts to hide");
                    Assert.IsTrue(hull.GetComponent<Renderer>().enabled, $"{e.name}: the default does not draw the hull");
                    Assert.AreEqual(0, decks.Sum(Drawn), $"{e.name}: a renderer under a floor node is drawn on the outside");
                    Assert.AreEqual(0, Drawn(detail), $"{e.name}: a plain outside (not the player's ship) draws the detail layer");

                    ModelParts.Show(body, Side.Outside, detail: true);
                    Assert.AreEqual(0, decks.Sum(Drawn), $"{e.name}: the player's outside draws a deck");
                    Assert.AreEqual(detail.GetComponentsInChildren<Renderer>(true).Length, Drawn(detail), $"{e.name}: the player's ship lacks its detail layer");

                    ModelParts.Show(body, Side.Inside);
                    Assert.IsFalse(hull.GetComponent<Renderer>().enabled, $"{e.name}: the inside draws the hull");
                    Assert.AreEqual(0, Drawn(detail), $"{e.name}: the inside draws the detail layer");
                    foreach (var d in decks) Assert.AreEqual(d.GetComponentsInChildren<Renderer>(true).Length, Drawn(d), $"{d.name} is not fully drawn inside");
                    Assert.Greater(hull.GetComponentsInChildren<Transform>().Length, 1, "the anchors must stay under the hull");

                    Assert.AreEqual(decks.Length, ModelParts.Decks(body), $"{e.name}: the decks are counted by their numbers");
                    for (var k = 0; k < decks.Length; k++)   // the Debug menu's Floor keys: one deck alone, nothing of the outside
                    {
                        ModelParts.ShowDeck(body, k);
                        Assert.AreEqual(0, Drawn(hull) + Drawn(detail), $"{e.name} floor {k + 1}: the outside is drawn");
                        foreach (var d in decks) Assert.AreEqual(ModelParts.DeckOf(d.name) == k ? d.GetComponentsInChildren<Renderer>(true).Length : 0, Drawn(d), $"{d.name} with floor {k + 1} shown");
                    }

                    ModelParts.Mount(body, parts, "engine_", "part:thruster");   // gear as the game mounts it on anchors: an interior never shows it
                    var gun = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    Object.DestroyImmediate(gun.GetComponent<Collider>());
                    var anchor = hull.GetComponentsInChildren<Transform>().FirstOrDefault(t => ModelParts.IsAnchor(t.name, "laser_")) ?? hull;
                    gun.transform.SetParent(anchor, false);   // a turret, as Combat puts one on a laser anchor
                    for (var k = -1; k < decks.Length; k++)
                    {
                        ModelParts.ShowInterior(body, k);
                        var outsideDrawn = body.transform.Cast<Transform>().Where(t => ModelParts.DeckOf(t.name) < 0).Sum(Drawn);
                        Assert.AreEqual(0, outsideDrawn, $"{e.name} interior {(k < 0 ? "all decks" : "floor " + (k + 1))}: a renderer outside the decks is drawn (a turret, a thruster, the hull)");
                        foreach (var d in decks) Assert.AreEqual(k < 0 || ModelParts.DeckOf(d.name) == k ? d.GetComponentsInChildren<Renderer>(true).Length : 0, Drawn(d), $"{d.name}, interior {k}");
                    }
                    Object.DestroyImmediate(gun);

                    ModelParts.Show(body, Side.Outside);   // back again: same as the default
                    Assert.AreEqual(0, decks.Sum(Drawn));
                    Assert.IsTrue(hull.GetComponent<Renderer>().enabled);
                }
                finally { Object.DestroyImmediate(body); }
            }
        }

        [Test]
        public void BoundsOfCountsOnlyWhatIsDrawn()
        {
            var parts = AssetDatabase.LoadAssetAtPath<GameObject>($"{DebugMenuSetup.ModelsRoot}/parts.glb");
            var body = Object.Instantiate(Catalog.entries.First(x => x.name == "Max Fighter").model);
            try
            {
                ModelParts.Fill(body, parts);
                ModelParts.Show(body, Side.Outside, detail: true);
                var outside = ModelParts.BoundsOf(body);
                foreach (var r in body.GetComponentsInChildren<Renderer>(true)) r.enabled = false;
                Assert.AreEqual(0f, ModelParts.BoundsOf(body).size.magnitude, "a hidden model still has a size");
                ModelParts.Show(body, Side.Inside);
                Assert.Less(ModelParts.BoundsOf(body).size.y, outside.size.y, "the decks alone are lower than the hull with its detail");
            }
            finally { Object.DestroyImmediate(body); }
        }

        [Test]
        public void AModelWithNoDecksAlwaysDrawsItsHull()
        {
            var parts = AssetDatabase.LoadAssetAtPath<GameObject>($"{DebugMenuSetup.ModelsRoot}/parts.glb");
            foreach (var e in Catalog.entries.Where(e => e.group != "Ships"))
            {
                var body = Object.Instantiate(e.model);
                try
                {
                    ModelParts.Fill(body, e.Library(parts));
                    var before = Drawn(body.transform);
                    Assert.IsFalse(ModelParts.HasInside(body), $"{e.path} has decks: it needs the inside rule too");
                    ModelParts.Show(body, Side.Inside, detail: true);
                    Assert.AreEqual(before, Drawn(body.transform), $"{e.path}: Show changed a model with no layers");
                }
                finally { Object.DestroyImmediate(body); }
            }
        }

        [Test]
        public void OfTheLabRoomOnlyTheHighestLevelOfEachMachineIsDrawn()
        {
            var room = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Art/Models/Lab/lab.glb"));
            try
            {
                ModelViewer.OneLevel(room.transform);
                foreach (var (machine, top) in new[] { ("lab_store", 5), ("lab_crafter", 5), ("lab_rack", 5), ("lab_desk", 5), ("lab_collector_helium", 10), ("lab_collector_xenon", 10) })
                    for (var l = 1; l <= top; l++) Assert.AreEqual(l == top, room.transform.Find($"{machine}/{machine}_{l}").gameObject.activeSelf, $"{machine} level {l}");
                Assert.IsTrue(room.transform.Find("lab_desk/lab_desk_5/lab_desk_5_0").gameObject.activeSelf, "the parts of a look stay");
            }
            finally { Object.DestroyImmediate(room); }
        }

        [Test]
        public void TheCatalogKnowsTheCellSizeInMetres()
        {
            Assert.AreEqual(DebugMenuSetup.ReadCellMeters().Value, Catalog.metersPerUnit, 1e-4f, "the catalog's metres per cell is not art.scale.cell (run DebugMenuSetup.Run)");
            var e = Catalog.entries.First(x => x.name == "Max Fighter");
            var body = Object.Instantiate(e.model);
            try
            {
                ModelParts.Fill(body, AssetDatabase.LoadAssetAtPath<GameObject>($"{DebugMenuSetup.ModelsRoot}/parts.glb"));
                var size = ModelParts.BoundsOf(body).size;
                Assert.AreEqual(100f, Mathf.Max(size.x, size.z) * Catalog.metersPerUnit, 2f, "the Max Fighter is about 100 m long");
            }
            finally { Object.DestroyImmediate(body); }
        }

        /// <summary>The viewer's buttons did not answer: its clear gesture surface was made after the art rect, so it sat on top and swallowed every press. It is the first child of the canvas now.</summary>
        [Test]
        public void TheViewersGestureSurfaceSitsBehindItsButtons()
        {
            var again = 0;
            var ui = new ViewerUi(Catalog, Materials, new ViewerUi.Hooks { Model = _ => { }, Material = _ => { }, Deck = _ => { }, Tab = _ => { }, Back = () => { }, Reset = () => again++, NextShip = () => { }, Spin = () => { } });
            var canvas = ui.Gestures.transform.parent;
            try
            {
                Assert.AreEqual(0, ui.Gestures.transform.GetSiblingIndex(), "the surface is behind everything");
                Assert.Greater(canvas.Find("Art").GetSiblingIndex(), ui.Gestures.transform.GetSiblingIndex(), "the buttons are in front of it");
                canvas.GetComponentsInChildren<UnityEngine.UI.Button>().First(b => b.name == "Button Reset view").onClick.Invoke();
                Assert.AreEqual(1, again, "Reset view is there and calls what it was given");
            }
            finally { Object.DestroyImmediate(canvas.gameObject); }
        }

        [Test]
        public void TheViewerSceneIsInTheBuildAfterBoot()
        {
            var paths = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToList();
            CollectionAssert.Contains(paths, DebugMenuSetup.ViewerScene);
            Assert.Less(paths.IndexOf(ProjectSetup.BootScene), paths.IndexOf(DebugMenuSetup.ViewerScene), "Boot must stay first");
        }

        [Test]
        public void TheViewerSceneHoldsTheViewerWithItsCatalogAndParts()
        {
            EditorSceneManager.OpenScene(DebugMenuSetup.ViewerScene);
            var viewer = Object.FindAnyObjectByType<ModelViewer>();
            Assert.NotNull(viewer, "no ModelViewer in the scene");
            var so = new SerializedObject(viewer);
            Assert.AreEqual(Catalog, so.FindProperty("catalog").objectReferenceValue);
            Assert.AreEqual(Materials, so.FindProperty("materials").objectReferenceValue, "the Materials page's catalog is not in the scene (run DebugMenuSetup.Run)");
            Assert.NotNull(so.FindProperty("parts").objectReferenceValue);
            Assert.AreEqual(DebugMenu.DebugMenu.ViewerScene, System.IO.Path.GetFileNameWithoutExtension(DebugMenuSetup.ViewerScene), "the Debug panel loads another name");
        }

        [Test]
        public void TheStarfieldIsOneMeshMadeOnceAndTheSameForTheSameSeed()
        {
            var a = Starfield.Create(null, 3, 500);
            var b = Starfield.Create(null, 3, 500);
            try
            {
                var ma = a.GetComponent<MeshFilter>().sharedMesh;
                var mb = b.GetComponent<MeshFilter>().sharedMesh;
                Assert.AreEqual((500 + 3 * (500 / Starfield.GlintEvery)) * 4, ma.vertexCount, "4 corners per quad: one for a star, three for a glint");
                Assert.AreEqual(1, ma.subMeshCount, "one draw call");
                Assert.AreEqual("GD/Starfield", a.GetComponent<MeshRenderer>().sharedMaterial.shader.name, "the shader is not found");
                Assert.AreEqual(ma.bounds, mb.bounds);
            }
            finally { Object.DestroyImmediate(a.gameObject); Object.DestroyImmediate(b.gameObject); }
        }
    }
}
