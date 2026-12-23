using NUnit.Framework;
using UnityEngine;

namespace GD.UI.Tests
{
    /// <summary>The notched look (decisions 2026-12-20): the frame's outline is chamfered and stepped, the key has two cut corners, and neither stretches its corners.</summary>
    public class NotchTests
    {
        static byte Alpha(Texture2D t, int x, int yFromTop) => t.GetPixel(x, t.height - 1 - yFromTop).a is var a ? (byte)(a * 255f) : (byte)0;

        [Test]
        public void ACutKeyHasItsTopLeftAndBottomRightCornersCutAndTheOtherTwoWhole()
        {
            var sprite = Frames.Cut(5, FrameStyle.Key);
            var t = sprite.texture;
            int w = t.width, k = Frames.TexelsPerUnit;
            Assert.AreEqual(new Vector4(6 * k, 6 * k, 6 * k, 6 * k), sprite.border, "the cut and a unit more are fixed");
            Assert.AreEqual(0, Alpha(t, 0, 0), "top left is cut");
            Assert.AreEqual(0, Alpha(t, w - 1, w - 1), "bottom right is cut");
            Assert.Greater(Alpha(t, w - 1, 0), 100, "top right is whole");
            Assert.Greater(Alpha(t, 0, w - 1), 100, "bottom left is whole");
            Assert.AreEqual(FrameStyle.Key.Fill.a, Alpha(t, w / 2, w / 2), 2, "the middle is the fill");
        }

        [Test]
        public void ANotchedFrameIsCutSteppedAndBoldAtItsCornersAndStretchesBetweenThem()
        {
            var size = Frames.NotchSmall;
            var sprite = Frames.Notch(size, FrameStyle.Glass);
            var t = sprite.texture;
            int k = Frames.TexelsPerUnit, w = t.width, h = t.height;
            var (across, down) = Frames.NotchBorder(size.c, size.j, size.g);
            Assert.AreEqual(new Vector4(across * k, down * k, across * k, down * k), sprite.border);
            Assert.AreEqual(0, Alpha(t, 0, 0), "the top left corner is cut");
            Assert.AreEqual(0, Alpha(t, w - 1, h - 1), "the bottom right corner is cut");
            Assert.AreEqual(0, Alpha(t, w - size.c * k - 2 * k, 0), "right of the step the top edge is lower: nothing above it");
            Assert.Greater(Alpha(t, w - size.j * k - 3 * size.g * k, 0), 60, "left of the step the top edge reaches the top");
            Assert.AreEqual(FrameStyle.Glass.Fill.a, Alpha(t, w / 2, h / 2), 2, "the middle is the fill");
            Assert.Greater(Alpha(t, 0, size.c * k + 8 * k), FrameStyle.Glass.Edge.a + 40, "the bold stroke at the top left is brighter than the plain edge");
            Assert.Greater(Alpha(t, w / 2, 2), 0, "the top edge line runs along the middle, the part that stretches");
        }

        [TestCase(false, 5)] [TestCase(true, 10)]
        public void EveryBoxHasCutCornersTwiceAsLargeOnAPhone(bool phone, int cut)
        {
            var camGo = new GameObject("test camera");
            var root = UiRoot.Create("Test", 0, null, camGo.AddComponent<Camera>());
            try
            {
                root.Apply(2340, 1080, phone);
                foreach (var made in new[] { Kit.Card(root.Art, 0, 0, 200, 100, 5), Kit.Cut(root.Art, 0, 0, 200, 100, 5), Kit.Button(root.Art, 0, 0, 200, 100, "Key", null).GetComponent<UnityEngine.UI.Image>() })
                    Assert.AreEqual((cut + 1) * Frames.TexelsPerUnit, made.sprite.border.x, made.name);
                Assert.AreEqual(4, Kit.CutOf(root.Art, 5, 100, phone ? 12 : 13), "a small box keeps a straight edge");
            }
            finally { Object.DestroyImmediate(root.gameObject); Object.DestroyImmediate(camGo); }
        }

        [Test]
        public void TheGlowRoundACutKeyHasTheKeysSliceBorder()
        {
            var glow = Frames.CutGlow(UiButton.Cut, UiButton.Reach, Palette.Holo);
            var b = (UiButton.Cut + UiButton.Reach + 1) * Frames.TexelsPerUnit;
            Assert.AreEqual(new Vector4(b, b, b, b), glow.border);
        }
    }
}
