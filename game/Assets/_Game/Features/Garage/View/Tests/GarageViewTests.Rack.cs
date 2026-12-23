using System.Linq;
using GD.App.View;
using GD.Core.Sim;
using GD.Features.Hud.Sim;
using NUnit.Framework;
using UnityEngine;

namespace GD.Features.Garage.View.Tests
{
    /// <summary>The paint rack in the dock: a canister per paint, a press on a cap only shows its paint, only the monitor's key buys; on the smallest phone the paint has a card with a way back.</summary>
    public partial class GarageViewTests
    {
        [TestCase(1920, 1080, false)]
        [TestCase(1600, 1200, false)]
        [TestCase(1024, 768, false)]
        [TestCase(2340, 1080, true)]
        [TestCase(1334, 750, true)]
        public void ThePaintRackHasACanisterPerPaintAndAPressOnACapShowsItOnTheShip(int width, int height, bool phone)
        {
            var hud = Game(out var root);
            Dock(hud, root);
            hud.DrawThrough(Object.FindAnyObjectByType<Camera>(), width, height, phone);
            var screen = Open(hud, "nano");
            var size = ((RectTransform)screen.transform).sizeDelta;
            Assert.AreEqual(8, screen.OnRack.Count, "steel, Wakeful, Ocean, Moss, Sand, Hush, Copper, Bone");
            var room = GameObject.Find("Garage picture ship").transform;
            bool On(string name) => room.Find(name).gameObject.activeSelf;
            for (var i = 0; i < 8; i++) Assert.IsTrue(On("garage_canister_" + i), "canister " + i);
            Assert.IsTrue(On("garage_ring_0") && !On("garage_seal_0") && !On("garage_lock_0"), "steel is owned and worn");
            Assert.IsTrue(On("garage_lock_1") && !On("garage_seal_1"), "Wakeful is earned in its thread");
            Assert.IsTrue(On("garage_seal_2") && !On("garage_lock_2"), "Ocean is for sale");
            var nearest = float.MaxValue;
            for (var i = 0; i < 8; i++)
            {
                var at = screen.CapAt(i);
                Assert.IsTrue(screen.RackArea.Contains(at), $"cap {i} at {at} is in the press area {screen.RackArea}");
                Assert.AreEqual(i, screen.NearestCap(new Vector2(at.x / size.x, at.y / size.y)));
                for (var j = 0; j < i; j++) nearest = Mathf.Min(nearest, Vector2.Distance(at, screen.CapAt(j)));
            }
            Debug.Log($"GARAGE RACK {width}x{height}: caps {nearest:0} apart, key {screen.RackKeyArea}");
            if (phone) Assert.GreaterOrEqual(nearest, HudTuning.Of(GameData.Load()).PhoneTapMin * .8f, "a finger tells two caps apart");
            screen.PickRack(2);
            Assert.Greater(screen.RackKeyArea.width, 0f, "20 000 lode buys Ocean: its key can be pressed");
            long Lode() => Wallet.FreeOf(root.Driver.Sim.World, 1);
            var lode = Lode();
            for (var i = 0; i < 8; i++)
                foreach (var dy in new[] { 0f, -.4f, .4f })
                {
                    screen.PickRack(2);
                    screen.PressRack(new Vector2(screen.CapAt(i).x / size.x, screen.CapAt(i).y / size.y + dy * screen.CapBoxAt(i).height));
                    root.Driver.Step(2);
                    Assert.AreEqual(lode, Lode(), $"a press on cap {i} buys nothing");
                    Assert.IsTrue(On("garage_ring_" + i), $"a press on cap {i} shows it");
                }
            screen.PickRack(2);
            Assert.IsTrue(On("garage_ring_2") && !On("garage_seal_2") && !On("garage_ring_0"), "Ocean is shown: its strap is off, its light on");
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
    }
}
