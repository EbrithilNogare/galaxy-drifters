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
            Assert.That(ultra.Glow, Is.EqualTo("high"));
            Assert.That(ultra.Quality, Is.EqualTo("high"));
            Assert.That(g.Presets.Select(p => p.Aa + p.Quality + p.Glow).Distinct().Count(), Is.EqualTo(g.Presets.Length), "each preset is a mix of its own, else the keys could not tell them apart");
            for (var i = 1; i < g.Presets.Length; i++)
            {
                Assert.That(System.Array.IndexOf(GraphicsTuning.Qualities(), g.Presets[i].Quality), Is.GreaterThanOrEqualTo(System.Array.IndexOf(GraphicsTuning.Qualities(), g.Presets[i - 1].Quality)), "quality never goes down along the presets");
                Assert.That(System.Array.IndexOf(GraphicsTuning.Glows(), g.Presets[i].Glow), Is.GreaterThanOrEqualTo(System.Array.IndexOf(GraphicsTuning.Glows(), g.Presets[i - 1].Glow)), "glow never goes down along the presets");
            }
        }

        [Test]
        public void TheDataSaysADesktopGuiAboutThirtyPercentSmallerAndMsaaOnEveryDevice()
        {
            var g = GraphicsTuning.Of(AppSimTests.RepoData());
            Assert.That(g.DesktopUi, Is.InRange(0.65f, 0.75f), "25 to 35% smaller");
            var desktop = g.Named(g.PresetDesktop);
            var phone = g.Named(g.PresetPhone);
            Assert.That(desktop.Aa, Is.EqualTo("msaa4"));
            Assert.That(phone.Aa, Is.EqualTo("msaa2"), "cheaper on a phone");
            Assert.That(desktop.Quality, Is.EqualTo("high"));
            Assert.That(phone.Quality, Is.EqualTo("medium"));
            Assert.That(g.QualityScales["high"], Is.EqualTo(1f), "high is the screen's own resolution");
            Assert.That(g.QualityScales["low"], Is.LessThan(g.QualityScales["medium"]));
            Assert.That(g.UiSmall, Is.LessThan(1f));
            Assert.That(g.UiLarge, Is.GreaterThan(1f));
        }
    }
}
