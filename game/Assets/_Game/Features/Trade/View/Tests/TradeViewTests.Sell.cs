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

        /// <summary>A whole hold and spare modules are more than ten platforms hold: a key brings the next ones, and a spare module is sold one at a time.</summary>
        [Test]
        public void SpareModulesHangAfterTheOresAndTheNextGoodsComeWithAKey()
        {
            var hud = Game(out var root);
            Dock(hud, root);
            var world = root.Driver.Sim.World;
            var hold = world.Find<Hold>().Get(1).Items;
            for (var i = 0; i < hold.Count; i++) hold.Add(hold.IdAt(i), 20);
            PurseOf(root).Lode = 5000;
            root.Driver.Sim.Send(new Command(GD.Features.Trade.Sim.TradeFeature.BuyOf("repair", 1), 1));
            root.Driver.Step(2);
            var screen = Open(hud, "Sell");
            Assert.AreEqual(-1, screen.PlatformOf("repair"), "the ten ores take the ten platforms");
            screen.NextGoods();
            var slot = screen.PlatformOf("repair");
            Assert.GreaterOrEqual(slot, 0);
            Assert.IsNotNull(HeapOn(slot), "on its way up it still holds the ore");
            screen.Refresh();
            Assert.IsNotNull(HeapOn(slot), "and a rebuild does not change that");
            for (var i = 0; i < 80; i++) screen.Tick(.05f);
            Assert.IsNotNull(ItemOn(Hall(), slot), "it came down with the crane");
            Assert.IsNull(screen.Ore, "the keys sell what came, not an ore that is out of sight");
            var at = screen.CardRect(slot).center / ((RectTransform)screen.transform).sizeDelta;
            screen.PressAt(at.x, at.y);
            Assert.IsNull(screen.Ore);
            var lode = PurseOf(root).Lode;
            SellKey(screen, "Sell one").onClick.Invoke();
            root.Driver.Step(2);
            Assert.Greater(PurseOf(root).Lode, lode);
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
