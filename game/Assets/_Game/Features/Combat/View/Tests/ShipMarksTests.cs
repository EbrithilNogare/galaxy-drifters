using GD.Core.View;
using NUnit.Framework;
using UnityEngine;

namespace GD.Features.Combat.View.Tests
{
    /// <summary>The labels and the brackets live in the 3D scene: put on the ship's own spot, one size on the screen at any distance, bars only when asked for, larger words on a phone.</summary>
    public class ShipMarksTests
    {
        [Test]
        public void AThreatArrowStandsOnAnOvalClearOfTheCorners()
        {
            Assert.AreEqual(ThreatArrows.Across * 960f, ThreatArrows.Place(Vector2.right, 1920f, 1080f).x, 0.1f);
            Assert.AreEqual(-ThreatArrows.Up * 540f, ThreatArrows.Place(Vector2.down, 1920f, 1080f).y, 0.1f);
            for (var degrees = 0; degrees < 360; degrees += 3)
            {
                var way = new Vector2(Mathf.Cos(degrees * Mathf.Deg2Rad), Mathf.Sin(degrees * Mathf.Deg2Rad));
                var at = ThreatArrows.Place(way, 2340f, 1080f);
                Assert.Less(Vector2.Angle(way, at), 0.1f, "it points where it stands");
                Assert.IsFalse(Mathf.Abs(at.x) > 1170f - 580f && at.y > 540f - 360f, $"{degrees} degrees: under the status panel or the keys of a phone");
            }
        }

        const int W = 1920, H = 1080;
        GameObject camGo, home;
        Camera cam;
        ShipMarks marks;

        [SetUp]
        public void Make()
        {
            camGo = new GameObject("test camera");
            cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 30f; cam.aspect = (float)W / H;
            cam.transform.SetPositionAndRotation(new Vector3(0f, 50f, -20f), Quaternion.LookRotation(new Vector3(0f, -50f, 20f), Vector3.up));
            home = new GameObject("marks home");
            marks = ShipMarks.Create(home.transform);
            marks.Use(W, H, false);
        }

        [TearDown]
        public void Clean()
        {
            if (home) Object.DestroyImmediate(home);
            if (camGo) Object.DestroyImmediate(camGo);
            ShipLabels.Panels(new Rect[0]);
        }

        void Frame(System.Action draw) { marks.Begin(cam); draw(); marks.End(); }

        [Test]
        public void ALabelHangsAboveItsShipOnTheSameColumnAndKeepsOneSizeOnTheScreenWhateverTheDistance()
        {
            var near = new Vector3(3f, 0f, 2f);
            Frame(() => marks.Label(1, near, 2f, "Mining crew", "Passive", Color.white, -1f, 0f));
            var label = marks.LabelOf(1);
            Assert.IsTrue(label.Active);
            Assert.AreEqual("MINING CREW", label.Name);
            Assert.AreEqual("PASSIVE", label.Tag);
            var ship = cam.WorldToViewportPoint(near);
            var at = cam.WorldToViewportPoint(label.Position);
            Assert.AreEqual(ship.x, at.x, 2e-3f, "the same column as the ship: pushed toward the camera along the line, never sideways");
            Assert.Greater(at.y, ship.y, "above the ship");
            Assert.AreEqual(cam.transform.rotation.eulerAngles.x, label.Transform.rotation.eulerAngles.x, 1e-3f, "turned the way the camera looks");
            float Wide() => (cam.WorldToViewportPoint(label.Position + label.Transform.right * label.Transform.localScale.x * 100f).x - cam.WorldToViewportPoint(label.Position).x) * W;
            var first = Wide();
            cam.transform.position += cam.transform.forward * -40f;   // the camera zooms out
            Frame(() => marks.Label(1, near, 2f, "Mining crew", "Passive", Color.white, -1f, 0f));
            Assert.AreEqual(first, Wide(), first * .02f, "100 GUI units are as wide on the screen at any distance");
        }

        [Test]
        public void BarsShowOnlyWhenAskedForAndAShipOutOfViewHasNoLabel()
        {
            var at = new Vector3(0f, 0f, 0f);
            Frame(() => marks.Label(1, at, 2f, "Crew", "Hostile", Color.red, -1f, 0f));
            Assert.IsFalse(marks.LabelOf(1).BarsShown, "a ship that is not focused: name and tag only");
            Frame(() => marks.Label(1, at, 2f, "Crew", "Hostile", Color.red, .5f, 1f));
            Assert.IsTrue(marks.LabelOf(1).BarsShown, "the focused ship: bars too");
            Frame(() => marks.Label(2, new Vector3(900f, 0f, 0f), 2f, "Far", "Passive", Color.white, -1f, 0f));
            Assert.IsNull(marks.LabelOf(1), "a ship that was not asked for this frame is gone");
            Assert.IsNull(marks.LabelOf(2), "and one far off the screen is not drawn at all");
        }

