using System.Linq;
using System.Text.RegularExpressions;
using GD.App.View;
using GD.Core.Sim;
using GD.Core.View;
using GD.Features.Hud.Sim;
using GD.Features.Hud.View;
using GD.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace GD.Features.Trade.View.Tests
{
    /// <summary>The Trade screen on the shapes of screen it must fit (cards #335 and #340): 4:3 and small phones.</summary>
    public partial class TradeViewTests
    {
        static TradeScreen OpenAt(HudView hud, int width, int height, bool phone, string tab)
        {
            hud.DrawThrough(Object.FindAnyObjectByType<GameCamera>().Camera, width, height, phone);
            return Open(hud, tab);
        }

        /// <summary>Where the middle of what stands on a platform is drawn, 0..1 from the top left of the hall's picture.</summary>
        static Vector2 Drawn(int slot)
        {
            var renderers = ItemOn(Hall(), slot).GetComponentsInChildren<Renderer>();
            var box = renderers[0].bounds;
            foreach (var r in renderers) box.Encapsulate(r.bounds);
            return InPicture(box.center);
        }

        static Vector2 InPicture(Vector3 world)
        {
            var v = GameObject.Find("Trade picture camera").GetComponent<Camera>().WorldToViewportPoint(world);
            return new Vector2(v.x, 1f - v.y);
        }

        [TestCase(1600, 1200, false, "Earth Station")]
        [TestCase(1024, 768, false, "Skein Station")]
        [TestCase(1920, 1200, false, "Earth Station")]
        [TestCase(1334, 750, true, "Skein Station")]
        [TestCase(844, 390, true, "Skein Station")]
        [TestCase(844, 390, true, "Bloom Station")]
        [TestCase(1024, 768, false, "Bloom Station")]
        [TestCase(844, 390, true, "Hark Station")]
        [TestCase(1024, 768, false, "Hark Station")]
        [TestCase(2532, 1170, true, "Earth Station")]
        public void APressOnADrawnModuleOrItsCardOpensItAndNoCardsMeet(int width, int height, bool phone, string station)
        {
            var hud = Game(out var root);
            Dock(hud, root);
            SellAs(root, station);
            var screen = OpenAt(hud, width, height, phone, "Buy");
            var size = ((RectTransform)screen.transform).sizeDelta;
            for (var slot = 0; slot < Sold(screen); slot++)
            {
                var item = Drawn(slot);
                Assert.AreEqual(slot, screen.HitAt(item.x, item.y), $"a press on the module of platform {slot}");
                var card = screen.CardRect(slot);
                Assert.Greater(card.width, 0f, $"platform {slot} has a card");
                Assert.IsTrue(card.xMin >= 0f && card.yMin >= 0f && card.xMax <= size.x && card.yMax <= size.y, $"card {slot} {card} is whole on the screen {size}");
                foreach (var at in new[] { card.center, new Vector2(card.center.x, card.yMin + 2f), new Vector2(card.center.x, card.yMax - 2f) })
                    Assert.AreEqual(slot, screen.HitAt(at.x / size.x, at.y / size.y), $"a press on the card of platform {slot} at {at}");
                for (var other = 0; other < Sold(screen); other++)
                {
                    if (other == slot) continue;
                    if (other < slot) Assert.IsFalse(card.Overlaps(screen.CardRect(other)), $"cards {slot} {card} and {other} {screen.CardRect(other)} meet");
                    var m = Drawn(other);
                    Assert.IsFalse(card.Contains(new Vector2(m.x * size.x, m.y * size.y)), $"card {slot} hides the module of platform {other}");
                }
                if (!phone) continue;
                var plate = Node(Hall(), "Plate " + slot);
                var scale = ((RectTransform)plate).rect.width * plate.lossyScale.x;
                Assert.Greater(scale, 0f);
                var unit = card.width / ((RectTransform)plate).rect.width;   // the GUI's units in one unit of the card
                var name = plate.GetComponentsInChildren<UiText>(true).First();
                Assert.GreaterOrEqual(name.Size * unit, 1.3f, $"card {slot}: its name is at least as large as the GUI's small words");
            }
            hud.Close();
        }

        [Test]
        public void APopupWithMoreWordsThanTheScreenHoldsScrollsThemOverWholeKeys()
        {
            var hud = Game(out var root);
            Dock(hud, root);
            SellAs(root, "Skein Station");
            var screen = OpenAt(hud, 844, 390, true, "Buy");
            screen.Pick(Enumerable.Range(0, 8).First(s => screen.ModuleAt(s) == "spinner"));
            var size = ((RectTransform)screen.transform).sizeDelta;
            var card = screen.PopupRect;
            Assert.LessOrEqual(card.yMax, size.y);
            var scroll = screen.PopupText;
            Assert.IsNotNull(scroll, "the smallest phone cannot hold all of it");
            Assert.IsTrue(scroll.Scrolls);
            var key = (RectTransform)screen.PopupBuy.transform;
            var tap = HudTuning.Of(GameData.Load()).PhoneTapMin;
            Assert.AreEqual(tap, key.sizeDelta.y, "Buy is not squeezed");
            var textEnd = -scroll.Viewport.anchoredPosition.y + scroll.Viewport.sizeDelta.y;
            Assert.LessOrEqual(textEnd, -key.anchoredPosition.y - 16f, "the words end over the price and the keys");
            Assert.LessOrEqual(-key.anchoredPosition.y + key.sizeDelta.y, card.height);
            CollectionAssert.Contains(Words(scroll.Content), "NEEDS LEVEL 18");
            Assert.IsTrue(Words(scroll.Content).Any(w => w.StartsWith("MISSING ", System.StringComparison.Ordinal)), "the missing ores are in it");
            screen = OpenAt(hud, 1600, 1200, false, "Buy-Pick-0");
            Assert.IsNull(screen.PopupText, "where it fits it does not scroll");
            hud.Close();
        }

        [Test]
        public void AHallThatDoesNotLoadIsLoggedOnce()
        {
            var hud = Game(out var root);
            Dock(hud, root);
            var load = TradeScreen.HallModels;
            TradeScreen.HallModels = () => null;
            TradeScreen.HallReported = false;
            try
            {
                LogAssert.Expect(LogType.Error, new Regex("Trade: Resources/TradeModels"));
                var screen = Open(hud, "Buy");
                screen.Show(0); screen.Show(2); screen.Show(1);
                hud.Close();
                screen = Open(hud, "Buy");   // a new screen, as after a turned phone
                CollectionAssert.Contains(Words(screen.transform), "THE HALL IS DARK. ITS ROOM DID NOT LOAD.");
                hud.Close();   // a second error would fail the test as an unexpected one
            }
            finally { TradeScreen.HallModels = load; TradeScreen.HallReported = false; }
        }

        /// <summary>The user, 2026-12-27: every time Trade is opened the Sell page shows first; a tab holds while the window only changes its size.</summary>
        [Test]
        public void AModuleThatIsNoRectangleIsNamedByItsShape()
        {
            var words = GameData.Load().Get(ModuleKind.Topic()).Where(m => m.Cells != null).Select(m => m.Id + ": " + TradeScreen.ShapeOf(m)).ToArray();
            CollectionAssert.AreEquivalent(new[] { "prism: an L", "spinner: a row", "silkcargo: a T", "lightless: a Z", "budding: an L", "vault: a plus", "ledger: a U", "echo: a long T", "drift: a P", "muffler: a stair", "bell: a corner" }, words);
        }

        [Test]
        public void EveryOpeningStartsOnSell()
        {
            var hud = Game(out _);
            hud.DrawThrough(Object.FindAnyObjectByType<Camera>(), 1920, 1080, false);
            Open(hud, "Buy");
            hud.DrawThrough(Object.FindAnyObjectByType<Camera>(), 1280, 720, false);
            Assert.AreEqual(1, hud.FrameRoot.GetComponentInChildren<TradeScreen>().Tab, "the window's size changes nothing");
            hud.Close();
            hud.Open(TradeView.Screen);
            Assert.AreEqual(0, hud.FrameRoot.GetComponentInChildren<TradeScreen>().Tab);
        }
    }
}
