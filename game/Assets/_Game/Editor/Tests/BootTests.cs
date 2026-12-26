using System.Linq;
using GD.App.View;
using GD.Core.Sim;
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
                var nodes = body.GetComponentsInChildren<Transform>(true).Count(t => t.name.StartsWith("part:", System.StringComparison.Ordinal) && t.name.Contains("#"));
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
        public void EveryModelMaterialHasItsBakedFinishAndTheGameDrawsTheFinishedOnes()
        {
            foreach (var guid in AssetDatabase.FindAssets("glob:\"*.glb\"", new[] { "Assets/_Game/Art/Models" }))
                foreach (var m in AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GUIDToAssetPath(guid)).OfType<Material>())
                    Assert.NotNull(WorldLook.Finished(m), $"{AssetDatabase.GUIDToAssetPath(guid)}: {m.name} has no finish: run node tools/unity.js run GD.EditorTools.ProjectSetup.Run");
            EditorSceneManager.OpenScene(ProjectSetup.BootScene);
            var root = Object.FindAnyObjectByType<GameRoot>();
            root.Show();
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))   // ships, stations, planets, rocks, the rim's stones
                foreach (var m in r.sharedMaterials)
                    Assert.IsNull(WorldLook.Finished(m), $"{r.name}: {m?.name} is still the imported material");
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }

        [Test]
        public void EverySolarPanelSaysWhereItsCellsLie()
        {
            var paint = LightTuning.Of(GameData.Load()).Paint;
            var seen = 0;
            foreach (var guid in AssetDatabase.FindAssets("glob:\"*.glb\"", new[] { "Assets/_Game/Art/Models" }))
                foreach (var r in AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid)).GetComponentsInChildren<MeshRenderer>(true))
                    foreach (var m in r.sharedMaterials)
                    {
                        var picture = m ? paint.PictureOf(m.name) : 0;
                        if (picture == 0 || paint.Pictures[picture - 1].Cells == 0) continue;
                        Assert.IsTrue(r.GetComponent<MeshFilter>().sharedMesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord0), $"{AssetDatabase.GUIDToAssetPath(guid)} {r.name}: no UVs, its cells would be one flat colour: run art/edges.py on it");
                        seen++;
                    }
            Assert.Greater(seen, 0, "models with solar cells");
        }

        [Test]
        public void EveryFinishedMaterialIsOnTheModelShaderOrTheSeeThroughOne()
        {
            var seen = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:Material", new[] { LookSetup.FinishesFolder }))
            {
                var m = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
                var seeThrough = m.shader.name == WorldLook.ClearShader;
                Assert.IsTrue(seeThrough || m.shader.name == WorldLook.ModelShader, $"{m.name}: shader {m.shader.name}");
                Assert.AreEqual(seeThrough, m.GetColor("baseColorFactor").a < 1f, $"{m.name}: see-through or not");
                if (!seeThrough) Assert.AreEqual((float)LightTuning.Of(GameData.Load()).Paint.Of(m.name), m.GetFloat("kind"), $"{m.name}: its kind is not the data's: run ProjectSetup");
                seen++;
            }
            Assert.Greater(seen, 100, "the finished materials");
        }

        [Test]
        public void TheGritAndTheScrapLieStillBelowThePlaneAndFillTheViewAtEveryZoom()
        {
            EditorSceneManager.OpenScene(ProjectSetup.BootScene);
            var cam = Object.FindAnyObjectByType<GameRoot>().Show();
            var all = Object.FindObjectsByType<Dust>(FindObjectsSortMode.None);
            Assert.AreEqual(2, all.Length, "two kinds: grit and debris (data/layers.json)");
            Assert.AreEqual(1, all.Count(d => d.Rocks));
            Assert.LessOrEqual(all.Sum(d => d.GetComponentsInChildren<MeshRenderer>().Length), 4, "draw calls");
            var view = cam.GetComponent<GameCamera>();
            var ceiling = -HeightTuning.Of(GameData.Load()).Dust;
            foreach (var d in all)
            {
                Assert.AreEqual(d.Rocks ? "GD/DustRock" : "GD/DustSpeck", d.GetComponentInChildren<MeshRenderer>().sharedMaterial.shader.name, "its shader is found in Resources");
                Assert.GreaterOrEqual(d.Field.From, ceiling, "below the station");
                var position = d.transform.position;
                foreach (var zoom in new[] { view.ZoomMin, 1f, view.ZoomMax })
                {
                    view.SetZoom(zoom);
                    d.Draw();
                    Assert.Greater(d.Count, 0, $"{d.name} at zoom {zoom}");
                    var meshes = d.GetComponentsInChildren<MeshFilter>();
                    var box = meshes[0].sharedMesh.bounds;
                    foreach (var m in meshes) box.Encapsulate(m.sharedMesh.bounds);
                    for (int k = 0; k < 4; k++)   // the mesh covers what the camera sees at both ends of the depth range, corner to corner
                        foreach (var depth in new[] { d.Field.From, d.Field.To })
                        {
                            var ray = cam.ViewportPointToRay(new Vector3(k % 2, k / 2, 0f));
                            var hit = ray.origin + ray.direction * ((-depth - ray.origin.y) / ray.direction.y);
                            Assert.IsTrue(box.min.x < hit.x && box.max.x > hit.x && box.min.z < hit.z && box.max.z > hit.z, $"{d.name} at zoom {zoom}: corner {k} ({hit.x:0}, {hit.z:0}) inside {box}");
                        }
                }
                Assert.AreEqual(position, d.transform.position, "the dust never moves: the camera does");
            }
            view.SetZoom(view.ZoomMax);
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
