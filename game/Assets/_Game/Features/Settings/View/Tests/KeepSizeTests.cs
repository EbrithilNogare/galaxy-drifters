using GD.UI;
using NUnit.Framework;
using UnityEngine;

namespace GD.Features.Settings.View.Tests
{
    /// <summary>A new UI scale is only tried until the player says to keep it: no answer brings the old one back.</summary>
    public class KeepSizeTests
    {
        [TearDown]
        public void Clean()
        {
            if (KeepSize.Open) KeepSize.Open.Back();
            UiScale.Percent = UiScale.Normal;
        }

        [Test]
        public void NobodyAnswersAndTheOldSizeIsBack()
        {
            KeepSize.Try(25, 10f);
            Assert.AreEqual(25, UiScale.Percent, "the new size shows at once");
            Assert.IsTrue(KeepSize.Open.Root.Fixed, "the question can be read at any size");
            KeepSize.Open.Count(Time.unscaledTime + 9f);
            Assert.AreEqual(25, UiScale.Percent);
            KeepSize.Open.Count(Time.unscaledTime + 11f);
            Assert.AreEqual(100, UiScale.Percent);
            Assert.IsFalse(KeepSize.Open);
        }

        [Test]
        public void KeptItStaysAndASecondTryStillGoesBackToTheSizeThatWasKept()
        {
            KeepSize.Try(150, 10f);
            KeepSize.Open.Keep();
            Assert.AreEqual(150, UiScale.Percent);
            KeepSize.Try(200, 10f); KeepSize.Try(300, 10f);
            KeepSize.Open.Back();
            Assert.AreEqual(150, UiScale.Percent);
            KeepSize.Try(150, 10f);
            Assert.IsFalse(KeepSize.Open, "the size in use asks nothing");
        }
    }
}