        [Test]
        public void HpStandsOverTheShieldAsOnTheStatusPanelAndAloneWhenThereIsNoShield()
        {
            Frame(() => marks.Label(1, Vector3.zero, 2f, "Crew", "Hostile", Color.red, .5f, .5f));
            var label = marks.LabelOf(1);
            Assert.Greater(label.HpBar.anchoredPosition.y, label.ShieldBar.anchoredPosition.y, "HP first, the shield under it");
            var top = label.HpBar.anchoredPosition.y;
            Frame(() => marks.Label(1, Vector3.zero, 2f, "Crew", "Hostile", Color.red, .5f, -1f));
            Assert.IsFalse(label.ShieldBar.gameObject.activeSelf, "no shield: no bar for it");
            Assert.AreEqual(top, label.HpBar.anchoredPosition.y, "HP stays where it was");
        }

        [Test]
        public void WhereShipsFlyCloseTheLabelOnANeighboursHullTurnsFaintAndTheFocusedOneNever()
        {
            Vector3 low = Vector3.zero, high = new Vector3(0f, 0f, 3f);   // the upper ship flies where the lower one's words are
            void Both(Vector3 upper, bool focusLower) => Frame(() =>
            {
                marks.Label(1, low, 2f, "Crew", "Passive", Color.white, focusLower ? .5f : -1f, -1f);
                marks.Label(2, upper, 2f, "Crew", "Passive", Color.white, -1f, -1f);
            });
            Both(new Vector3(20f, 0f, 3f), false);
            Assert.AreEqual(1f, marks.LabelOf(1).Solid, "apart: both solid");
            Assert.AreEqual(1f, marks.LabelOf(2).Solid);
            Both(high, false);
            Assert.Less(marks.LabelOf(1).Solid, .7f, "it stands on the neighbour's hull");
            Assert.AreEqual(1f, marks.LabelOf(2).Solid, "the neighbour's own stands over everything: solid");
            Both(high, true);
            Assert.AreEqual(1f, marks.LabelOf(1).Solid, "the focused ship's label never fades");
            Frame(() => { marks.Label(1, low, 2f, "Crew", "Hostile", Color.white, -1f, -1f, 1f, Color.red); marks.Label(2, high, 2f, "Crew", "Passive", Color.white, -1f, -1f); });
            Assert.AreEqual(1f, marks.LabelOf(1).Solid, "nor one with the alert mark");
            Both(new Vector3(.3f, 0f, .1f), false);
            Assert.Less(marks.LabelOf(2).Solid, .5f, "words on words: the farther ship's give way");
            Assert.AreEqual(1f, marks.LabelOf(1).Solid, "and the nearer one's stay");
        }

        /// <summary>The user's phone, card #470: the status panel lies over the name of an enemy flying under it.</summary>
        [Test]
        public void ANameThatWouldStandBehindAPanelOfTheHudHangsUnderItsShip()
        {
            float Y(Vector3 at) => cam.WorldToViewportPoint(at).y;
            void One(Vector3 at, bool focus = false) => Frame(() => marks.Label(1, at, 2f, "Crew", "Hostile", Color.white, focus ? .5f : -1f, .5f));
            Vector3 On(float x, float y) { var ray = cam.ViewportPointToRay(new Vector3(x, y)); return ray.GetPoint(-ray.origin.y / ray.direction.y); }
            ShipLabels.Panels(new[] { new Rect(0f, .75f, .33f, .25f) });
            var under = On(.2f, .68f);
            One(under);
            Assert.IsTrue(marks.LabelOf(1).Under);
            Assert.Less(Y(marks.LabelOf(1).Position), Y(under), "it hangs under the ship");
            One(On(.6f, .68f));
            Assert.IsFalse(marks.LabelOf(1).Under, "beside the panel: over the ship as always");
            Assert.Greater(Y(marks.LabelOf(1).Position), .68f);
            One(On(.2f, .9f));
            Assert.IsFalse(marks.LabelOf(1).Under, "the whole ship is behind the panel: its name too");
            One(On(.2f, .9f), true);
            Assert.IsTrue(marks.LabelOf(1).Under, "but never the one you fight");
            Assert.Less(Y(marks.LabelOf(1).Position), .75f, "it hangs from the panel's edge");
            One(On(-.2f, 1.2f), true);
            Assert.Less(Y(marks.LabelOf(1).Position), .75f, "also when its ship has left the screen there");
            One(On(.2f, .3f));
            Assert.IsFalse(marks.LabelOf(1).Under, "far from the panel: over the ship again");
            ShipLabels.Panels(new[] { new Rect(0f, .75f, .33f, .25f), new Rect(0f, .715f, .3f, .02f), new Rect(0f, .67f, .3f, .02f) });   // two orders of missions close under the panel
            One(On(.2f, .9f), true);
            Assert.IsTrue(marks.LabelOf(1).Under);
            Assert.Less(Y(marks.LabelOf(1).Position), .67f, "past the lines under the panel too");
            for (var i = 0; i < 40; i++)
            {
                One(On(.2f, .66f + .0004f * (i % 2)));
                Assert.IsTrue(marks.LabelOf(1).Under, "a trembling ship: no flicker");
            }
        }

