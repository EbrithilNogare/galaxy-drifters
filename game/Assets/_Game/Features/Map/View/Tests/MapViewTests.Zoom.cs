using System.Linq;
using GD.Core.View;
using GD.Features.Hud.View;
using GD.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GD.Features.Map.View.Tests
{
    /// <summary>The zoom of the Universe (the user, 2026-12-23): the wheel and two fingers zoom it round the point under them, the words keep their size and the renderer does the work: no mesh is made again.</summary>
    public partial class MapViewTests
    {
        /// <summary>The star's place in the canvas's window, as a pixel of the screen.</summary>
        static Vector2 Pointer(MapScreen screen, string star)
        {
            var p = screen.StarAt(star);
            var window = screen.GetComponentInChildren<UiPan>().Window;
            return RectTransformUtility.WorldToScreenPoint(window.GetComponentInParent<Canvas>().worldCamera, window.TransformPoint(new Vector3(p.x + window.rect.xMin, window.rect.yMax - p.y, 0)));
        }

        static MapScreen Wide(HudView hud, bool phone = false)
        {
            hud.DrawThrough(Object.FindAnyObjectByType<Camera>(), phone ? 2340 : 1920, 1080, phone);
            return Open(hud, "Universe");
        }

        [Test]
        public void TheWheelZoomsTheUniverseRoundThePointerAndTheWordsKeepTheirSize()
        {
            var screen = Wide(Game());
            UiText Name() => screen.GetComponentsInChildren<UiText>(true).First(t => t.name == "Name sol");
            float size = Name().Size, scale = Name().transform.lossyScale.x;
            var before = screen.StarAt("sol");
            var far = Vector2.Distance(screen.StarAt("sol"), screen.StarAt("narrows"));
            screen.ZoomBy(Pointer(screen, "sol"), 1.5f);
            Assert.AreEqual(1.5f, screen.UniverseZoom, .01f);
            Assert.AreEqual(0f, Vector2.Distance(before, screen.StarAt("sol")), 2f, "the star under the pointer stays there");
            Assert.AreEqual(far * 1.5f, Vector2.Distance(screen.StarAt("sol"), screen.StarAt("narrows")), 2f);
            Assert.AreEqual(size, Name().Size);
            Assert.AreEqual(scale, Name().transform.lossyScale.x, scale * .001f, "as large on the screen as before");
            screen.ZoomBy(Pointer(screen, "sol"), 100f);
            Assert.AreEqual(2.5f, screen.UniverseZoom, .01f, "no nearer than this");
            screen.ZoomBy(Pointer(screen, "sol"), .001f);
            Assert.AreEqual(.4f, screen.UniverseZoom, .01f, "and no farther");
            var names = screen.GetComponentsInChildren<UiText>(true).Where(t => t.name.StartsWith("Name ", System.StringComparison.Ordinal) && Seen(t)).Select(t => t.name).ToArray();
            CollectionAssert.AreEqual(new[] { "Name sol" }, names, "far out only your own star says its name");
            Press(screen, "narrows");
            Assert.GreaterOrEqual(screen.SystemPicked, 0, "a press on a star still picks it");
            Assert.AreEqual(.4f, screen.UniverseZoom, .01f, "and keeps the zoom");
        }

        [Test]
        public void AZoomMakesNoMeshAgainNeitherWhileItTurnsNorWhenItRests([Values(false, true)] bool phone)
        {
            var hud = Game();
            OrdersOn(hud);
            var screen = Wide(hud, phone);
            var parts = screen.GetComponentsInChildren<Graphic>(true);
            Assert.IsTrue(parts.Any(p => p is MapStars) && parts.Any(p => p is MapLinks));
            var rebuilt = new System.Collections.Generic.List<string>();
            foreach (var p in parts) { var name = p.name; p.RegisterDirtyVerticesCallback(() => rebuilt.Add(name)); }
            var pan = screen.GetComponentInChildren<UiPan>();
            var from = pan.Zoom;
            foreach (var factor in new[] { 1.1f, 1.3f, 1.4f, .5f, .5f, .5f })
            {
                pan.ZoomAt(Pointer(screen, "sol"), factor);
                Assert.AreNotEqual(from, pan.Zoom, "it zoomed");
                CollectionAssert.IsEmpty(rebuilt, "a turn of the wheel by " + factor);
                screen.Tick(.016f);
                CollectionAssert.IsEmpty(rebuilt, "a frame at " + pan.Zoom);
                screen.ZoomBy(Pointer(screen, "sol"), 1f);   // it rests
                CollectionAssert.IsEmpty(rebuilt, "at rest at " + pan.Zoom);
                from = pan.Zoom;
            }
            CollectionAssert.AreEquivalent(parts, screen.GetComponentsInChildren<Graphic>(true), "and nothing was made or thrown away");
        }

        [TestCase(1.6f)] [TestCase(.5f)]
        public void APressFindsItsStarWhileTheCanvasIsZoomed(float zoom)
        {
            var screen = Wide(Game());
            var canvas = screen.GetComponentInParent<Canvas>();
            foreach (var rest in new[] { false, true })
                foreach (var id in new[] { "sol", "narrows", "fence" })
                {
                    screen.Pose(5f, "Universe");
                    var middle = Pointer(screen, "sol");
                    if (rest) screen.ZoomBy(middle, zoom); else screen.GetComponentInChildren<UiPan>().ZoomAt(middle, zoom);
                    var at = Pointer(screen, id);
                    var under = screen.GetComponentsInChildren<Image>(true).Where(i => i.name.StartsWith("Hit ", System.StringComparison.Ordinal) && RectTransformUtility.RectangleContainsScreenPoint(i.rectTransform, at, canvas.worldCamera)).ToArray();
                    CollectionAssert.Contains(under.Select(i => i.name), "Hit " + id, id + " at zoom " + zoom);
                    var hit = under.Single(i => i.name == "Hit " + id);
                    Assert.Less(((Vector2)hit.rectTransform.TransformPoint(hit.rectTransform.rect.center) - (Vector2)hit.transform.parent.position).magnitude, .01f * canvas.transform.lossyScale.x + 1e-4f, "the press lies on its star");
                    ExecuteEvents.Execute(hit.gameObject, new PointerEventData(null), ExecuteEvents.pointerClickHandler);
                    Assert.IsNotNull(screen.GetComponentsInChildren<RectTransform>(true).SingleOrDefault(r => r.name == "Plate of " + id), "its plate opens");
                    Assert.AreEqual(zoom, screen.UniverseZoom, .01f, "and the zoom stays");
                }
        }
    }
}
