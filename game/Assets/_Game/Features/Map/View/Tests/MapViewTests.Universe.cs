using System.Linq;
using GD.App.View;
using GD.Core.View;
using GD.Features.Map.Sim;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GD.Features.Map.View.Tests
{
    /// <summary>The Universe on the real game (decisions 2026-12-22): one canvas of every system that drags, zooms and cannot be lost, a press on a star opens its plate, a galaxy with no charts shows no names, no line runs between galaxies.</summary>
    public partial class MapViewTests
    {
        static void Press(MapScreen screen, string system)
        {
            var hit = screen.GetComponentsInChildren<Image>(true).Single(i => i.name == "Hit " + system);
            ExecuteEvents.Execute(hit.gameObject, new PointerEventData(null), ExecuteEvents.pointerClickHandler);
        }

        /// <summary>The stage inside its frame, from its top-left corner.</summary>
        static Vector2 Stage(MapScreen screen) => ((RectTransform)screen.transform).sizeDelta - new Vector2(2f, 2f);

        static bool OnStage(MapScreen screen, string system)
        {
            var at = screen.StarAt(system);
            var stage = Stage(screen);
            return at.x >= 0f && at.x <= stage.x && at.y >= 0f && at.y <= stage.y;
        }

        [Test]
        public void TheUniverseStarsAreADotMatrixNotABakedPicture()
        {
            var screen = Open(Game());
            screen.Pose(5f, "Universe");
            Assert.Greater(screen.StarDots, 800, "four galaxies' dots");
            Assert.IsFalse(screen.GetComponentsInChildren<RawImage>(true).Any(), "no baked dust picture");
        }

        [Test]
        public void PoseShowsALevelAndThePlateOfASystemOrFramesAGalaxy()
        {
            var screen = Open(Game());
            screen.Pose(5f, "Universe-narrows");
            Assert.AreEqual((MapState.Universe, true), (screen.Level, screen.SystemPicked >= 0));
            screen.Pose(5f, "Universe-ember");
            Assert.AreEqual((MapState.Universe, -1), (screen.Level, screen.SystemPicked));
            foreach (var id in new[] { "swallow", "kilns", "kett", "senn" }) Assert.IsTrue(OnStage(screen, id), id + ": the galaxy asked for is framed");
            screen.Pose(5f, "Universe");
            foreach (var id in new[] { "sol", "shallows", "greyfield", "breakers", "lastlight", "sieve", "drain", "fence", "narrows" }) Assert.IsTrue(OnStage(screen, id), id + ": a level on its own shows all of your galaxy, no plate");
            Assert.AreEqual(-1, screen.SystemPicked);
        }

        [Test]
        public void ASystemOfAGalaxyWithNoChartsShowsNoName()
        {
            var screen = Open(Game());
            screen.Pose(5f, "Universe-ember");
            var words = string.Join(" ", Words(screen)).ToUpperInvariant();
            Assert.That(words, Does.Contain("NO CHARTS").And.Contain("EMBER REACH").And.Contain("THE NARROWS"), "one canvas: the charted galaxy's names are on it too");
            Assert.That(words, Does.Not.Contain("THE KILNS"), "the names of a galaxy nobody charted are not on the map");
        }

        [Test]
        public void APressedStarOnTheUniverseOpensItsPlateWhichMovesWithTheCanvas()
        {
            var hud = Game();
            hud.DrawThrough(Object.FindAnyObjectByType<Camera>(), 1920, 1080, false);
            var screen = Open(hud);
            screen.Pose(5f, "Universe");
            Press(screen, "narrows");
            Assert.AreEqual("narrows", new MapPlan(GameData.Load()).Systems[screen.SystemPicked].Id);
            var plate = screen.GetComponentsInChildren<RectTransform>(true).Single(r => r.name == "Plate of narrows");
            var pan = screen.GetComponentInChildren<GD.UI.UiPan>();
            var from = plate.position;
            var star = screen.StarAt("narrows");
            pan.Show(pan.Offset + new Vector2(-30, -20), 1f);
            Assert.Less((screen.StarAt("narrows") - star - new Vector2(-30, -20)).magnitude, .01f);
            var moved = plate.parent.InverseTransformVector(plate.position - from);
            Assert.Less(((Vector2)moved - new Vector2(-30, 20)).magnitude, .1f, "the plate stays beside its star");
        }

        [Test]
        public void OnAPhoneAPressedStarIsNeverLeftUnderThePlate()
        {
            var hud = Game();
            hud.DrawThrough(Object.FindAnyObjectByType<Camera>(), 667, 375, true);
            var screen = Open(hud);
            screen.Pose(5f, "Universe");
            foreach (var id in new[] { "sol", "fence", "shallows" })
            {
                Press(screen, id);
                var plate = screen.GetComponentsInChildren<RectTransform>(true).Single(r => r.name == "Plate of " + id);
                Assert.Less(screen.StarAt(id).x, plate.anchoredPosition.x, id + ": left of the plate's column");
                Assert.IsTrue(OnStage(screen, id), id);
            }
        }

        [Test]
        public void EverySystemIsOnOneCanvasThatDragsAndCannotBeLost()
        {
            var hud = Game();
            Vector2[] Places(int w, int h, bool big)
            {
                hud.DrawThrough(Object.FindAnyObjectByType<Camera>(), w, h, big);
                var screen = Open(hud);
                screen.Pose(5f, "Universe");
                var pan = screen.GetComponentInChildren<GD.UI.UiPan>();
                Assert.IsNotNull(pan, "the universe lies on a canvas that drags");
                return pan.Canvas.GetComponentsInChildren<RectTransform>(true).Where(t => t.name.StartsWith("Star ", System.StringComparison.Ordinal)).Select(t => t.anchoredPosition).ToArray();
            }
            var desk = Places(1920, 1080, false);
            var wide = Places(3840, 2160, false);
            Assert.AreEqual(31, desk.Length, "each system of the four galaxies");
            Assert.AreEqual(31, Open(hud, "Universe").GetComponentsInChildren<Image>(true).Count(i => i.name.StartsWith("Hit ", System.StringComparison.Ordinal) && !i.name.StartsWith("Hit flag", System.StringComparison.Ordinal)), "and a press on each");
            CollectionAssert.AreEqual(desk, wide, "nothing is laid out again for another screen");
            var map = Open(hud);
            map.Pose(5f, "Universe");
            var view = map.GetComponentInChildren<GD.UI.UiPan>();
            var before = view.Offset;
            view.Show(before + new Vector2(-40, -30), 1f);
            Assert.AreEqual(before + new Vector2(-40, -30), view.Offset, "the canvas moves under the window");
            var ids = new MapPlan(GameData.Load()).Systems.Select(x => x.Id).ToArray();
            foreach (var far in new[] { new Vector2(1, 1), new Vector2(-1, 1), new Vector2(1, -1), new Vector2(-1, -1) })
            {
                view.Show(far * 100000f, 1f);
                Assert.IsTrue(ids.Any(id => OnStage(map, id)), "dragged as far as it goes toward " + far + " a system is still on the stage");
            }
        }

        [Test]
        public void NoLineRunsFromOneGalaxyToAnother()
        {
            var hud = Game();
            OrdersOn(hud);
            var screen = Open(hud);
            var plan = new MapPlan(GameData.Load());
            foreach (var tab in new[] { "Universe", "Universe-fence", "Universe-kilns" })
            {
                screen.Pose(5f, tab);
                var pan = screen.GetComponentInChildren<GD.UI.UiPan>();
                var galaxies = plan.Galaxies.Select(g =>
                {
                    var at = plan.SystemsOf(g.Id).Select(i => screen.StarAt(plan.Systems[i].Id) - pan.Offset).ToArray();
                    return Rect.MinMaxRect(at.Min(p => p.x) - 1f, at.Min(p => p.y) - 1f, at.Max(p => p.x) + 1f, at.Max(p => p.y) + 1f);
                }).ToArray();
                var lines = pan.Canvas.GetComponentsInChildren<MapLinks>(true).SelectMany(l => l.Ends).ToArray();
                Assert.Greater(lines.Length, 20, tab + ": the links of the four galaxies");
                foreach (var (a, b) in lines) Assert.IsTrue(galaxies.Any(g => g.Contains(a) && g.Contains(b)), tab + ": a line from " + a + " to " + b + " leaves its galaxy");
            }
        }
    }
}
