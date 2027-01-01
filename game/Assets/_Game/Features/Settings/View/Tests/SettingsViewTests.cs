using GD.App.View;
using GD.Core.View;
using GD.Features.Settings.Sim;
using GD.EditorTools;
using GD.Features.Hud.Sim;
using GD.Features.Hud.View;
using GD.UI;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace GD.Features.Settings.View.Tests
{
    /// <summary>The Settings screen on the real game (decisions 2026-12-13 "Settings are one level"): its sections are tabs along the top, a pressed choice lights at once without the screen being made again,
    /// a section that fits its page does not scroll, and on a phone every key is a finger high.</summary>
    public class SettingsViewTests
    {
        [OneTimeSetUp]
        public void Bake() => Assert.IsEmpty(DataBake.Run(), "data/ has problems");

        [TearDown]
        public void Clean() => EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        static HudView Game()
        {
            EditorSceneManager.OpenScene(ProjectSetup.BootScene);
            var root = Object.FindAnyObjectByType<GameRoot>();
            root.Show();
            root.Driver.Freeze();
            root.Driver.Step(2);
            foreach (var sol in Object.FindObjectsByType<GD.Features.Sol.View.SolView>(FindObjectsSortMode.None)) sol.Draw();
            var hud = Object.FindAnyObjectByType<HudView>();
            hud.Draw();
            return hud;
        }

        static SettingsScreen Open(HudView hud)
        {
            hud.Open(SettingsView.ScreenId);
            return hud.FrameRoot.GetComponentInChildren<SettingsScreen>();
        }

        static UiButton Key(HudView hud, string name)
        {
            foreach (var b in hud.FrameRoot.GetComponentsInChildren<UiButton>(true)) if (b.name == "Button " + name) return b;
            Assert.Fail("no key " + name);
            return null;
        }

        /// <summary>The user, 2026-12-20: a preset sets anti-aliasing and glow at once; a change of one of them alone is the preset that matches, or Custom (-1). 2027-01-01: the resolution is the player's own, no preset touches it.</summary>
        [Test]
        public void APresetSetsBothChoicesAtOnceAndLeavesTheResolutionAlone()
        {
            var g = GraphicsTuning.Of(GameData.Load());
            GraphicsPrefs.Start(g, false);
            var names = GraphicsPrefs.PresetNames();
            Assert.AreEqual(g.PresetDesktop, names[GraphicsPrefs.Preset()], "a desktop starts on the preset of the data");
            GraphicsPrefs.Start(g, true);
            Assert.AreEqual(g.PresetPhone, names[GraphicsPrefs.Preset()], "a phone on its own");
            Assert.AreEqual(100, GraphicsPrefs.Resolution, "on every device");
            GraphicsPrefs.SetResolution(75);
            GraphicsPrefs.SetPreset(0);
            Assert.AreEqual((GraphicsPrefs.Aa.Off, 75, GlowLevel.Off), (GraphicsPrefs.AntiAliasing, GraphicsPrefs.Resolution, GraphicsPrefs.Glow), "Low, and the resolution stays");
            GraphicsPrefs.Set(GlowLevel.On);
            Assert.AreEqual(-1, GraphicsPrefs.Preset(), "one switch away from Low is Custom");
            GraphicsPrefs.Set(GlowLevel.Off);
            Assert.AreEqual(0, GraphicsPrefs.Preset(), "and back is Low again");
            GraphicsPrefs.SetPreset(names.Length - 1);
            Assert.AreEqual((GraphicsPrefs.Aa.Msaa4, 75, GlowLevel.On), (GraphicsPrefs.AntiAliasing, GraphicsPrefs.Resolution, GraphicsPrefs.Glow), "High");
            GraphicsPrefs.Set(GraphicsPrefs.Aa.Fxaa);
            Assert.AreEqual(-1, GraphicsPrefs.Preset(), "FXAA with the rest of High is nobody's preset");
            GraphicsPrefs.SetPreset(names.Length - 1);
            GraphicsPrefs.SetDust(2); GraphicsPrefs.SetLimit(0); GraphicsPrefs.SetResolution(100);
            Assert.AreEqual(names.Length - 1, GraphicsPrefs.Preset(), "dust, the frame limit and the resolution are no part of a preset");
            GraphicsPrefs.Start(g, false);
        }

        [Test]
        public void AChoiceLightsAtOnceAndTheScreenIsNotMadeAgain()
        {
            var hud = Game();
            hud.DrawThrough(Object.FindAnyObjectByType<Camera>(), 1920, 1080, false);
            var screen = Open(hud);
            Assert.AreEqual(SettingsScreen.Graphics, screen.Chosen);
            var fxaa = Key(hud, "FXAA");
            var off = Key(hud, "Off");
            fxaa.Button.onClick.Invoke();
            Assert.IsTrue(fxaa.On, "the key pressed is lit at once");
            Assert.IsFalse(off.On);
            Assert.IsTrue(fxaa, "the same key: the screen was not made again");
            off.Button.onClick.Invoke();
            Assert.IsTrue(off.On);
            hud.Close();
        }

        [Test]
        public void TheSectionsAreTabsAndASectionThatFitsDoesNotScroll()
        {
            const string Long = "Long test page";
            SettingsSections.Add(Long, Long, (content, big) => Kit.Rect("Words", content, 0, 0, 100, 3000));   // no page of the game is this long now: the list and its bar still have to work
            try
            {
                var hud = Game();
                hud.DrawThrough(Object.FindAnyObjectByType<Camera>(), 1920, 1080, false);
                var screen = Open(hud);
                var scrolled = false;
                foreach (var section in screen.Sections)
                {
                    Key(hud, section).Button.onClick.Invoke();
                    hud.Draw();
                    Assert.AreEqual(section, screen.Chosen);
                    Assert.IsTrue(Key(hud, section).On, section + ": its tab is lit");
                    if (section == "Graphics") Assert.IsTrue(!screen.Scroll.Track || !screen.Scroll.Track.gameObject.activeSelf, "no bar on a list that fits");
                    if (section != "Debug" && section != Long) Assert.IsFalse(screen.Scroll.Scrolls, section + ": everything fits, so the list does not scroll");
                    if (!screen.Scroll.Scrolls) continue;
                    scrolled |= section == Long;
                    var bar = screen.Scroll.Track;
                    Assert.IsTrue(bar.gameObject.activeSelf, "a list that scrolls shows its bar");
                    Canvas.ForceUpdateCanvases();
                    foreach (var part in bar.GetComponentsInChildren<CanvasRenderer>()) Assert.IsFalse(part.hasRectClipping || part.cull, part.name + " is outside the list's mask and is not cut by it");
                    Assert.GreaterOrEqual(bar.anchoredPosition.x - bar.sizeDelta.x, 0f, "right of the list: it covers nothing");
                    var top = screen.Scroll.Thumb.anchoredPosition.y;
                    screen.Scroll.Content.anchoredPosition = new Vector2(0, screen.Scroll.Content.sizeDelta.y - screen.Scroll.Viewport.rect.height);
                    screen.Scroll.Draw();
                    Assert.Less(screen.Scroll.Thumb.anchoredPosition.y, top, "the thumb goes down with the list");
                    Assert.AreEqual(bar.sizeDelta.y, screen.Scroll.Thumb.sizeDelta.y - screen.Scroll.Thumb.anchoredPosition.y, 1f, "and ends at the foot of the track");
                }
                Assert.IsTrue(scrolled, "the long page scrolls and shows its bar");
                hud.Close();
            }
            finally { SettingsSections.Remove(Long); }
        }

        /// <summary>The panel in art units, x from the left and y from the top.</summary>
        static Rect Panel(HudView hud)
        {
            var card = (RectTransform)hud.FrameRoot.Art.Find("Notch");
            return new Rect(card.anchoredPosition.x, -card.anchoredPosition.y, card.sizeDelta.x, card.sizeDelta.y);
        }

        [TestCase(1920, 1080, false)]
        [TestCase(2340, 1080, true)]
        public void TheTopEdgeAndTheWidthStayWhenTheSectionChangesAndTheHeightFollowsIt(int width, int height, bool big)
        {
            var hud = Game();
            hud.DrawThrough(Object.FindAnyObjectByType<Camera>(), width, height, big);
            var screen = Open(hud);
            screen.Show(SettingsScreen.Graphics);
            var first = Panel(hud);
            var full = hud.FrameRoot.Width - 40f;
            Assert.AreEqual(big ? full : SettingsScreen.Width + 24, first.width, "a phone keeps the full width");
            var heights = new System.Collections.Generic.HashSet<float>();
            foreach (var section in screen.Sections)
            {
                Key(hud, section).Button.onClick.Invoke();
                var now = Panel(hud);   // at once: no frame with the size of the section before
                hud.Draw();
                Assert.AreEqual(now, Panel(hud), section + ": and it stays");
                Assert.AreEqual((first.x, first.y, first.width), (now.x, now.y, now.width), section);
                Assert.LessOrEqual(now.yMax, hud.FrameRoot.Height - 12, section + ": on the screen");
                heights.Add(now.height);
            }
            Assert.Greater(heights.Count, 1, "the panel is as high as the section");
            var last = screen.Chosen;
            var size = Panel(hud);
            hud.Close();
            screen = Open(hud);
            Assert.AreEqual(last, screen.Chosen);
            Assert.AreEqual(size, Panel(hud), "opening again shows the last section at its size");
            screen.Show(SettingsScreen.Graphics);
            hud.Close();
        }

        [TestCase(844, 390)]   // the tightest phone: one unit is one pixel
        [TestCase(2340, 1080)]
        public void OnAPhoneTheRowOfTabsEndsInsideThePage(int width, int height)
        {
            var hud = Game();
            hud.DrawThrough(Object.FindAnyObjectByType<Camera>(), width, height, true);
            var screen = Open(hud);
            var page = (RectTransform)screen.transform;
            foreach (var section in screen.Sections)
            {
                var tab = (RectTransform)Key(hud, section).transform;
                Assert.LessOrEqual(tab.anchoredPosition.x + tab.sizeDelta.x, page.sizeDelta.x, section);
            }
            hud.Close();
        }

        [Test]
        public void OnAPhoneEveryKeyOfEverySectionIsAtLeastThePhoneTapHeightHigh()
        {
            var hud = Game();
            var min = HudTuning.Of(GameData.Load()).PhoneTapMin;
            hud.DrawThrough(Object.FindAnyObjectByType<Camera>(), 2340, 1080, true);
            var screen = Open(hud);
            foreach (var section in screen.Sections)
            {
                screen.Show(section);
                hud.Draw();
                foreach (var b in hud.FrameRoot.GetComponentsInChildren<Button>(true))
                    Assert.GreaterOrEqual(((RectTransform)(b.transform.Find("Reach") ?? b.transform)).rect.height, min, $"{section}: {b.name}");   // what takes the press may be larger than the drawing
            }
            hud.Close();
        }

        [Test]
        public void TheFpsNumberCountsHalfASecondOfFramesAndGoesWhenSwitchedOff()
        {
            FpsCounter.Show(true);
            var counter = Object.FindAnyObjectByType<FpsCounter>();
            for (var i = 0; i < 30; i++) counter.Count(1f / 60f);
            Assert.AreEqual("60 FPS", FpsCounter.Text);
            FpsCounter.Show(false);
            Assert.IsNull(FpsCounter.Text);
        }
    }
}
