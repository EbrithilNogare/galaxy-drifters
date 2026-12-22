using System.Linq;
using GD.Core.Sim;
using GD.Core.View;
using GD.Features.Hud.View;
using GD.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace GD.Features.Map.View.Tests
{
    /// <summary>The plate of a system on the Galaxy level (round 5 pick "05 Hex plate"): a plate with the name and, under it, a small plate for each fact; the names it would touch go while it shows; Jump, the orders and the way there stay on it. Asserted on the objects' names and what is active, not on the words.</summary>
    public partial class MapViewTests
    {
        /// <summary>The game on a desktop screen: a plate that is too tall for a small stage drops its least needed plates, so the pictures of the tests are one size.</summary>
        static HudView Desk()
        {
            var hud = Game();
            hud.DrawThrough(Object.FindAnyObjectByType<Camera>(), 1920, 1080, false);
            return hud;
        }

        static string[] Plates(MapScreen screen) => screen.GetComponentsInChildren<Image>(true).Select(i => i.name).Where(n => n == "Plate" || n.StartsWith("Fact ") || n.StartsWith("Order ")).ToArray();

        static bool NameShown(MapScreen screen, string system)
        {
            var name = screen.GetComponentsInChildren<UiText>(true).FirstOrDefault(t => t.name == "Name " + system);
            return name && name.gameObject.activeInHierarchy;
        }

        [Test]
        public void APlateHoldsTheNameAndOneSmallPlateForEachFactOfASystem()
        {
            var screen = Open(Desk());
            screen.Pose(5f, "Galaxy-breakers");
            var plates = Plates(screen);
            CollectionAssert.Contains(plates, "Plate");
            foreach (var fact in new[] { "Fact Owner", "Fact Ore cobalt", "Fact Ore copper", "Fact Rich", "Fact Danger", "Fact Jumps", "Fact Links" }) CollectionAssert.Contains(plates, fact);
            CollectionAssert.DoesNotContain(plates, "Fact Dangers", "the Breakers have no rule");
            Assert.IsNotNull(screen.GetComponentsInChildren<Button>(true).FirstOrDefault(b => b.name == "Button Jump"), "the Jump key is on the plate");
            screen.Pose(5f, "Galaxy-shallows");
            plates = Plates(screen);
            CollectionAssert.DoesNotContain(plates, "Fact Danger", "no enemy in the Shallows");
            CollectionAssert.DoesNotContain(plates, "Fact Dangers");
            CollectionAssert.Contains(plates, "Fact Owner");
            screen.Pose(5f, "Galaxy-drain");
            CollectionAssert.Contains(Plates(screen), "Fact Sealed", "a black hole has no ore, only a sealed way");
            screen.Pose(5f, "Galaxy");
            CollectionAssert.IsEmpty(Plates(screen), "no plate until a star is pressed");
        }

        [Test]
        public void ATapOnAStarUnderAPlateFallsThroughBecauseNoPlateCatchesIt()
        {
            var hud = Desk();
            OrdersOn(hud);
            var screen = Open(hud);
            foreach (var tab in new[] { "Galaxy-breakers", "Galaxy-fence", "Galaxy-sol" })
            {
                screen.Pose(5f, tab);
                var plates = screen.GetComponentsInChildren<Image>(true).Where(i => i.name == "Plate" || i.name.StartsWith("Fact ") || i.name.StartsWith("Order ") || i.name == "Jump note" || i.name == "Leader").ToArray();
                Assert.Greater(plates.Length, 4, tab);
                foreach (var p in plates) Assert.IsFalse(p.raycastTarget, tab + ": " + p.name + " must let a tap through to the star beneath");
                var keys = screen.GetComponentsInChildren<Button>(true).Where(b => b.name == "Button Jump" || b.name == "Button Look closer").ToArray();
                Assert.IsNotEmpty(keys, tab + ": the key still takes a tap");
                foreach (var k in keys) Assert.IsTrue(k.GetComponent<Image>().raycastTarget);
                var hits = screen.GetComponentsInChildren<Image>(true).Where(i => i.name == "Hit" && i.raycastTarget).ToArray();
                Assert.GreaterOrEqual(hits.Length, 9, tab + ": every star keeps its press");
            }
        }

        [Test]
        public void ARuleOfTheSystemIsItsOwnPlateAndAnUnchartedGalaxyKeepsItsFacts()
        {
            var screen = Open(Desk());
            screen.SeeAll = true;
            screen.Pose(5f, "Galaxy-kilns");
            var plates = Plates(screen);
            CollectionAssert.Contains(plates, "Fact Dangers", "the Kilns: heat");
            CollectionAssert.DoesNotContain(plates, "Fact Danger", "and no enemy lives there");
            screen.SeeAll = false;
            screen.Pose(5f, "Galaxy-kilns");
            plates = Plates(screen);
            CollectionAssert.Contains(plates, "Fact Uncharted", "no charts: no facts, only the note");
            CollectionAssert.DoesNotContain(plates, "Fact Dangers");
            Assert.IsNotNull(screen.GetComponentsInChildren<Button>(true).FirstOrDefault(b => b.name == "Button Jump"));
        }

        [Test]
        public void ThePickedStarKeepsItsNameInsideItsHexagonWhileThePlateShows()
        {
            var screen = Open(Desk());
            screen.Pose(5f, "Galaxy");
            foreach (var id in new[] { "narrows", "shallows", "sol" }) Assert.IsTrue(NameShown(screen, id), id);
            screen.Pose(5f, "Galaxy-narrows");
            Assert.IsTrue(NameShown(screen, "narrows"), "the picked star's own name stays readable");
            var hex = screen.GetComponentsInChildren<RectTransform>(true).Single(r => r.name == "Hex chase");
            var name = (RectTransform)screen.GetComponentsInChildren<UiText>(true).First(t => t.name == "Name narrows").transform;
            var r = name.rect;   // the capitals are the upper half of a line's rect
            foreach (var corner in new[] { new Vector2(r.xMin + 1, r.yMax), new Vector2(r.xMax - 1, r.yMax), new Vector2(r.xMin + 1, r.center.y), new Vector2(r.xMax - 1, r.center.y) })
            {
                var p = (Vector2)hex.InverseTransformPoint(name.TransformPoint(corner)) - hex.rect.center;
                Assert.LessOrEqual(Mathf.Abs(p.y) + Mathf.Abs(p.x) / 1.732f, hex.rect.height / 2f + 1f, "the name lies inside the hexagon");
            }
            Assert.IsTrue(NameShown(screen, "lastlight"), "a name far from the plate stays");
        }

        [Test]
        public void TheOrdersOfASystemAreOnItsPlateWithTheWayThereAndThePlayersOwnSystemHasNoRoute()
        {
            var hud = Desk();
            OrdersOn(hud);
            var screen = Open(hud);
            screen.Pose(5f, "Galaxy-fence");
            var plates = Plates(screen);
            CollectionAssert.Contains(plates, "Order c1");
            CollectionAssert.Contains(plates, "Fact Orders");
            CollectionAssert.Contains(plates, "Fact Route");
            screen.Pose(5f, "Galaxy-sol");
            plates = Plates(screen);
            CollectionAssert.Contains(plates, "Order c0");
            CollectionAssert.Contains(plates, "Fact Here");
            CollectionAssert.DoesNotContain(plates, "Fact Route", "you are there");
            Assert.IsNotNull(screen.GetComponentsInChildren<Button>(true).FirstOrDefault(b => b.name == "Button Look closer"), "Look closer on your own system");
            Assert.IsNull(screen.GetComponentsInChildren<Button>(true).FirstOrDefault(b => b.name == "Button Jump"));
        }

        [Test]
        public void OnAPhoneTheFactPlatesWriteAtSizeTwoOrMoreAndTheKeysAreAFingerHigh()
        {
            var hud = Game();
            OrdersOn(hud);
            hud.DrawThrough(Object.FindAnyObjectByType<Camera>(), 2340, 1080, true);
            var screen = Open(hud);
            foreach (var tab in new[] { "Galaxy-breakers", "Galaxy-fence" })
            {
                screen.Pose(5f, tab);
                var facts = screen.GetComponentsInChildren<Image>(true).Where(i => i.name.StartsWith("Fact ") || i.name.StartsWith("Order ")).ToArray();
                Assert.Greater(facts.Length, 4, tab);
                foreach (var f in facts)
                    foreach (var t in f.GetComponentsInChildren<UiText>(true)) Assert.GreaterOrEqual(t.Size, 2f, tab + ": " + f.name);
                foreach (var b in screen.GetComponentsInChildren<Button>(true).Where(b => b.name == "Button Jump" || b.name == "Button Look closer"))
                    Assert.GreaterOrEqual(((RectTransform)b.transform).rect.height, hud.Slots.TapMin, tab + ": " + b.name);
            }
        }
    }
}
