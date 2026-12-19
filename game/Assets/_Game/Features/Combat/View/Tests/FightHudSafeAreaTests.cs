using GD.UI;
using NUnit.Framework;
using UnityEngine;

namespace GD.Features.Combat.View.Tests
{
    /// <summary>A mark that follows a ship lands on the same screen pixel whether or not the GUI keeps in from the edges (a phone's cut-out): it sits on the whole screen, not on the safe area.</summary>
    public class FightHudSafeAreaTests
    {
        const int W = 2340, H = 1080;
        GameObject camGo;
        FightHud with, without;

        [TearDown]
        public void Clean()
        {
            foreach (var hud in new[] { with, without })
                if (hud != null && hud.Marker) Object.DestroyImmediate(hud.Marker.GetComponentInParent<UiRoot>().gameObject);
            if (camGo) Object.DestroyImmediate(camGo);
        }

        [Test]
        public void ABracketOnAShipIsOnTheSamePixelWithAndWithoutTheInset()
        {
            camGo = new GameObject("test camera");
            var cam = camGo.AddComponent<Camera>();
            cam.transform.SetPositionAndRotation(new Vector3(0f, 50f, 0f), Quaternion.Euler(90f, 0f, 0f));
            cam.fieldOfView = 30f; cam.aspect = (float)W / H;
            var at = new Vector3(3f, 0f, 2f);
            var viewport = cam.WorldToViewportPoint(at);   // where the ship is: known before any GUI exists

            with = FightHud.Create(null);
            without = FightHud.Create(null);
            with.DrawThrough(cam, W, H, true, SafeInset.Of(W, H, new Rect(90f, 0f, W - 90f, H)));   // a 90 px cut on the left
            without.DrawThrough(cam, W, H, true);
            with.Show(at, 1.5f, Color.white, cam);
            without.Show(at, 1.5f, Color.white, cam);

            var rootWith = with.Marker.GetComponentInParent<UiRoot>();
            Assert.Greater(rootWith.InsetLeft, 0, "the cut is really applied here");
            Assert.AreEqual(rootWith.Full, with.Marker.parent, "the marker is placed on the whole screen");
            Assert.AreEqual(without.Marker.anchoredPosition, with.Marker.anchoredPosition, "same art position");
            Assert.AreEqual(without.Marker.sizeDelta, with.Marker.sizeDelta);
            var scale = rootWith.Scale;
            var middle = (with.Marker.anchoredPosition.x + with.Marker.sizeDelta.x / 2f) * scale;   // art units from the screen's left edge, in real pixels
            Assert.AreEqual(viewport.x * W, middle, scale * 2f, "the bracket's middle is the ship's pixel");
        }

        [Test]
        public void OnAPhoneTheNameIsAsLargeAsTheHudsWordsAndTheBarsGrowAndADesktopGetsItsOwnBack()
        {
            camGo = new GameObject("test camera");
            var cam = camGo.AddComponent<Camera>();
            cam.transform.SetPositionAndRotation(new Vector3(0f, 50f, 0f), Quaternion.Euler(90f, 0f, 0f));
            cam.fieldOfView = 30f; cam.aspect = (float)W / H;
            var foe = new Combat.Sim.Fighter { Hp = 50, HpMax = 100, Shield = 10, ShieldMax = 20 };
            with = FightHud.Create(null);
            with.DrawThrough(cam, W, H, false);
            with.Show(Vector3.zero, 1.5f, Color.white, cam, "Wakeful hunter", foe);
            float name = with.Name.Size, bar = with.BarHeight;
            with.DrawThrough(cam, W, H, true);
            with.Show(Vector3.zero, 1.5f, Color.white, cam, "Wakeful hunter", foe);
            Assert.AreEqual(1.6f, with.Name.Size, 1e-4f, "the HUD's size on a phone (docs/design-system.md)");
            Assert.Greater(with.BarHeight, bar * 1.5f);
            Assert.AreEqual("WAKEFUL HUNTER", with.Name.Text.ToUpperInvariant(), "the words are there after the change");
            with.DrawThrough(cam, W, H, false);
            with.Show(Vector3.zero, 1.5f, Color.white, cam, "Wakeful hunter", foe);
            Assert.AreEqual(name, with.Name.Size, 1e-4f);
            Assert.AreEqual(bar, with.BarHeight, 1e-4f);
        }
    }
}
