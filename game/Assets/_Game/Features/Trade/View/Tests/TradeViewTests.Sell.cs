using System.Linq;
using GD.Core.Sim;
using GD.UI;
using NUnit.Framework;
using UnityEngine;

namespace GD.Features.Trade.View.Tests
{
    /// <summary>The Sell side of the hall (card #481): the hold on its platforms, the keys that sell, the next goods, and the camera's way from one side to the other.</summary>
    public partial class TradeViewTests
    {
        static UnityEngine.UI.Button SellKey(TradeScreen screen, string label) => screen.GetComponentsInChildren<UnityEngine.UI.Button>().FirstOrDefault(b => b.name == "Sell " + label);

        /// <summary>The heap a Sell platform holds, or null.</summary>
        static Transform HeapOn(int slot) => Node(Hall(), "Pivot " + slot).Cast<Transform>().FirstOrDefault(t => t.name.StartsWith("Heap ", System.StringComparison.Ordinal));

        /// <summary>Sell: every ore on a platform of its own, the most first; a press on one chooses it, and the keys sell a number of it.</summary>
        [TestCase(1920, 1080, false)]
        [TestCase(844, 390, true)]
        public void SellHangsTheHoldOnPlatformsAndSellsANumberOfTheOrePressed(int width, int height, bool phone)
        {
            var hud = Game(out var root);
            Dock(hud, root);
            hud.DrawThrough(Object.FindAnyObjectByType<Camera>(), width, height, phone);
            var hold = root.Driver.Sim.World.Find<Hold>().Get(1).Items;
            hold.Add("iron", 150); hold.Add("copper", 40);
            var screen = Open(hud, "Sell");
            Assert.AreEqual("iron", screen.Ore, "the most first");
            int iron = screen.PlatformOf("iron"), copper = screen.PlatformOf("copper");
            Assert.IsNotNull(HeapOn(iron), "iron lies on its platform");
            Assert.Greater(HeapOn(iron).GetComponent<MeshFilter>().sharedMesh.vertexCount, HeapOn(copper).GetComponent<MeshFilter>().sharedMesh.vertexCount, "more pieces, more hexagons");
            CollectionAssert.IsSubsetOf(new[] { "COPPER", "40 PCS", "+80" + UiWords.LD }, Words(Hall()).Select(x => x.ToUpperInvariant()).ToArray());
            var at = screen.CardRect(copper).center / ((RectTransform)screen.transform).sizeDelta;
            screen.PressAt(at.x, at.y);
            Assert.AreEqual("copper", screen.Ore, "a press on its plate");
            Assert.IsFalse(SellKey(screen, "100").interactable, "there are only 40");
            var lode = PurseOf(root).Lode;
            SellKey(screen, "10").onClick.Invoke();
            root.Driver.Step(2);
            Assert.AreEqual((30, lode + 20), (hold.Of("copper"), PurseOf(root).Lode));
            screen.Refresh();
            SellKey(screen, "All").onClick.Invoke();
            root.Driver.Step(2);
            screen.Refresh();
            Assert.AreEqual((0, 150, "copper"), (hold.Of("copper"), hold.Of("iron"), screen.Ore));
            Assert.IsNull(SellKey(screen, "All"), "sold out: a second tap sells no other ore");
            Assert.AreEqual(copper, screen.PlatformOf("copper"), "and its platform stays its own");
            Assert.IsNull(HeapOn(copper));
        }

        /// <summary>Buying a module is for good (the user, card #502): one that is not fitted hangs on no platform, and the ores of the game all have one.</summary>
        [Test]
        public void EveryOreHasAPlatformAndAModuleNone()
        {
            var hud = Game(out var root);
            Dock(hud, root);
            var hold = root.Driver.Sim.World.Find<Hold>().Get(1).Items;
            for (var i = 0; i < hold.Count; i++) hold.Add(hold.IdAt(i), 20);
            PurseOf(root).Lode = 5000;
            root.Driver.Sim.Send(new Command(GD.Features.Trade.Sim.TradeFeature.BuyOf("repair", 1), 1));
            root.Driver.Step(2);
            var screen = Open(hud, "Sell");
            for (var i = 0; i < hold.Count; i++) Assert.GreaterOrEqual(screen.PlatformOf(hold.IdAt(i)), 0, hold.IdAt(i));
            CollectionAssert.DoesNotContain(Words(Hall()), "REPAIR BOT M1 x1");
            Assert.AreEqual(-1, screen.PlatformOf("repair"));
        }

