using System.Linq;
using GD.App.View;
using GD.Core.View;
using GD.EditorTools;
using GD.Features.Hud.View;
using GD.Features.Map.Sim;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace GD.Features.Map.View.Tests
{
    /// <summary>The Map screen on the real game: it opens from the HUD on the player's own galaxy with the system they are in ringed, the zoom rail goes between the four galaxies, one galaxy and the system, a press on a star opens
    /// its card, the Jump key on it cannot be pressed and says why, a galaxy with no charts shows no names, and on a phone every key is a finger high.</summary>
    public class MapViewTests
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

        static MapScreen Open(HudView hud)
        {
            hud.Open(MapView.Screen);
            return hud.FrameRoot.GetComponentInChildren<MapScreen>();
        }

        static string[] Words(MapScreen screen) => screen.GetComponentsInChildren<GD.UI.UiText>(true).Select(t => t.Text).ToArray();

        [Test]
        public void TheScreenOpensOnTheGalaxyYouAreInAndTheRailChangesTheLevel()
        {
            var screen = Open(Game());
            Assert.IsNotNull(screen, "the Map key opens the star map, not the HUD's 'not built yet'");
            Assert.AreEqual(MapState.Galaxy, screen.Level);
            Assert.AreEqual(0, screen.GalaxyShown, "the Milky Way, where Sol is");
            screen.Show(MapState.Universe);
            Assert.AreEqual(MapState.Universe, screen.Level);
            screen.Show(MapState.System);
            Assert.AreEqual(MapState.System, screen.Level);
        }

        [Test]
        public void TheSystemLevelCountsTheShipsShowsOnlyTheOreThatIsThereAndTurnsWhenDragged()
        {
            var hud = Game();
            var screen = Open(hud);
            screen.Pose(1f, "System");
            var sim = Object.FindAnyObjectByType<GameRoot>().Driver.Sim;
            var ships = 0;
            for (var id = 1; id < sim.World.NextId; id++) if (sim.World.Bodies.Has(id) && (sim.World.Npcs.Has(id) || sim.World.Ships.Has(id))) ships++;
            Assert.AreEqual(ships, screen.ShipsHere, "every ship in the system's space, yours too");
            Assert.Greater(screen.ShipsHere, 6, "the station's pilots and the traffic");
            CollectionAssert.Contains(Words(screen), ships + " SHIPS IN THE SYSTEM");
            CollectionAssert.Contains(Words(screen), "IRON", "the ore of the field round the station (Mining tells the map)");
            CollectionAssert.DoesNotContain(Words(screen), "COBALT", "the chart's other ore cannot be mined anywhere here yet: not shown");
            var icons = screen.GetComponentsInChildren<Image>(true).Where(i => i.name == "Icon Ore").ToArray();
            Assert.GreaterOrEqual(icons.Length, 2, "an ore icon in the list and one beside Earth's field");
            var earth = screen.GetComponentsInChildren<GD.UI.UiText>(true).First(t => t.Text == "SATURN").transform.position;
            screen.Pose(1f, "System-spin90");
            var turned = screen.GetComponentsInChildren<GD.UI.UiText>(true).First(t => t.Text == "SATURN").transform.position;
            Assert.Greater(Vector3.Distance(earth, turned), 5f, "a quarter turn moves Saturn along its orbit");
        }

        [Test]
        public void PoseShowsALevelAndTheCardOfASystemOrAGalaxy()
        {
            var screen = Open(Game());
            screen.Pose(5f, "Galaxy-narrows");
            Assert.AreEqual((MapState.Galaxy, true), (screen.Level, screen.SystemPicked >= 0));
            screen.Pose(5f, "Universe-ember");
            Assert.AreEqual((MapState.Universe, 1), (screen.Level, screen.GalaxyPicked));
            screen.Pose(5f, "Galaxy");
            Assert.AreEqual(-1, screen.SystemPicked, "a level on its own has no card open");
        }

        [Test]
        public void TheJumpKeyOfACardCannotBePressedAndTheCardSaysWhy()
        {
            var screen = Open(Game());
            screen.Pose(5f, "Galaxy-narrows");
            var jump = screen.GetComponentsInChildren<Button>(true).First(b => b.name.EndsWith("Jump"));
            Assert.IsFalse(jump.interactable, "travel is not built: no fake jump");
            Assert.That(string.Join(" ", Words(screen)).ToUpperInvariant(), Does.Contain("JUMP DRIVE NOT FITTED"));
        }

        [Test]
        public void ASystemOfAGalaxyWithNoChartsShowsNoName()
        {
            var screen = Open(Game());
            screen.Pose(5f, "Galaxy-ember");
            var words = string.Join(" ", Words(screen)).ToUpperInvariant();
            Assert.That(words, Does.Contain("NO CHARTS"));
            Assert.That(words, Does.Not.Contain("THE KILNS"), "the names of a galaxy nobody charted are not on the map");
        }

        [Test]
        public void TheGalaxiesKeepTheirPlacesOnTheUniverseCanvasAtEverySizeAndTheCanvasDrags()
        {
            var hud = Game();
            Vector2[] Places(int w, int h, bool big)
            {
                hud.DrawThrough(Object.FindAnyObjectByType<Camera>(), w, h, big);
                var screen = Open(hud);
                screen.Pose(5f, "Universe");
                var pan = screen.GetComponentInChildren<GD.UI.UiPan>();
                Assert.IsNotNull(pan, "the Universe level lies on a canvas that drags");
                return pan.Canvas.GetComponentsInChildren<RectTransform>(true).Where(t => t.name == "Hit").Select(t => t.anchoredPosition).ToArray();
            }
            var desk = Places(1920, 1080, false);
            var wide = Places(3840, 2160, false);
            Assert.AreEqual(4, desk.Length, "a press on each galaxy");
            CollectionAssert.AreEqual(desk, wide, "nothing is laid out again for another screen");
            var view = Open(hud).GetComponentInChildren<GD.UI.UiPan>();
            var before = view.Offset;
            view.Show(before + new Vector2(-40, -30), 1f);
            Assert.AreEqual(before + new Vector2(-40, -30), view.Offset, "the canvas moves under the window");
        }

        [Test]
        public void OnAPhoneEveryKeyOfTheScreenIsAtLeastThePhoneTapHeightHigh()
        {
            var hud = Game();
            var min = hud.Slots.TapMin;
            hud.DrawThrough(Object.FindAnyObjectByType<Camera>(), 2340, 1080, true);
            foreach (var tab in new[] { "Universe", "Galaxy-narrows", "Galaxy-sol", "System", "Universe-ember" })
            {
                var screen = Open(hud);
                screen.Pose(5f, tab);
                foreach (var b in screen.GetComponentsInChildren<Button>(true)) Assert.GreaterOrEqual(((RectTransform)b.transform).rect.height, min, tab + ": " + b.name);
            }
        }
    }
}
