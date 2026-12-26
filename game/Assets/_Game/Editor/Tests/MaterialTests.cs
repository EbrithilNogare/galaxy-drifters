using System.Linq;
using GD.DebugMenu;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace GD.EditorTools.Tests
{
    /// <summary>The Materials page of the model viewer: the table, the catalog, the shader family's rules, and the stage (docs/design/06-art-style.md → Materials).</summary>
    public class MaterialTests
    {
        static MaterialCatalog Materials => AssetDatabase.LoadAssetAtPath<MaterialCatalog>(MaterialSetup.CatalogPath);

        [Test]
        public void TheMaterialCatalogIsTheTableAndEveryMaterialIsOfTheFamily()
        {
            Assert.NotNull(Materials, "no material catalog: run node tools/unity.js run GD.EditorTools.DebugMenuSetup.Run");
            CollectionAssert.AreEqual(MaterialSetup.Table.Select(d => d.Name), Materials.entries.Select(e => e.name), "the catalog is not the table (run DebugMenuSetup.Run)");
            Assert.GreaterOrEqual(Materials.entries.Length, 10, "the family has 10 to 40 materials");
            Assert.LessOrEqual(Materials.entries.Length, 40);
            foreach (var d in MaterialSetup.Table)
            {
                var m = AssetDatabase.LoadAssetAtPath<Material>(MaterialSetup.PathOf(d));
                Assert.NotNull(m, d.Id + " has no .mat");
                Assert.AreEqual(d.Shader, m.shader.name, d.Id);
                foreach (var kv in d.Props) Assert.IsTrue(m.HasProperty(kv.Key), $"{d.Id}: {d.Shader} has no {kv.Key}");
                Assert.IsNotEmpty(d.Note, d.Id + " has no note");
                Assert.LessOrEqual(d.Note.Length, 56, d.Id + ": the note must fit under the stage on a 1920 px screen");
            }
            CollectionAssert.AreEqual(Materials.entries.Select(e => e.name).Distinct(), Materials.entries.Select(e => e.name), "a name is listed twice");
        }

        /// <summary>The rules of the family (GDCommon.hlsl) that a check can see: it compiles for every graphics API the build has, it has no texture (nothing a browser or a phone could sample differently), and every shader is used.</summary>
        [Test]
        public void EveryMaterialShaderCompilesHasNoTextureAndIsUsed()
        {
            var shaders = AssetDatabase.FindAssets("t:Shader", new[] { MaterialSetup.ShaderFolder }).Select(g => AssetDatabase.LoadAssetAtPath<Shader>(AssetDatabase.GUIDToAssetPath(g))).ToArray();
            Assert.GreaterOrEqual(shaders.Length, 5);
            var used = MaterialSetup.Table.Select(d => d.Shader).ToHashSet();
            foreach (var s in shaders)
            {
                Assert.IsTrue(s.isSupported, s.name + " is not supported here");
                Assert.IsFalse(UnityEditor.ShaderUtil.ShaderHasError(s), s.name + ": " + string.Join("; ", UnityEditor.ShaderUtil.GetShaderMessages(s).Select(m => m.message + " (line " + m.line + ")")));
                for (var k = 0; k < s.GetPropertyCount(); k++)
                    Assert.AreNotEqual(UnityEngine.Rendering.ShaderPropertyType.Texture, s.GetPropertyType(k), $"{s.name} has a texture property {s.GetPropertyName(k)}: the family has none");
                Assert.IsTrue(used.Contains(s.name), s.name + " has no material in the table");
            }
        }

        /// <summary>The models, the materials and the wrecks stand side by side, so they have one light, GDPaint.hlsl: none of their shaders asks Unity for its sun, its ambient or its reflections.</summary>
        [Test]
        public void EverySolidShaderIsLitByThePaintedLightAlone()
        {
            var files = System.IO.Directory.GetFiles("Assets/_Game/Art/Shaders", "*", System.IO.SearchOption.AllDirectories).Where(f => f.EndsWith(".shader") || f.EndsWith(".hlsl"))
                .Append(AssetDatabase.GetAssetPath(Resources.Load<Shader>("WreckHull"))).ToArray();
            Assert.Greater(files.Length, 15);
            foreach (var file in files)
            {
                var text = System.IO.File.ReadAllText(file);
                foreach (var old in new[] { "GetMainLight(", "SampleSH", "GlossyEnvironmentReflection(", "LightingPhysicallyBased(" })
                    StringAssert.DoesNotContain(old, text, file);
            }
        }

        /// <summary>The edge marks (art/edges.py) come through the import: red is the baked shade, the other three channels are 0 along a sharp edge and 1 at the corner opposite.</summary>
        [Test]
        public void TheModelsKeepAllFourColourChannels()
        {
            foreach (var path in new[] { ModelSetups.Parts, AssetDatabase.GetAssetPath(ModelSetups.Load("nano")) })
            {
                var colours = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Mesh>().SelectMany(m => m.colors).ToArray();
                Assert.IsNotEmpty(colours, path + " has no vertex colours");
                for (var channel = 1; channel < 4; channel++)
                {
                    Assert.IsTrue(colours.Any(c => c[channel] < .01f), $"{path}: channel {channel} marks no edge");
                    Assert.IsTrue(colours.All(c => c[channel] < .01f || c[channel] > .99f), $"{path}: channel {channel} holds something else than marks");
                }
                Assert.IsTrue(colours.Any(c => c.r > .3f && c.r < .99f), path + ": red is not the baked shade");
            }
        }

        [Test]
        public void TheStageShapesFaceOutwardAndThePickFindsTheObjectUnderTheRay()
        {
            foreach (var mesh in new[] { StageShapes.Cube(2f), StageShapes.Sphere(1f, 12, 8), StageShapes.Torus(1f, 0.3f, 16, 8) })
            {
                var v = mesh.vertices; var n = mesh.normals; var t = mesh.triangles;
                Assert.AreEqual(v.Length, n.Length, mesh.name);
                Assert.Greater(t.Length, 0, mesh.name);
                for (var i = 0; i < t.Length; i += 3)
                    Assert.Greater(Vector3.Dot(Vector3.Cross(v[t[i + 1]] - v[t[i]], v[t[i + 2]] - v[t[i]]), n[t[i]] + n[t[i + 1]] + n[t[i + 2]]), 0f, mesh.name + ": a triangle faces inward");
            }
            var stage = new MaterialStage(null);
            try
            {
                stage.AddShapes();
                Assert.AreEqual(3, stage.Items.Count);
                var sphere = stage.Items.Single(i => i.Name == "Sphere");
                Assert.AreSame(sphere, stage.Pick(new Ray(sphere.Pivot.position + Vector3.up * 20f, Vector3.down)), "a ray down onto the sphere");
                Assert.IsNull(stage.Pick(new Ray(new Vector3(0f, 20f, 40f), Vector3.down)), "a ray beside everything");
                var m = Materials.entries[0].material;
                stage.SetMaterial(m);
                foreach (var i in stage.Items) Assert.AreSame(m, i.Renderers[0].sharedMaterial);
                var cam = new GameObject("cam").transform;
                stage.Turn(sphere, new Vector2(30, 0), cam, 0.4f);
                Assert.AreNotEqual(Quaternion.identity, sphere.Spin, "the object under the press turned");
                Assert.AreEqual(Quaternion.identity, stage.Items.Single(i => i.Name == "Cube").Spin, "and no other");
                stage.Reset();
                Assert.AreEqual(Quaternion.identity, sphere.Spin);
                Object.DestroyImmediate(cam.gameObject);
            }
            finally { Object.DestroyImmediate(stage.Root.gameObject); }
        }

        /// <summary>The baked materials carry the picture data/light.json names for them: the data changed without LookSetup.Materials run again shows here.</summary>
        [Test]
        public void EveryFinishedMaterialCarriesThePictureOfTheData()
        {
            var paint = GD.Core.Sim.LightTuning.Of(GD.Data.DataSet.Load(DataBake.Files(), GD.App.Sim.FeatureList.Topics())).Paint;
            var carried = 0;
            foreach (var m in AssetDatabase.FindAssets("t:Material", new[] { LookSetup.FinishesFolder }).Select(g => AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(g))))
            {
                if (!m.HasProperty("picture")) continue;
                Assert.AreEqual(paint.PictureOf(m.name), (int)m.GetFloat("picture"), $"{m.name}: run GD.EditorTools.LookSetup.Materials");
                if (m.GetFloat("picture") > 0f) carried++;
            }
            Assert.AreEqual(paint.Pictures.Sum(p => p.Materials.Length), carried, "every material the data names is a finished one");
        }
    }
}
