using NUnit.Framework;
using UnityEngine;

namespace GD.UI.Tests
{
    /// <summary>The UI scale in percent: every step is a size of its own, and nothing grows further than its layout fits.</summary>
    public class UiScaleTests
    {
        GameObject camGo;
        UiRoot root;

        [SetUp] public void Make() => UiScale.Use(.66f);   // data/graphics.json desktopUi

        [TearDown]
        public void Clean()
        {
            UiScale.Use(1f); UiScale.Percent = UiScale.Normal;
            if (root) Object.DestroyImmediate(root.gameObject);
            if (camGo) Object.DestroyImmediate(camGo);
        }

        [TestCase(1920, 1080, false, 1.32f)] [TestCase(2560, 1440, false, 2f)] [TestCase(3840, 2160, false, 2.64f)] [TestCase(2340, 1080, true, 2f)]
        public void AHundredPercentIsAFifthMoreThanSmallWasOnADesktopAndNormalOnAPhone(int w, int h, bool phone, float scale) => Assert.AreEqual(scale, UiScale.Of(w, h, phone, 100), .001f);

        [TestCase(1920, 1080, false)] [TestCase(3840, 2160, false)] [TestCase(2340, 1080, true)] [TestCase(1334, 750, true)]
        public void EveryStepIsLargerUntilTheLayoutFillsTheScreenAndNoStepIsTooLarge(int w, int h, bool phone)
        {
            foreach (var least in new[] { UiScale.HudLeast(phone), UiScale.MenuLeast(phone) })
            {
                var last = 0f;
                var most = Mathf.Min(w / (float)least.w, h / (float)least.h);
                for (var p = 25; p <= 400; p += 5)
                {
                    var s = UiScale.Of(w, h, phone, p, least);
                    Assert.LessOrEqual(s, most + 1e-4f, p + "%");
                    if (s < most - 1e-4f) Assert.Greater(s, last, p + "%");
                    last = s;
                }
                Assert.AreEqual(most, last, 1e-4f, "400% is as large as it fits");
                Assert.AreEqual(UiScale.Whole(w, h, phone) / 4f, UiScale.Of(w, h, phone, 25, least), 1e-4f, "25% is a quarter, under one pixel too");
            }
        }

        [TestCase(0, 3840, 2160, false, 105)] [TestCase(1, 3840, 2160, false, 85)] [TestCase(2, 3840, 2160, false, 150)] [TestCase(3, 3840, 2160, false, 210)]
        [TestCase(0, 1920, 1080, false, 105)] [TestCase(2, 1920, 1080, false, 150)] [TestCase(0, 2340, 1080, true, 100)] [TestCase(2, 2340, 1080, true, 100)] [TestCase(3, 2340, 1080, true, 140)]
        public void AnOldChoiceStaysAsLargeAsItWas(int choice, int w, int h, bool phone, int percent) => Assert.AreEqual(percent, UiScale.FromChoice(choice, w, h, phone, 5));

        [TestCase(120, false, 100)] [TestCase(100, false, 85)] [TestCase(200, false, 165)] [TestCase(120, true, 120)]
        public void ASliderChoiceFromBeforeStaysAsLargeAsItWas(int before, bool phone, int percent) => Assert.AreEqual(percent, UiScale.FromBefore(before, phone, 5));

        [Test]
        public void AFixedRootStaysAtAHundredAndTheOthersFollow()
        {
            camGo = new GameObject("test camera");
            root = UiRoot.Create("Test", 0, null, camGo.AddComponent<Camera>());
            UiScale.Percent = 50;
            root.Apply(1920, 1080, false);
            Assert.AreEqual(.66f, root.Scale, 1e-4f);
            root.Fixed = true;
            Assert.AreEqual(1.32f, root.Scale, 1e-4f);
        }

        [Test]
        public void TheLayoutFitsIntoTheSafePartOfAPhone()
        {
            camGo = new GameObject("test camera");
            root = UiRoot.Create("Test", 0, null, camGo.AddComponent<Camera>());
            UiScale.Percent = 400;
            root.Least = UiScale.MenuLeast(true);
            root.Apply(2532, 1170, true, SafeInset.Of(2532, 1170, new Rect(141, 63, 2532 - 282, 1170 - 63)));
            Assert.GreaterOrEqual(root.Width, 972); Assert.GreaterOrEqual(root.Height, 447);   // whole units
        }
    }
}
