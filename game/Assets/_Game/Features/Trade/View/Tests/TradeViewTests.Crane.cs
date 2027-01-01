using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace GD.Features.Trade.View.Tests
{
    /// <summary>What moves in the Trade hall: the platforms sway a little, a bought module's platform goes up out of the picture and comes back, and a press always finds a platform where it rests.</summary>
    public partial class TradeViewTests
    {
        [TestCase(1920, 1080, false)]
        [TestCase(844, 390, true)]
        public void ThePlatformsSwayTooLittleToMissAPress(int width, int height, bool phone)
        {
            var hud = Game(out var root);
            Dock(hud, root);
            var screen = OpenAt(hud, width, height, phone, "Buy");
            var size = ((RectTransform)screen.transform).sizeDelta;
            var from = Enumerable.Range(0, Sold(screen)).Select(Drawn).ToArray();
            var far = new float[from.Length];
            for (var t = 0; t < 120; t++)
            {
                screen.Tick(.25f);
                for (var slot = 0; slot < from.Length; slot++)
                {
                    var at = Drawn(slot);
                    far[slot] = Mathf.Max(far[slot], Vector2.Scale(at - from[slot], size).magnitude);
                    Assert.AreEqual(slot, screen.HitAt(at.x, at.y), $"a press on the module of platform {slot} at {t * .25f} s");
                }
            }
            foreach (var f in far) Assert.That(f, Is.InRange(.2f, 12f), "it moves, a few of the GUI's units");
            hud.Close();
        }

        [Test]
        public void ABoughtModulesPlatformGoesUpOutOfSightAndComesBack()
        {
            var hud = Game(out var root);
            Dock(hud, root);
            var screen = OpenAt(hud, 1920, 1080, false, "Buy");
            var slot = Enumerable.Range(0, 8).First(s => screen.ModuleAt(s) == "repair");
            var rest = Drawn(slot);
            PurseOf(root).Lode = 1000;
            screen.Pick(slot);
            screen.PopupBuy.Button.onClick.Invoke();
            root.Driver.Step(2);
            screen.Refresh();
            Assert.IsTrue(screen.Fetching(slot), "the crane takes it");
            Assert.AreEqual(1, Enumerable.Range(0, 8).Count(screen.Fetching), "no other");
            for (var i = 0; i < 13; i++) screen.Tick(.1f);
            Assert.Less(Drawn(slot).y, 0f, "over the picture's upper edge");
            Assert.AreEqual(slot, screen.HitAt(rest.x, rest.y), "its place still opens it");
            for (var i = 0; i < 30; i++) screen.Tick(.1f);
            Assert.IsFalse(screen.Fetching(slot));
            Assert.Less(Vector2.Distance(Drawn(slot), rest), .02f, "it hangs where it was");
            Assert.IsNotNull(Node(Hall(), "Plate " + slot), "with its plate: the shop has another");
            PurseOf(root).Lode = 0;
            screen.Refresh();
            screen.PopupBuy.Button.onClick.Invoke();
            root.Driver.Step(2);
            screen.Refresh();
            Assert.IsFalse(screen.Fetching(slot), "nothing was sold");
            hud.Close();
        }

        [Test]
        public void APlatformWithNothingForSaleIsDarkAndBlank()
        {
            var hud = Game(out var root);
            Dock(hud, root);
            var screen = OpenAt(hud, 1920, 1080, false, "Buy");
            var at = Drawn(1);
            var items = screen.Sells.Items;
            var had = items[1];
            items[1] = default;
            try
            {
                screen.Show(1);
                Assert.IsNull(ItemOn(Hall(), 1));
                Assert.IsNull(Node(Hall(), "Plate 1"), "no words");
                Assert.IsFalse(Node(Hall(), "Lamps 1").gameObject.activeInHierarchy, "its lamps are off");
                Assert.AreNotEqual(Face(1), Face(0), "its plate is a blank board");
                Assert.AreEqual(-1, screen.HitAt(at.x, at.y), "nothing to press");
            }
            finally { items[1] = had; }
            screen.Show(1);
            Assert.IsNotNull(ItemOn(Hall(), 1));
            Assert.AreEqual(Face(1), Face(0));
            hud.Close();
        }

        static Material Face(int slot) => Node(Hall(), "trade_plate_" + slot).GetComponentInChildren<Renderer>().sharedMaterial;

        [Test]
        public void ThePickedPlatformIsMarked()
        {
            var hud = Game(out var root);
            Dock(hud, root);
            var screen = Open(hud, "Buy");
            bool Marked(int slot) => Node(Hall(), "Picked " + slot).gameObject.activeInHierarchy;
            Assert.IsFalse(Enumerable.Range(0, 8).Any(Marked));
            screen.Pick(3);
            CollectionAssert.AreEqual(new[] { 3 }, Enumerable.Range(0, 8).Where(Marked).ToArray());
            Assert.IsNotNull(Node(Hall(), "Picked 3").GetComponent<Renderer>().sharedMaterial, "without a material it shines magenta");
            screen.Pick(-1);
            Assert.IsFalse(Enumerable.Range(0, 8).Any(Marked));
        }
    }
}
