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
                Assert.IsTrue(e.path.StartsWith(e.group + "/"), $"{e.path} is not in the group {e.group}");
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
                    var nodes = body.GetComponentsInChildren<Transform>(true).Count(t => t.name.StartsWith("part:") && t.name.Contains("#"));
                    Assert.AreEqual(nodes, ModelParts.Fill(body, parts), $"{e.path}: a part is missing in parts.glb");
                    Assert.Greater(ModelParts.BoundsOf(body).size.magnitude, 0f, $"{e.path} draws nothing");
                }
                finally { Object.DestroyImmediate(body); }
            }
        }

        [Test]
        public void TheViewerShowsMetresNotCells()
        {
            Assert.AreEqual(DebugMenuSetup.ReadCellMeters().Value, Catalog.metersPerUnit, 1e-4f, "the catalog's metres per cell is not art.scale.cell (run DebugMenuSetup.Run)");
            var e = Catalog.entries.First(x => x.name == "Max Fighter");
            var body = Object.Instantiate(e.model);
            try
            {
                ModelParts.Fill(body, AssetDatabase.LoadAssetAtPath<GameObject>($"{DebugMenuSetup.ModelsRoot}/parts.glb"));
                var size = ModelParts.BoundsOf(body).size;
                Assert.AreEqual(100f, Mathf.Max(size.x, size.z) * Catalog.metersPerUnit, 2f, "the Max Fighter is about 100 m long");
                StringAssert.Contains(" m", ModelViewer.SizeText(size, Catalog.metersPerUnit));
            }
            finally { Object.DestroyImmediate(body); }
            Assert.AreEqual("1.1 km x 30 m x 5.5 m", ModelViewer.SizeText(new Vector3(550f, 15f, 2.75f), 2f)); // any scale: the formatting, not the cell size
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
                Assert.AreEqual(2000, ma.vertexCount, "4 corners per star");
                Assert.AreEqual(1, ma.subMeshCount, "one draw call");
                Assert.AreEqual("GD/Starfield", a.GetComponent<MeshRenderer>().sharedMaterial.shader.name, "the shader is not found");
                Assert.AreEqual(ma.bounds, mb.bounds);
            }
            finally { Object.DestroyImmediate(a.gameObject); Object.DestroyImmediate(b.gameObject); }
        }
    }
}
