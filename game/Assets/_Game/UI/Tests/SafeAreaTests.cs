using NUnit.Framework;
using UnityEngine;

namespace GD.UI.Tests
{
    /// <summary>A phone's cut-out and rounded corners (<c>Screen.safeArea</c>): the GUI keeps in from them by exactly that much, and where the safe area is the whole screen (web, desktop, a phone without a cut-out) nothing moves.</summary>
    public class SafeAreaTests
    {
        const int W = 2340, H = 1080;
        GameObject camGo;
        UiRoot root;

        [TearDown]
        public void Clean()
        {
            if (root) Object.DestroyImmediate(root.gameObject);
            if (camGo) Object.DestroyImmediate(camGo);
        }

        UiRoot Made()
        {
            camGo = new GameObject("test camera");
            root = UiRoot.Create("Test", 0, null, camGo.AddComponent<Camera>());
            return root;
        }

        [Test]
        public void ACutOnTheLeftIsTheInsetOnTheLeftAndNothingElse()
        {
            var inset = SafeInset.Of(W, H, new Rect(90f, 0f, W - 90f, H));
            Assert.AreEqual(90, inset.Left);
            Assert.AreEqual(0, inset.Top + inset.Right + inset.Bottom);
        }

        [Test]
        public void EveryEdgeIsRead_TheSafeAreaHasItsOriginAtTheBottomLeft()
        {
            var inset = SafeInset.Of(W, H, new Rect(90f, 21f, W - 90f - 44f, H - 21f - 30f));
            Assert.AreEqual((90, 30, 44, 21), (inset.Left, inset.Top, inset.Right, inset.Bottom));
        }

        [Test]
        public void AFullScreenSafeAreaIsNoInset() => Assert.IsTrue(SafeInset.Of(W, H, new Rect(0f, 0f, W, H)).IsNone);

        [Test]
        public void ANonsenseSafeAreaIsNotBelieved()
        {
            Assert.IsTrue(SafeInset.Of(W, H, new Rect(0f, 0f, 0f, 0f)).IsNone, "empty: Unity answers that before the screen is ready");
            Assert.IsTrue(SafeInset.Of(W, H, new Rect(1500f, 0f, 700f, H)).IsNone, "less than half of the screen");
        }

        [Test]
        public void OnlyACutOutInTheTopLeftCornerIsACornerCut()
        {
            var safe = new Rect(90f, 0f, W - 90f, H);
            Assert.IsFalse(SafeInset.Of(W, H, safe).CornerCut);
            Assert.IsFalse(SafeInset.Of(W, H, safe, new[] { new Rect(0f, 400f, 80f, 280f) }).CornerCut, "in the middle of the short side");
            Assert.IsFalse(SafeInset.Of(W, H, safe, new[] { new Rect(W - 80f, H - 80f, 60f, 60f) }).CornerCut, "in the right corner");
            Assert.IsTrue(SafeInset.Of(W, H, safe, new[] { new Rect(20f, H - 80f, 60f, 60f) }).CornerCut);
        }

        [Test]
        public void TheRootIsInsetByExactlyTheCut()
        {
            var r = Made();
            r.Apply(W, H, true, SafeInset.Of(W, H, new Rect(90f, 0f, W - 90f, H)));
            Assert.AreEqual(Mathf.CeilToInt(90f / r.Scale), r.InsetLeft, "90 px in art units, rounded in to the safe side");
            Assert.AreEqual(0, r.InsetTop + r.InsetRight + r.InsetBottom);
            Assert.AreEqual(new Vector2(r.InsetLeft, 0f), r.Art.anchoredPosition, "the Art starts at the cut");
            Assert.AreEqual(new Vector2(r.FullWidth - r.InsetLeft, r.FullHeight), r.Art.sizeDelta, "and ends at the screen's right edge");
            Assert.AreEqual(r.FullWidth - r.InsetLeft, r.Width);
            Assert.GreaterOrEqual(r.InsetLeft * r.Scale, 90f, "never under the cut");
            Assert.Less(r.InsetLeft * r.Scale, 90f + r.Scale, "and no more than one art pixel further in");
            Assert.AreEqual(Vector2.zero, r.Full.anchoredPosition, "the whole screen is still there");
            Assert.AreEqual(new Vector2(r.FullWidth, r.FullHeight), r.Full.sizeDelta);
            Assert.Less(r.Full.GetSiblingIndex(), r.Art.GetSiblingIndex(), "the GUI draws over what is on the whole screen");
        }

        [Test]
        public void ARotationFromLeftToRightMovesTheCutToTheOtherSide()
        {
            var r = Made();
            r.Apply(W, H, true, SafeInset.Of(W, H, new Rect(90f, 0f, W - 90f, H)));
            r.Apply(W, H, true, SafeInset.Of(W, H, new Rect(0f, 0f, W - 90f, H)));
            Assert.AreEqual(0, r.InsetLeft);
            Assert.AreEqual(Mathf.CeilToInt(90f / r.Scale), r.InsetRight);
            Assert.AreEqual(Vector2.zero, r.Art.anchoredPosition);
            Assert.AreEqual(r.FullWidth - r.InsetRight, r.Width);
        }

        [Test]
        public void AFullScreenSafeAreaLeavesTheWholeScreen()
        {
            var r = Made();
            r.Apply(W, H, true, SafeInset.Of(W, H, new Rect(0f, 0f, W, H)));
            Assert.AreEqual((int)(W / r.Scale), r.Width, "the width the GUI had before the safe area existed");
            Assert.AreEqual((int)(H / r.Scale), r.Height);
            Assert.AreEqual((r.FullWidth, r.FullHeight), (r.Width, r.Height));
            Assert.AreEqual(Vector2.zero, r.Art.anchoredPosition);
            Assert.AreEqual(new Vector2(r.Width, r.Height), r.Art.sizeDelta);
            Assert.AreEqual(0, r.InsetLeft + r.InsetTop + r.InsetRight + r.InsetBottom);
        }

        [Test]
        public void WithoutAnInsetArgumentTheRootIsAsItWasBefore()
        {
            var r = Made();
            r.Apply(1920, 1080, false);
            Assert.AreEqual((int)(1920 / r.Scale), r.Width);
            Assert.AreEqual(Vector2.zero, r.Art.anchoredPosition);
            Assert.AreEqual(0, r.InsetLeft + r.InsetTop + r.InsetRight + r.InsetBottom);
        }

        [Test]
        public void TheEditorAndEveryNonPhonePlatformAnswerNoInset() => Assert.IsTrue(SafeInset.Now(W, H).IsNone, "Application.isMobilePlatform is false here");
    }
}
