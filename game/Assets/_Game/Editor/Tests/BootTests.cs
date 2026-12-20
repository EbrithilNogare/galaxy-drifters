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
        public void EveryModelMaterialHasItsBakedFinishAndTheGameDrawsTheFinishedOnes()
        {
            foreach (var guid in AssetDatabase.FindAssets("glob:\"*.glb\"", new[] { "Assets/_Game/Art/Models" }))
                foreach (var m in AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GUIDToAssetPath(guid)).OfType<Material>())
                    Assert.NotNull(WorldLook.Finished(m), $"{AssetDatabase.GUIDToAssetPath(guid)}: {m.name} has no finish: run node tools/unity.js run GD.EditorTools.ProjectSetup.Run");
            EditorSceneManager.OpenScene(ProjectSetup.BootScene);
            var root = Object.FindAnyObjectByType<GameRoot>();
            root.Show();
            foreach (var r in root.Bodies.Of(root.Driver.Sim.World.Ships.Has(1) ? 1 : 0).GetComponentsInChildren<Renderer>(true))
                foreach (var m in r.sharedMaterials)
                    Assert.IsNull(WorldLook.Finished(m), $"{r.name}: {m?.name} is still the imported material");
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }

        [Test]
        public void EveryFinishedMaterialIsOnTheModelShaderExceptTheSeeThroughOnes()
        {
            var seen = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:Material", new[] { LookSetup.FinishesFolder }))
            {
                var m = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
                var seeThrough = m.IsKeywordEnabled("_SURFACE_TYPE_TRANSPARENT");
                var family = LightTuning.Of(GameData.Load()).Of(m.name) is { Mat: { Length: > 0 } };   // a finish that names a family material (stations)
                Assert.AreEqual(!seeThrough && !family, m.shader.name == WorldLook.ModelShader, $"{m.name}: shader {m.shader.name}");
                if (!seeThrough && !family) Assert.AreEqual(LightTuning.Of(GameData.Load()).Ao.Power, m.GetFloat("aoPower"), $"{m.name}: shade power is not the data's: run ProjectSetup");
                seen++;
            }
            Assert.Greater(seen, 100, "the finished materials");
        }

        /// <summary>A finish with a "mat" (data/light.json: the stations) draws its materials with that family material in their own colour; every other opaque material keeps GD/Model.</summary>
        [Test]
        public void AFinishThatNamesAFamilyMaterialGetsItsShaderAndTheOthersKeepTheModelShader()
        {
            var look = LightTuning.Of(GameData.Load());
            var named = look.Finishes.Where(f => f.Mat.Length > 0).SelectMany(f => f.Materials).ToArray();
            Assert.Contains("station_dark", named, "data/light.json: the station materials name a family material");
            var plates = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialSetup.Folder}/station_plates.mat");
            Assert.NotNull(plates, "no station_plates family material: run DebugMenuSetup.Run");
            foreach (var name in new[] { "station_dark", "station_grey", "station_white" })
            {
                var m = AssetDatabase.LoadAssetAtPath<Material>($"{LookSetup.FinishesFolder}/{name}.mat");
                Assert.AreEqual("GD/Mat/Panel", m.shader.name, name);
                Assert.AreEqual(plates.GetFloat("_Scale"), m.GetFloat("_Scale"), name + " is not station_plates");
                Assert.Greater(m.GetColor("_Under").grayscale, m.GetColor("_Color").grayscale, name + ": the metal under the paint is lighter than the paint");
                Assert.AreNotEqual(plates.GetColor("_Color"), m.GetColor("_Color"), name + " keeps the model's own colour, not the family's");
            }
            Assert.AreEqual(WorldLook.ModelShader, AssetDatabase.LoadAssetAtPath<Material>($"{LookSetup.FinishesFolder}/hull_light.mat").shader.name);
            Assert.IsFalse(named.Contains("hull_light"));
        }

        [Test]
        public void TheStudioSkyIsAHalfFloatCubeAndTheEngineKeepsItsGain()
        {
            var look = LightTuning.Of(GameData.Load());
            var key = WorldLook.Apply(look);
            try
            {
                Assert.AreEqual(look.Reflect, RenderSettings.reflectionIntensity, 1e-4f, "Unity does not clamp the reflection intensity to 1");
                var cube = RenderSettings.customReflectionTexture as Cubemap;
                Assert.NotNull(cube, "the studio sky is the default reflection");
                Assert.AreEqual(TextureFormat.RGBAHalf, cube.format, "bright enough bands need a format that holds more than 1");
            }
            finally { Object.DestroyImmediate(key.gameObject); }
        }

        [Test]
        public void TheGritAndTheScrapLieStillAtTheirDepthsAndFillTheViewAtEveryZoom()
        {
            EditorSceneManager.OpenScene(ProjectSetup.BootScene);
            var cam = Object.FindAnyObjectByType<GameRoot>().Show();
            var all = Object.FindObjectsByType<Dust>(FindObjectsSortMode.None);
            Assert.AreEqual(new[] { 0.5f, 0.8f }, all.Where(d => !d.Rocks).Select(d => d.Parallax).OrderBy(p => p).ToArray(), "the layers of data/layers.json with perScreen and no kind are grit");
            Assert.AreEqual(new[] { 0.45f, 0.75f }, all.Where(d => d.Rocks).Select(d => d.Parallax).OrderBy(p => p).ToArray(), "the layers with kind debris are scrap");
            var view = cam.GetComponent<GameCamera>();
            foreach (var d in all)
            {
                Assert.AreEqual(d.Rocks ? "GD/DustRock" : "GD/DustSpeck", d.GetComponent<MeshRenderer>().sharedMaterial.shader.name, "its shader is found in Resources");
                Assert.AreEqual(GameCamera.Height * (1f / d.Parallax - 1f), d.Depth, 0.01f, "the depth that gives the layer's parallax at the start zoom");
                var position = d.transform.position;
                foreach (var zoom in new[] { view.ZoomMin, 1f, view.ZoomMax })
                {
                    view.SetZoom(zoom);
                    d.Draw();
                    Assert.Greater(d.Count, 0, $"{d.name} at zoom {zoom}");
                    var box = d.GetComponent<MeshFilter>().sharedMesh.bounds;
                    for (int k = 0; k < 4; k++)   // the mesh covers what the camera sees of the layer's plane, corner to corner
                    {
                        var ray = cam.ViewportPointToRay(new Vector3(k % 2, k / 2, 0f));
                        var hit = ray.origin + ray.direction * ((-d.Depth - ray.origin.y) / ray.direction.y);
                        Assert.IsTrue(box.min.x < hit.x - Dust.Chunk * 0.9f && box.max.x > hit.x + Dust.Chunk * 0.9f && box.min.z < hit.z - Dust.Chunk * 0.9f && box.max.z > hit.z + Dust.Chunk * 0.9f,
                            $"{d.name} at zoom {zoom}: corner {k} ({hit.x:0}, {hit.z:0}) inside {box} with a chunk to spare");
                    }
                    var per = d.Count / Dust.Footprint(d.Depth, zoom, cam.aspect);
                    Assert.Greater(per, d.Density * 0.6f, $"{d.name} at zoom {zoom}: about the data's density");
                }
                Assert.AreEqual(position, d.transform.position, "the layer never moves: the camera does");
            }
            view.SetZoom(1f);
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
