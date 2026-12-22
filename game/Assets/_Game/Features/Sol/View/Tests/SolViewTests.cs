using System.Linq;
using GD.App.View;
using GD.Core.Sim;
using GD.Core.View;
using GD.EditorTools;
using GD.Features.Sol.Sim;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace GD.Features.Sol.View.Tests
{
    /// <summary>Sol's View on the real models and the real data: the model list is current, the station is its true size, the game builds with the
    /// feature and without it, the pilots are drawn and turn to their headings, the background drifts at its layer's parallax.</summary>
    public class SolViewTests
    {
        [OneTimeSetUp]
        public void Bake() => Assert.IsEmpty(DataBake.Run(), "data/ has problems");

        [TearDown]
        public void Clean() => EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        static StarSystem Sol() => SolFeature.Home(GameData.Load());

        static GameRoot Game()
        {
            EditorSceneManager.OpenScene(ProjectSetup.BootScene);
            var root = Object.FindAnyObjectByType<GameRoot>();
            root.Show();
            return root;
        }

        /// <summary>data/pilotflight.json near is "about two screens" (docs/design/03-universe-zones.md → A living system): two widths of a 16:9 screen at the camera's furthest zoom (data/camera.json zoomMax), give or take a half.</summary>
        [Test]
        public void TheCastsNearRadiusIsAboutTwoScreensAtTheFurthestZoom()
        {
            var data = GameData.Load();
            var zoom = CameraTuning.Of(data).ZoomMax;
            var distance = Mathf.Sqrt(GameCamera.Height * GameCamera.Height + GameCamera.Back * GameCamera.Back) * zoom;
            var screen = 2f * distance * Mathf.Tan(GameCamera.Fov * Mathf.Deg2Rad / 2f) * 16f / 9f;   // cells across the plane at the screen's middle
            var near = data.Get(PilotTuning.Topic()).First(e => e.Id == PilotTuning.Default).Near;
            Assert.That(near / screen, Is.InRange(1.5f, 2.5f), $"near {near} cells, a screen is {screen:0} cells wide");
        }

        [Test]
        public void TheModelListHasEveryModelTheDataNames()
        {
            var models = AssetDatabase.LoadAssetAtPath<SolModels>(SolSetup.Asset);
            Assert.NotNull(models, $"{SolSetup.Asset} is missing: run ProjectSetup");
            Assert.NotNull(models.parts, "parts.glb");
            var wanted = SolSetup.Wanted();
            CollectionAssert.AreEqual(wanted, models.models.Select(e => e.id).ToArray(), "out of date: run ProjectSetup");
            foreach (var id in wanted) Assert.NotNull(models.Find(id), $"no model {id}.glb under Art/Models");
        }

        [Test]
        public void TheStationIsDrawnAsWideAsTheDataSays()
        {
            var root = Game();
            var station = Sol().Stations[0];
            root.Driver.Freeze();
            root.Driver.Step(1);
            Object.FindAnyObjectByType<SolView>().Draw();
            var stations = root.Driver.Sim.World.Find<Station>();
            var id = Enumerable.Range(1, root.Driver.Sim.World.NextId - 1).First(i => stations.Has(i));
            var drawn = root.Bodies.Of(id);
            var size = ModelParts.BoundsOf(drawn.gameObject).size;
            Assert.That(Mathf.Max(size.x, size.z), Is.EqualTo(station.Cells).Within(station.Cells * 0.03f), "data/systems.json: cells across (150 before 2026-12-12, 105 now)");
            Assert.AreEqual(HeightTuning.Of(GameData.Load()).Station, drawn.position.y, 1e-4f, "at its own height");
        }

        [Test]
        public void TheGameBuildsWithSolStationPilotsAndBackground()
        {
            var root = Game();
            var sol = Sol();
            var view = Object.FindAnyObjectByType<SolView>();
            Assert.NotNull(view, "SolView started");
            Assert.AreEqual(1, root.Bodies.Count, "before the first tick only the player exists");
            root.Driver.Freeze();
            root.Driver.Step(1);   // Sol makes its station and pilots in the first tick
            view.Draw();
            var first = System.Array.FindAll(sol.Cast, c => c.Kind != CastKind.Traffic && sol.HomeNamed(c.HomeId).Holds(sol.Start)).Length;
            Assert.AreEqual(1 + sol.Stations.Length + first, root.Bodies.Count, "the player, the station and every ship of the first tick are drawn (the rest of the cast comes in the second)");
            Assert.AreEqual(sol.Backdrop.Length, view.Backdrops);
            Assert.NotNull(root.Bodies.Of(2), "entity 2 is the station");
            Assert.AreEqual(sol.Stations[0].At.X, root.Bodies.Of(2).position.x, 1e-3f);
            Assert.AreEqual(sol.Stations[0].At.Y, root.Bodies.Of(2).position.z, 1e-3f);
            Assert.AreEqual(sol.Start.X, root.Bodies.Of(1).position.x, 1e-3f, "the player starts at the start point");
            Assert.NotNull(GameObject.Find("sun")?.GetComponentInChildren<MeshRenderer>(), "the sun is drawn");
            Assert.That(GameObject.Find("sun").GetComponentInChildren<MeshRenderer>().sharedMaterial.shader.name, Does.Contain("Sun"), "drawn by the sun shader (its look of data/sun.json)");
        }

        [Test]
        public void TheGameBuildsWithoutSolToo()
        {
            // A Sim made without Sol's systems (what the lists give once its lines are deleted) and a View that is asked to draw Sol anyway: nothing is drawn, nothing fails.
            var driver = new GameObject("Driver").AddComponent<TickDriver>();
            var sim = new Simulation(1, new GD.Core.Sim.Motion());
            var player = sim.World.Create();
            sim.World.Bodies.Set(player, Body.At(Vec2.Zero));
            driver.Run(sim);
            var camera = GameCamera.Create();
            var bodies = BodyViews.Create(driver);
            var view = SolView.Start(new ViewContext(driver, camera, bodies, GameData.Load(), player));
            driver.Step(5);
            Assert.AreEqual(0, bodies.Count, "no station and no pilots in this Sim, so none drawn");
            Assert.NotNull(view);
            Assert.IsNull(sim.World.Find<Pilot>());
        }

        [Test]
        public void EveryPilotIsDrawnAndItsNosePointsWhereItsHeadingSays()
        {
            var root = Game();
            var sim = root.Driver.Sim;
            root.Driver.Freeze();
            root.Driver.Step(90);
            Object.FindAnyObjectByType<SolView>().Draw();
            var pilots = sim.World.Find<Pilot>();
            int seen = 0, flying = 0;
            for (int id = 1; id < sim.World.NextId; id++)
            {
                if (!pilots.Has(id) || !sim.World.Bodies.Has(id)) continue;   // a traffic ship docked at the station has no body
                flying++;
                var model = root.Bodies.Of(id);
                Assert.NotNull(model, $"pilot {id} is drawn");
                Assert.AreEqual(Crew.ModelOf(GameData.Load(), pilots.Get(id).Class, pilots.Get(id).Kind), model.name, $"pilot {id} flies its crew model (data/crews.json)");
                if (Crew.Of(GameData.Load(), pilots.Get(id).Class, pilots.Get(id).Kind)?.Paint == null) StringAssert.StartsWith("crew_", model.name, "humans of another company fly the Crew family (the Wakeful, who wear a paint, fly their class's own model)");
                seen++;
            }
            Assert.AreEqual(flying, seen);
            Assert.GreaterOrEqual(seen, Sol().Cast.Length - Sol().TrafficCount, "every pilot and crew of the cast (far ones too: the camera culls them) and the traffic in space");
            root.Driver.Step(1);
            Object.FindAnyObjectByType<SolView>().Draw();
            for (int id = 1; id < sim.World.NextId; id++)
            {
                if (!pilots.Has(id) || !sim.World.Bodies.Has(id) || !root.Bodies.Of(id)) continue;
                Assert.Less(Quaternion.Angle(SimSpace.Facing(pilots.Get(id).Heading), root.Bodies.Of(id).rotation), 1f, $"pilot {id}");
            }
            int tagged = 0;
            for (int id = 1; id < sim.World.NextId; id++)
            {
                var label = Object.FindAnyObjectByType<SolView>().Tags.LabelOf(id);
                if (label == null || !label.Active) continue;
                tagged++;
                Assert.AreEqual(RenderMode.WorldSpace, label.Transform.GetComponent<Canvas>().renderMode, $"the label of {id} is a canvas in the 3D scene, not on the GUI's screen");
            }
            Assert.Greater(tagged, 0, "a friendly pilot has a label");
        }

        [Test]
        public void ASimOfAnotherSystemSwappedInChangesTheBackgroundAndTheNameWithoutAnewView()
        {
            var root = Game();
            var view = Object.FindAnyObjectByType<SolView>();
            view.Draw();
            Assert.AreEqual("Sol", view.Slots.PlaceName, "the system the game boots in");
            var before = view.Backdrops;
            root.Driver.Run(GD.App.Sim.NewGame.In("narrows", 1, GameData.Load(), out _));   // what a scenario with start.system does
            view.Draw();
            Assert.AreEqual("The Narrows", view.Slots.PlaceName, "the name of the system the Sim lays out");
            Assert.AreEqual(StarSystem.Find(GameData.Load(), "narrows").Backdrop.Length, view.Backdrops, "its own planets and sun");
            Assert.AreNotEqual(before, view.Backdrops);
        }

        static Color32? Main(Transform model) => model.GetComponentsInChildren<Renderer>().SelectMany(r => r.sharedMaterials).Where(m => m.name == ShipPaint.Main).Select(m => (Color32?)m.GetColor("baseColorFactor")).FirstOrDefault();

        [Test]
        public void TheLoneWakefulRaiderFliesItsClassModelInRedAndTheFriendlyMiliAndTheMiningCrewLookAsBefore()
        {
            var root = Game();
            var sim = root.Driver.Sim;
            root.Driver.Freeze();
            root.Driver.Step(90);
            Object.FindAnyObjectByType<SolView>().Draw();
            var red = GD.Data.Json.Parse(DataBake.Files()["paints"]).Items.First(p => p["id"].AsString() == "red");   // Sol knows no paints feature: the colour is read from the data
            ColorUtility.TryParseHtmlString(red["color"].AsString(), out var wakeful);
            Transform raider = null, friend = null;
            for (int id = 1; id < sim.World.NextId; id++)
            {
                if (!sim.World.Npcs.Has(id) || !root.Bodies.Of(id) || sim.World.Npcs.Get(id).Class != "mili") continue;
                if (sim.World.Npcs.Get(id).Friendly) friend = root.Bodies.Of(id); else raider = root.Bodies.Of(id);
            }
            Assert.NotNull(raider, "the lone raider near Mars is drawn");
            Assert.NotNull(friend, "a friendly Mili pilot is drawn");
            Assert.AreEqual("mili", raider.name, "the raider flies its own class model, not the hauler");
            Assert.AreEqual("crew_hauler", friend.name);
            Assert.AreEqual((Color32?)(Color32)wakeful, Main(raider), "in the Wakeful paint (data/paints.json red)");
            Assert.AreNotEqual((Color32?)(Color32)wakeful, Main(friend), "a friendly pilot is not painted");
        }

        [Test]
        public void TheBackgroundDriftsAtItsLayersParallaxOnly()
        {
            Game();
            var data = GameData.Load();
            var layer = SpaceLayer.Find(data, "planets");
            var entry = System.Array.Find(Sol().Backdrop, b => b.Id == "sun");
            var parallax = new SkyPlace(entry.At, entry.Depth, entry.Size, layer.Parallax).Pushed(layer.Push, layer.Nearest, CameraTuning.Of(data).ZoomMax, HeightTuning.Of(data).Player).Parallax;
            var sun = GameObject.Find("sun").transform;
            var camera = Object.FindAnyObjectByType<GameCamera>();
            camera.LookAt(Vector3.zero);
            Object.FindAnyObjectByType<SolView>().Draw();
            var home = sun.position;
            camera.LookAt(new Vector3(200f, 0f, 100f));
            Object.FindAnyObjectByType<SolView>().Draw();
            var moved = sun.position - home;
            Assert.AreEqual((1f - parallax) * 200f, moved.x, 1e-2f, "it follows the camera except for its parallax share");
            Assert.AreEqual((1f - parallax) * 100f, moved.z, 1e-2f);
            Assert.Less(sun.position.y, -20f, "far below the play plane");
        }
    }
}
