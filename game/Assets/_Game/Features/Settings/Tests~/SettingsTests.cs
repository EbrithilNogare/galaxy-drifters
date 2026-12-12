using GD.App.Sim.Tests;
using GD.Features.Settings.Sim;
using NUnit.Framework;

namespace GD.Features.Settings.Tests
{
    /// <summary>Settings: the numbers of data/graphics.json are what the game starts a device with (the user, 2026-12-12: desktop GUI about 30% smaller, MSAA on).</summary>
    public class SettingsTests
    {
        [Test]
        public void TheDataSaysADesktopGuiAboutThirtyPercentSmallerAndMsaaOnEveryDevice()
        {
            var g = GraphicsTuning.Of(AppSimTests.RepoData());
            Assert.That(g.DesktopUi, Is.InRange(0.65f, 0.75f), "25 to 35% smaller");
            Assert.That(g.AaDesktop, Is.EqualTo("msaa4"));
            Assert.That(g.AaPhone, Is.EqualTo("msaa2"), "cheaper on a phone");
            Assert.That(g.QualityScales["high"], Is.EqualTo(1f), "high is the screen's own resolution");
            Assert.That(g.QualityScales["low"], Is.LessThan(g.QualityScales["medium"]));
            Assert.That(g.UiSmall, Is.LessThan(1f));
            Assert.That(g.UiLarge, Is.GreaterThan(1f));
        }
    }
}