        /// <summary>The user, card #502: the plates of both sides are of one size, and so are their prices; on the smallest phones each side has one of its own.</summary>
        [TestCase(1920, 1080, false, 1)] [TestCase(1024, 768, false, 1)] [TestCase(2340, 1080, true, 1)] [TestCase(844, 390, true, 2)]
        public void EveryPlateOfBuyAndSellHasOneSize(int width, int height, bool phone, int sizes)
        {
            var hud = Game(out var root);
            Dock(hud, root);
            hud.DrawThrough(Object.FindAnyObjectByType<Camera>(), width, height, phone);
            var hold = root.Driver.Sim.World.Find<Hold>().Get(1).Items;
            for (var i = 0; i < hold.Count; i++) hold.Add(hold.IdAt(i), 20 + 700 * i);
            var screen = Open(hud, "Sell");
            var plates = Node(Hall(), "Pivot 0").parent.Cast<Transform>().Where(t => t.name.StartsWith("Plate ", System.StringComparison.Ordinal)).ToList();
            Assert.AreEqual(10 + Sold(screen), plates.Count);
            Assert.LessOrEqual(plates.Select(p => ((RectTransform)p).rect.size).Distinct().Count(), sizes, string.Join(" ", plates.Select(p => p.name + ((RectTransform)p).rect.size)));
            foreach (var side in plates.GroupBy(p => int.Parse(p.name.Substring(6)) < 8))
            {
                Assert.AreEqual(1, side.Select(p => ((RectTransform)p).rect.size).Distinct().Count(), "one size on a side");
                Assert.AreEqual(1, side.Select(p => p.GetComponentsInChildren<UiText>(true).Last()).Select(t => (t.Size, t.transform.localPosition.y)).Distinct().Count(), "the price: one size, one place");
            }
            for (var slot = 8; slot < 18; slot++) for (var other = 8; other < slot; other++) Assert.IsFalse(screen.CardRect(slot).Overlaps(screen.CardRect(other)), $"plates {slot} {screen.CardRect(slot)} and {other} {screen.CardRect(other)} meet");
        }

        /// <summary>The user, card #502: the Earth is whole and stays where it is in the picture on both sides and on the way between.</summary>
        [Test]
        public void TheEarthAndTheStarsStayInPlaceWhileTheCameraSlides()
        {
            var hud = Game(out var root);
            Dock(hud, root);
            var screen = Open(hud, "Sell");
            Assert.AreEqual("planet_terran", hud.Slots.Here.Planet.Model, "Earth Station is at the Earth, not at the largest planet of Sol");
            Transform earth = Node(Hall(), "Planet"), stars = Node(Hall(), "trade_stars");
            Vector2 at = InPicture(earth.position), star = InPicture(stars.position);
            screen.Show(1);
            for (var i = 0; i < 20; i++)
            {
                screen.Tick(.05f);
                Assert.Less(Vector2.Distance(at, InPicture(earth.position)), .001f);
                Assert.Less(Vector2.Distance(star, InPicture(stars.position)), .001f);
            }
            var ball = earth.GetComponentsInChildren<MeshFilter>().Select(m => m.sharedMesh.bounds.size).Aggregate(Vector3.Max);   // before it is turned
            Assert.That(ball.y / ball.x, Is.InRange(.95f, 1.05f), "a whole ball");
            Assert.That(ball.z / ball.x, Is.InRange(.95f, 1.05f), "from every side");
            var cam = GameObject.Find("Trade picture camera").GetComponent<Camera>();
            Assert.Greater(cam.farClipPlane, Vector3.Distance(cam.transform.position, earth.position), "none of it is cut away");
        }

        /// <summary>Buy and Sell are two sides of one hall: the camera slides over, and the platforms of the open side are the ones to press.</summary>
        [Test]
        public void TheCameraSlidesFromSellToBuyAndBack()
        {
            var hud = Game(out var root);
            Dock(hud, root);
            root.Driver.Sim.World.Find<Hold>().Get(1).Items.Add("iron", 150);
            var screen = Open(hud, "Sell");
            var eye = GameObject.Find("Trade picture camera").transform;
            var sell = eye.position;
            Assert.IsFalse(screen.Sliding, "it opens on Sell without a move");
            screen.Show(1);
            Assert.IsTrue(screen.Sliding);
            screen.Tick(.25f);
            var between = eye.position;
            for (var i = 0; i < 20; i++) screen.Tick(.05f);
            Assert.IsFalse(screen.Sliding, "about half a second");
            var buy = eye.position;
            Assert.Greater(Vector3.Distance(sell, buy), 1f);
            Assert.That(Vector3.Distance(between, sell), Is.InRange(.1f, Vector3.Distance(sell, buy) - .1f), "on its way");
            Assert.LessOrEqual(Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Count(l => l.isActiveAndEnabled && l.gameObject.layer == Hall().gameObject.layer), 32, "a camera draws no more lamps on the web");
            screen.Show(0);
            for (var i = 0; i < 20; i++) screen.Tick(.05f);
            Assert.Less(Vector3.Distance(eye.position, sell), .01f);
            Assert.LessOrEqual(Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Count(l => l.isActiveAndEnabled && l.gameObject.layer == Hall().gameObject.layer), 32);
        }
    }
}
