using System.Linq;
using GD.App.Sim.Tests;
using GD.Features.Settings.Sim;
using NUnit.Framework;

namespace GD.Features.Settings.Tests
{
    /// <summary>Settings: the numbers of data/graphics.json are what the game starts a device with (the user, 2026-12-12: desktop GUI about 30% smaller, MSAA on).</summary>
    public class SettingsTests
    {
        /// <summary>The user, 2026-12-20: presets Low, Medium, High, Ultra and Custom; one sets anti-aliasing, quality and glow together.</summary>
        [Test]
        public void ThePresetsGoFromCheapToRichAndNoTwoAreTheSame()
        {
            var g = GraphicsTuning.Of(AppSimTests.RepoData());
            Assert.That(g.Presets.Select(p => p.Name), Is.EqualTo(new[] { "low", "medium", "high", "ultra" }));
            var low = g.Named("low"); var ultra = g.Named("ultra");
            Assert.That(low.Glow, Is.EqualTo("off"), "the cheapest has no glow");
            Assert.That(low.Aa, Is.EqualTo("off"));
            foreach (var p in g.Presets.Skip(1)) Assert.That(p.Glow, Is.EqualTo("on"), p.Name + ": glow is good or none");
            foreach (var kept in new[] { "low", "high", "on" }) Assert.That(GraphicsTuning.Today(kept, GraphicsTuning.Glows()), Is.EqualTo("on"), "a device that kept \"" + kept + "\"");
            Assert.That(GraphicsTuning.Today("off", GraphicsTuning.Glows()), Is.EqualTo("off"));
            Assert.That(ultra.Resolution, Is.EqualTo(100));
            Assert.That(g.Presets.Select(p => p.Aa + p.Resolution + p.Glow).Distinct().Count(), Is.EqualTo(g.Presets.Length), "each preset is a mix of its own, else the keys could not tell them apart");
            for (var i = 1; i < g.Presets.Length; i++)
            {
                Assert.That(g.Presets[i].Resolution, Is.GreaterThanOrEqualTo(g.Presets[i - 1].Resolution), "the resolution never goes down along the presets");
                Assert.That(g.Presets[i].Cost, Is.GreaterThanOrEqualTo(g.Presets[i - 1].Cost), "nor does the cost");
                Assert.That(System.Array.IndexOf(GraphicsTuning.Glows(), g.Presets[i].Glow), Is.GreaterThanOrEqualTo(System.Array.IndexOf(GraphicsTuning.Glows(), g.Presets[i - 1].Glow)), "glow never goes down along the presets");
            }
        }

        [Test]
        public void TheDataSaysAScaleFrom25To400PercentAndMsaaOnEveryDevice()
        {
            var g = GraphicsTuning.Of(AppSimTests.RepoData());
            Assert.That((g.UiLeast, g.UiMost), Is.EqualTo((25, 400)), "the user, 2026-12-23");
            Assert.That(g.DesktopUi, Is.EqualTo(0.66f), "100% is the 120% of before 2027-01-01");
            var desktop = g.Named(g.PresetDesktop);
            var phone = g.Named(g.PresetPhone);
            Assert.That(desktop.Aa, Is.EqualTo("msaa4"));
            Assert.That(phone.Aa, Is.EqualTo("msaa2"), "cheaper on a phone");
            Assert.That((desktop.Resolution, phone.Resolution), Is.EqualTo((100, 80)));
        }

        /// <summary>The quick test: the times are measured ones (out of a desktop card, 0.07 ms for 1280 x 720) or worked out from a card's speed against it.</summary>
        [TestCase(.078f, 1920, 1080, "ultra")]   // a fast desktop card
        [TestCase(.078f, 3840, 2160, "ultra")]
        [TestCase(1.7f, 1920, 1080, "ultra")]    // a good laptop without a card of its own
        [TestCase(1.7f, 3840, 2160, "low")]      // the same with a 4K screen
        [TestCase(2.8f, 2400, 1080, "medium")]   // a middling phone
        [TestCase(8.5f, 1920, 1080, "low")]      // an old laptop
        [TestCase(10.6f, 1280, 720, "low")]      // no graphics card at all
        public void TheQuickTestTakesTheRichestPresetTheDeviceDrawsInTime(float speed, int w, int h, string preset) =>
            Assert.That(GraphicsTuning.Of(AppSimTests.RepoData()).Best(speed, (long)w * h).Name, Is.EqualTo(preset));

        [Test]
        public void ATestThatCannotTellChoosesNothing() => Assert.That(GraphicsTuning.Of(AppSimTests.RepoData()).Best(-1f, 1920 * 1080), Is.Null);
    }
}
