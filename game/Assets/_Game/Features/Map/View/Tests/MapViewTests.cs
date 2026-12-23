using System.Linq;
using GD.App.View;
using GD.Core.Sim;
using GD.Core.View;
using GD.EditorTools;
using GD.Features.Hud.View;
using GD.Features.Map.Sim;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GD.Features.Map.View.Tests
{
    /// <summary>The Map screen on the real game (decisions 2026-12-15): it opens on the system you are in as one flat circle, a tap on it sends the move command to that point of the system (the rim when outside), the course shows,
    /// two icon keys with names change the level by a zoom a second tap ends, the universe holds every system on a canvas that only drags and whose stars are a dot matrix, a press on a star opens its plate, a galaxy with
    /// no charts shows no names, no line runs between galaxies and on a phone every key is a finger high.</summary>
    public partial class MapViewTests
    {
        [OneTimeSetUp]
        public void Bake() => Assert.IsEmpty(DataBake.Run(), "data/ has problems");

        [TearDown]
        public void Clean() => EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        static HudView Game()
        {
            EditorSceneManager.OpenScene(ProjectSetup.BootScene);
            var root = Object.FindAnyObjectByType<GameRoot>();
            root.Show();
            root.Driver.Freeze();
            root.Driver.Step(2);
            foreach (var sol in Object.FindObjectsByType<GD.Features.Sol.View.SolView>(FindObjectsSortMode.None)) sol.Draw();
            var hud = Object.FindAnyObjectByType<HudView>();
            hud.Draw();
            return hud;
        }

        static Simulation Sim() => Object.FindAnyObjectByType<GameRoot>().Driver.Sim;

        static MapScreen Open(HudView hud)
        {
            hud.Open(MapView.Screen);
            return hud.FrameRoot.GetComponentInChildren<MapScreen>();
        }

        static string[] Words(MapScreen screen) => screen.GetComponentsInChildren<GD.UI.UiText>(true).Select(t => t.Text).ToArray();

        /// <summary>The point of the move command the last tick ran for the player, or null.</summary>
        static Vec2? Sent(Simulation sim)
        {
            Vec2? point = null;
            foreach (var c in sim.Commands) if (c.Type == Commands.MoveTo && c.Entity == 1) point = c.Point;
            return point;
        }

        [Test]
        public void TheScreenOpensOnTheSystemAndTwoIconKeysZoomBetweenTheLevels()
        {
            var screen = Open(Game());
            Assert.IsNotNull(screen, "the Map key opens the star map, not the HUD's 'not built yet'");
            Assert.AreEqual(MapState.System, screen.Level, "decisions 2026-12-15: the map opens on the system");
            Assert.IsNull(Key(screen, "Galaxy"), "two levels, two keys");
            foreach (var level in new[] { "System", "Universe" })
            {
                var key = screen.GetComponentsInChildren<Button>(true).First(b => b.name == "Button " + level);
                Assert.IsTrue(key.GetComponentsInChildren<Image>(true).Any(i => i.name == "Icon " + level), level + ": an icon, no words");
                Assert.IsTrue(screen.ShowKeyName(level));
                CollectionAssert.Contains(Words(screen), level.ToUpperInvariant(), "its name, as a hover or a long press shows it");
            }
            screen.Show(MapState.Universe);
            Assert.AreEqual(MapState.Universe, screen.Level);
            Assert.IsTrue(screen.Zooming, "it zooms, it does not jump");
            screen.Tick(.3f);
            Assert.IsTrue(screen.Zooming);
            screen.Tick(.3f);
            Assert.IsFalse(screen.Zooming, "data/maptuning.json zoomSeconds 0.5");
            foreach (var id in new[] { "sol", "shallows", "greyfield", "breakers", "lastlight", "sieve", "drain", "fence", "narrows" }) Assert.IsTrue(OnStage(screen, id), id + ": out of Sol the whole Milky Way is in sight");
            screen.Show(MapState.System);
            var skip = screen.GetComponentsInChildren<Image>(true).First(i => i.name == "Skip");
            ExecuteEvents.Execute(skip.gameObject, new PointerEventData(null), ExecuteEvents.pointerClickHandler);
            Assert.IsFalse(screen.Zooming, "a second tap ends the zoom");
            Assert.AreEqual(MapState.System, screen.Level);
        }

        [Test]
        public void ATapOnTheSystemSendsTheMoveToThatPointAndOutsideToTheRim()
        {
            var hud = Game();
            var screen = Open(hud);
            screen.Pose(1f, "System");
            var sim = Sim();
            var (middle, radius, k) = screen.Circle;
            Assert.AreEqual(975f, radius / k, .01f, "the whole system's 975 cells fill the circle");
            void Tap(Vector2 stage, Vec2 expected, string what)
            {
                screen.TapAt(stage);
                sim.Step();
                var sent = Sent(sim);
                Assert.IsTrue(sent.HasValue, what + ": a move command");
                Assert.AreEqual(expected.X, sent.Value.X, .05f, what + " x");
                Assert.AreEqual(expected.Y, sent.Value.Y, .05f, what + " y");
                var course = hud.Slots.Course(sim, 1);
                Assert.IsTrue(course.HasValue, what + ": the ship flies there");
                Assert.AreEqual(expected.X, course.Value.X, .05f, what + ": Flight keeps that point");
            }
            Tap(middle, new Vec2(-221, 21), "the middle is the star");
            Tap(middle + new Vector2(radius, 0), new Vec2(754, 21), "the east rim");
            Tap(middle + new Vector2(0, -radius / 2f), new Vec2(-221, 21 + 487.5f), "half way north (up the screen)");
            Tap(middle + new Vector2(-2 * radius, 0), new Vec2(-221 - 975, 21), "outside the circle: clamped to the rim");
            Tap(middle + new Vector2(radius, radius), new Vec2(-221 + 689.46f, 21 - 689.46f), "outside to the south-east: the rim that way");
            screen.Tick(.2f);
            Assert.IsTrue(screen.GetComponentsInChildren<Image>(true).Any(i => i.name == "Target" && i.gameObject.activeSelf), "the course's end is marked");
            Assert.AreEqual(MapState.System, screen.Level, "the map stays open on the system while the ship flies");
        }

        [Test]
        public void InADarkSystemTheChartAndTheCornerShowOnlyWhatYouSee()
        {
            var hud = Game();
            var sim = Sim();
            var here = sim.World.Bodies.Get(1).Pos;
            int near = -1, far = -1;
            for (var id = 2; id < sim.World.NextId; id++)
            {
                if (!sim.World.Npcs.Has(id) || !sim.World.Bodies.Has(id) || sim.World.Npcs.Get(id).Silent) continue;
                sim.World.Bodies.Get(id) = Body.At(here + new Vec2(near < 0 ? 20f : 120f, 0f));   // one close by, the others inside the corner's range but in the dark
                if (near < 0) near = id; else far = id;
            }
            Assert.Greater(far, 0);
            hud.Draw();
            Assert.Greater(hud.ShipsOnMap, 1, "in the light the corner shows them all");
            sim.World.Conditions.Set(1, new Conditions { Speed = 1f, Sensors = 1f, Forgets = 1f, View = 600f, Clear = 120f });
            hud.Draw();
            Assert.AreEqual(1, hud.ShipsOnMap, "the one in sight");
            var you = hud.Root.GetComponentsInChildren<Image>().First(i => i.name == "You").rectTransform;
            var around = (RectTransform)you.parent;
            Assert.AreEqual(0f, (you.anchoredPosition - new Vector2(around.sizeDelta.x / 2f, -around.sizeDelta.y / 2f)).magnitude, .01f, "you are in the middle of the corner");
            hud.Slots.RocksHidden = null;   // as with the Ore scanner
            var screen = Open(hud);
            screen.Pose(1f, "System");
            var rocks = 0;
            var eye = Object.FindAnyObjectByType<GameCamera>();
            for (var id = 1; id < sim.World.NextId; id++) if (sim.World.Pickups.Has(id) && sim.World.Bodies.Has(id) && sim.World.Pickups.Get(id).Taken == 0 && (sim.World.Bodies.Get(id).Pos - here).Length <= eye.Cells(600f)) rocks++;
            Assert.AreEqual(2, screen.ShipsHere, "you and the one in sight");
            Assert.AreEqual(rocks, screen.RocksHere);
            Assert.AreEqual(eye.Cells(1920f) * 600f / 1920f, eye.Cells(600f), .01f);
        }

        [Test]
        public void TheSystemChartShowsEveryShipAndRockAndNoFactsCard()
        {
            var hud = Game();
            var screen = Open(hud);
            screen.Pose(1f, "System");
            Assert.AreEqual(0, screen.RocksHere, "the user, 2026-12-23: no rocks before the Ore scanner is learned");
            Assert.IsTrue(string.Join(" ", Words(screen)).ToUpperInvariant().Contains("ORE SCANNER"), "the Map says what shows them");
            hud.Slots.RocksHidden = (_, _) => null;   // learned
            screen.Pose(1f, "System");
            Assert.IsFalse(string.Join(" ", Words(screen)).ToUpperInvariant().Contains("ORE SCANNER"));
            var sim = Sim();
            int ships = 0, rocks = 0;
            for (var id = 1; id < sim.World.NextId; id++)
            {
                if (!sim.World.Bodies.Has(id)) continue;
                if (sim.World.Pickups.Has(id) && sim.World.Pickups.Get(id).Taken == 0) rocks++;
                else if (sim.World.Npcs.Has(id) || sim.World.Ships.Has(id)) ships++;
            }
            Assert.AreEqual(ships, screen.ShipsHere, "every ship in the system's space, yours too");
            Assert.Greater(screen.ShipsHere, 6, "the station's pilots and the traffic");
            Assert.AreEqual(rocks, screen.RocksHere, "every rock of the field");
            var words = string.Join(" ", Words(screen));
            Assert.That(words, Does.Contain("SATURN").And.Contain("EARTH STATION").And.Contain("THE BELT"));
            Assert.That(words, Does.Not.Contain("ORE HERE").And.Not.Contain("SHIPS IN THE SYSTEM").And.Not.Contain("AROUND YOU"), "no system info: it goes on the galaxy map's label");
            Assert.IsNull(screen.GetComponentInChildren<GD.UI.UiPan>(), "not draggable");
        }

        [Test]
        public void TheStationIsASmallMarkAndEarthKeepsItsName()
        {
            var hud = Game();
            foreach (var (w, h, big) in new[] { (1920, 1080, false), (2340, 1080, true) })
            {
                hud.DrawThrough(Object.FindAnyObjectByType<Camera>(), w, h, big);   // a desktop and a phone: a tiny window crowds the names out
                var screen = Open(hud);
                screen.Pose(1f, "System");
                var marks = screen.GetComponentsInChildren<Image>(true).Where(i => i.name == "Station").ToArray();
                Assert.AreEqual(1, marks.Length, "one station in Sol");
                var size = marks[0].rectTransform.rect.size;
                Assert.LessOrEqual(Mathf.Max(size.x, size.y), 14f, "a mark, not the 105-cell disc that hid the inner planets");
                Assert.GreaterOrEqual(Mathf.Min(size.x, size.y), 10f);
                var words = Words(screen);
                CollectionAssert.Contains(words, "EARTH", (big ? "phone" : "desktop") + ": the station's planet is named too");
                CollectionAssert.Contains(words, "EARTH STATION");
            }
        }

        [Test]
        public void AMapClosedInTheMiddleOfAZoomOpensAgainOnTheLevelItWasGoingTo()
        {
            var hud = Game();
            var screen = Open(hud);
            Assert.AreEqual(MapState.System, screen.Level);
            screen.Show(MapState.Universe);
            screen.Tick(.2f);
            Assert.IsTrue(screen.Zooming, "half way");
            hud.Close();
            var again = Open(hud);
            Assert.AreEqual(MapState.Universe, again.Level, "it opens where the zoom was going");
            Assert.IsFalse(again.Zooming);
            var layers = again.GetComponentsInChildren<RectTransform>(true);
            Assert.IsFalse(layers.Any(t => t.name == "Leaving" || t.name == "Skip"), "nothing of the zoom is left");
            var level = layers.Single(t => t.name == "Universe");
            Assert.AreEqual(Vector3.one, level.localScale);
            Assert.AreEqual(Vector2.zero, level.anchoredPosition);
            Assert.AreEqual(1f, level.GetComponent<CanvasGroup>().alpha);
            again.Show(MapState.System);
            again.Tick(1f);
            Assert.AreEqual((MapState.System, false), (again.Level, again.Zooming), "and the keys still zoom");
        }

        [Test]
        public void OnAPhoneEveryKeyOfTheScreenIsAtLeastThePhoneTapHeightHigh()
        {
            var hud = Game();
            var min = hud.Slots.TapMin;
            hud.DrawThrough(Object.FindAnyObjectByType<Camera>(), 2340, 1080, true);
            foreach (var tab in new[] { "System", "Universe", "Universe-narrows", "Universe-sol", "Universe-breakers", "Universe-ember" })
            {
                var screen = Open(hud);
                screen.Pose(5f, tab);
                foreach (var b in screen.GetComponentsInChildren<Button>(true))
                {
                    var r = ((RectTransform)b.transform).rect;
                    Assert.GreaterOrEqual(Mathf.Min(r.height, b.name.StartsWith("Button ", System.StringComparison.Ordinal) && r.width < r.height * 1.5f ? r.width : r.height), min, tab + ": " + b.name);
                }
            }
        }

        /// <summary>The user, 2026-12-23: the Universe zooms with the wheel and two fingers, round the point under them; the words keep their size.</summary>
        [Test]
        public void TheWheelZoomsTheUniverseRoundThePointerAndTheWordsKeepTheirSize()
        {
            var hud = Game();
            var cam = Object.FindAnyObjectByType<Camera>();
            hud.DrawThrough(cam, 1920, 1080, false);
            var screen = Open(hud);
            screen.Pose(1f, "Universe");
            Vector2 Pointer(string star)   // the star's place in the canvas's window, as a pixel of the screen
            {
                var p = screen.StarAt(star);
                var window = screen.GetComponentInChildren<GD.UI.UiPan>().Window;
                return RectTransformUtility.WorldToScreenPoint(window.GetComponentInParent<Canvas>().worldCamera, window.TransformPoint(new Vector3(p.x + window.rect.xMin, window.rect.yMax - p.y, 0)));
            }
            float Letters() => screen.GetComponentsInChildren<GD.UI.UiText>(true).First(t => t.name == "Name sol").Size;
            var size = Letters();
            var before = screen.StarAt("sol");
            var far = Vector2.Distance(screen.StarAt("sol"), screen.StarAt("narrows"));
            screen.ZoomBy(Pointer("sol"), 1.5f);
            Assert.AreEqual(1.5f, screen.UniverseZoom, .01f);
            Assert.AreEqual(0f, Vector2.Distance(before, screen.StarAt("sol")), 2f, "the star under the pointer stays there");
            Assert.AreEqual(far * 1.5f, Vector2.Distance(screen.StarAt("sol"), screen.StarAt("narrows")), 2f);
            Assert.AreEqual(size, Letters());
            screen.ZoomBy(Pointer("sol"), 100f);
            Assert.AreEqual(2.5f, screen.UniverseZoom, .01f, "no nearer than this");
            screen.ZoomBy(Pointer("sol"), .001f);
            Assert.AreEqual(.4f, screen.UniverseZoom, .01f, "and no farther");
            var names = screen.GetComponentsInChildren<GD.UI.UiText>(true).Where(t => t.name.StartsWith("Name ", System.StringComparison.Ordinal)).Select(t => t.name).ToArray();
            CollectionAssert.AreEqual(new[] { "Name sol" }, names, "far out only your own star says its name");
            screen.GetComponentsInChildren<Transform>(true).First(t => t.name == "Hit narrows").GetComponent<UnityEngine.EventSystems.IPointerClickHandler>().OnPointerClick(new UnityEngine.EventSystems.PointerEventData(null));
            Assert.GreaterOrEqual(screen.SystemPicked, 0, "a press on a star still picks it");
            Assert.AreEqual(.4f, screen.UniverseZoom, .01f, "and keeps the zoom");
        }
    }
}