        [Test]
        public void ANameOnYourOwnShipTurnsFaintAndTheOneYouFightNever()
        {
            void One(Vector3 own, bool focus) => Frame(() => { marks.Label(1, Vector3.zero, 2f, "Crew", "Hostile", Color.white, focus ? .5f : -1f, -1f); marks.Own(own, 2f); });
            One(new Vector3(20f, 0f, 3f), false);
            Assert.AreEqual(1f, marks.LabelOf(1).Solid, "your ship is elsewhere");
            One(new Vector3(0f, 0f, 3f), false);
            Assert.Less(marks.LabelOf(1).Solid, .7f, "the name stands on your ship");
            One(new Vector3(0f, 0f, 3f), true);
            Assert.AreEqual(1f, marks.LabelOf(1).Solid, "the one you fight");
        }

        [Test]
        public void TheAlertMarkSitsOnTheLabelWhileAskedForAndAShipWithNoTagHasNoTagLine()
        {
            Frame(() => marks.Label(1, Vector3.zero, 2f, "Crew", "Passive", Color.white, -1f, 0f, 1f, Color.red));
            Assert.IsTrue(marks.LabelOf(1).AlertShown, "the mark shows");
            Assert.IsFalse(marks.LabelOf(1).BarsShown, "and it is not the bars");
            Frame(() => marks.Label(1, Vector3.zero, 2f, "Crew", "Passive", Color.white, -1f, 0f));
            Assert.IsFalse(marks.LabelOf(1).AlertShown, "asked for no more: gone");
            Frame(() => marks.Label(1, Vector3.zero, 2f, "Crew", null, Color.white, -1f, 0f));
            Assert.IsEmpty(marks.LabelOf(1).Tag, "no tag: the name alone");
        }

        [Test]
        public void AShipsReachIsTheSameWhicheverWayItTurns()
        {
            var ship = new GameObject("reach test ship");
            var hull = GameObject.CreatePrimitive(PrimitiveType.Cube);
            hull.transform.SetParent(ship.transform, false);
            hull.transform.localScale = new Vector3(8f, 1f, 2f);
            try
            {
                var straight = ShipLabels.RadiusOf(ship.transform);
                ship.transform.rotation = Quaternion.Euler(0f, 45f, 0f);
                var turned = ShipLabels.RadiusOf(ship.transform);
                Assert.AreEqual(straight, turned, 1e-3f, "the label clears the hull at every heading");
                Assert.GreaterOrEqual(straight, 4f, "at least the half length");
            }
            finally { Object.DestroyImmediate(ship); }
        }

        [Test]
        public void TheBracketsFollowTheFocusAndGoWhenNothingIs()
        {
            Frame(() => marks.Marker(new Vector3(1f, 0f, 1f), 2f, Color.green));
            Assert.IsTrue(marks.MarkerShown);
            var ship = cam.WorldToViewportPoint(new Vector3(1f, 0f, 1f));
            var at = cam.WorldToViewportPoint(marks.Brackets.Position);
            Assert.AreEqual(ship.x, at.x, 2e-3f); Assert.AreEqual(ship.y, at.y, 2e-3f);
            Frame(() => { });
            Assert.IsFalse(marks.MarkerShown);
        }

        [Test]
        public void OnAPhoneTheNameIsAsLargeAsTheHudsWordsAndADesktopGetsItsOwnBack()
        {
            Frame(() => marks.Label(1, Vector3.zero, 2f, "Crew", "Passive", Color.white, .5f, .5f));
            float name = marks.LabelOf(1).NameText.Size, bar = marks.LabelOf(1).BarHeight;
            marks.Use(2532, 1170, true);
            Frame(() => marks.Label(1, Vector3.zero, 2f, "Crew", "Passive", Color.white, .5f, .5f));
            Assert.AreEqual(1.6f, marks.LabelOf(1).NameText.Size, 1e-4f, "the HUD's size on a phone (docs/design-system.md)");
            Assert.Greater(marks.LabelOf(1).BarHeight, bar * 1.5f);
            marks.Use(W, H, false);
            Frame(() => marks.Label(1, Vector3.zero, 2f, "Crew", "Passive", Color.white, .5f, .5f));
            Assert.AreEqual(name, marks.LabelOf(1).NameText.Size, 1e-4f);
        }
    }
}
