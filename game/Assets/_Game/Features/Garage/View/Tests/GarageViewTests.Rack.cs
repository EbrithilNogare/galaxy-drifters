using System.Linq;
using GD.App.View;
using GD.Core.Sim;
using GD.Core.View;
using GD.Features.Hud.Sim;
using GD.UI;
using NUnit.Framework;
using UnityEngine;

namespace GD.Features.Garage.View.Tests
{
    /// <summary>The paint wall in the dock: a splash per paint, a press on one only shows its paint, only the monitor's key buys; on the smallest phone the paint has a card with a way back.</summary>
    public partial class GarageViewTests
    {
        [TestCase(1920, 1080, false)]
        [TestCase(1600, 1200, false)]
        [TestCase(1024, 768, false)]
        [TestCase(2340, 1080, true)]
        [TestCase(1334, 750, true)]
        public void ThePaintWallHasASplashPerPaintAndAPressOnOneShowsItOnTheShip(int width, int height, bool phone)
        {
            var hud = Game(out var root);
            Dock(hud, root);
            hud.DrawThrough(Object.FindAnyObjectByType<Camera>(), width, height, phone);
            var screen = Open(hud, "nano");
            using var pause = width == 1024 ? null : ShipPicture.Undrawn();   // drawn once as it opened; every paint is drawn in the smallest size
            var size = ((RectTransform)screen.transform).sizeDelta;
            Assert.AreEqual(18, screen.OnRack.Count, "Silver Green, the seven for sale, the ten earned");
            var room = GameObject.Find("Garage picture ship").transform;
            bool On(string name) => room.Find(name).gameObject.activeSelf;
            for (var i = 0; i < 18; i++) Assert.IsTrue(On("garage_splash_" + i), "splash " + i);
            Assert.IsTrue(On("garage_ring_0") && On("garage_own_0") && !On("garage_sale_0") && !On("garage_lock_0"), "Silver Green is owned and worn");
            Assert.IsTrue(On("garage_lock_8") && !On("garage_sale_8") && !On("garage_own_8"), "Raspberry is earned in the Wakeful thread");
            Assert.IsTrue(On("garage_sale_2") && !On("garage_lock_2") && !On("garage_own_2"), "Royal Blue is for sale");
            var nearest = float.MaxValue;
            for (var i = 0; i < 18; i++)
            {
                var at = screen.SpotAt(i);
                Assert.IsTrue(screen.RackArea.Contains(at), $"splash {i} at {at} is in the press area {screen.RackArea}");
                Assert.AreEqual(i, screen.NearestSpot(new Vector2(at.x / size.x, at.y / size.y)));
                for (var j = 0; j < i; j++) nearest = Mathf.Min(nearest, Vector2.Distance(at, screen.SpotAt(j)));
            }
            Debug.Log($"PAINT WALL {width}x{height}: splashes {nearest:0} apart, key {screen.RackKeyArea}");
            if (phone) Assert.GreaterOrEqual(nearest, HudTuning.Of(GameData.Load()).PhoneTapMin * .8f, "a finger tells two splashes apart");
            screen.PickRack(2);
            Assert.Greater(screen.RackKeyArea.width, 0f, "20 000 lode buys Royal Blue: its key can be pressed");
            long Lode() => Wallet.FreeOf(root.Driver.Sim.World, 1);
            var lode = Lode();
            for (var i = 0; i < 18; i++)
                foreach (var dy in new[] { 0f, -.4f, .4f })
                {
                    screen.PickRack(2);
                    screen.PressRack(new Vector2(screen.SpotAt(i).x / size.x, screen.SpotAt(i).y / size.y + dy * screen.SpotBoxAt(i).height));
                    root.Driver.Step(2);
                    Assert.AreEqual(lode, Lode(), $"a press on splash {i} buys nothing");
                    Assert.IsTrue(On("garage_ring_" + i), $"a press on splash {i} shows it");
                }
            screen.PickRack(2);
            Assert.IsTrue(On("garage_ring_2") && On("garage_sale_2") && !On("garage_ring_0"), "Royal Blue is shown, still with its price tag");
            RectTransform paint = (RectTransform)GameObject.Find("Monitor paint").transform, main = (RectTransform)GameObject.Find("Monitor main").transform;
            Assert.AreEqual(45f, Vector3.Angle(paint.forward, main.forward), 1f, "the paint monitor's text lies on its face, on the slanted wall");
            Assert.AreEqual(46f / 72f, paint.rect.width * paint.lossyScale.x / (main.rect.width * main.lossyScale.x), .01f, "and as wide as the face");
            screen.PressRack(new Vector2(screen.RackKeyArea.center.x / size.x, screen.RackKeyArea.center.y / size.y));
            root.Driver.Step(2);
            Assert.Less(Lode(), lode, "a press on the key buys");
            hud.Close();
        }

        [Test]
        public void OnTheSmallestPhoneTheTriedPaintHasItsOwnCardWithAWayBackToTheDeal()
        {
            var hud = Game(out var root);
            Dock(hud, root);
            hud.DrawThrough(Object.FindAnyObjectByType<Camera>(), 844, 390, true);
            var screen = Open(hud, "nano");
            Assert.IsNotNull(screen.Action);
            screen.PickRack(2);
            Assert.IsNull(screen.Action, "the paint card stands in the deal card's place");
            Do(root, hud, screen.BackKey);
            Assert.IsNotNull(screen.Action, "the deal card is back");
            Assert.IsNull(screen.BackKey);
            Assert.IsTrue(screen.OnRack[0].On, "and the ship wears its own paint again");
            hud.Close();
        }

        [TestCase(812, 375)]
        [TestCase(844, 390)]
        public void NoLineOfThePaintCardLiesOnAnother(int width, int height)
        {
            var hud = Game(out var root);
            Dock(hud, root);
            hud.DrawThrough(Object.FindAnyObjectByType<Camera>(), width, height, true);
            var screen = Open(hud, "nano");
            var cards = 0;
            for (var i = 0; i < 18; i++)
            {
                screen.PickRack(i);
                var card = screen.GetComponentsInChildren<RectTransform>(true).FirstOrDefault(r => r.name == "Rack card");
                if (!card) continue;   // the paint worn
                cards++;
                var lines = card.GetComponentsInChildren<UiText>(true).Where(t => t.transform.parent == card).Select(t => (t.Text, Box: Capitals(t))).ToList();
                for (var a = 0; a < lines.Count; a++)
                    for (var b = 0; b < a; b++)
                        Assert.IsFalse(lines[a].Box.Overlaps(lines[b].Box), $"{lines[a].Text} {lines[a].Box} lies on {lines[b].Text} {lines[b].Box}");
            }
            Assert.Greater(cards, 0, "this phone shows the card");
            hud.Close();
        }

        /// <summary>Where a line's capitals are in its parent, from the top left.</summary>
        static Rect Capitals(UiText t)
        {
            var r = (RectTransform)t.transform;
            var high = UiFont.Cap * t.Size;
            return new Rect(r.anchoredPosition.x - r.pivot.x * t.Width, -r.anchoredPosition.y - high, t.Width, high);
        }
    }
}
