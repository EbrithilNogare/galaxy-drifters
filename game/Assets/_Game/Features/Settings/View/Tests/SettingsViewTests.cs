using GD.App.View;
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
            var hud = Game();
            hud.DrawThrough(Object.FindAnyObjectByType<Camera>(), 1920, 1080, false);
            var screen = Open(hud);
            foreach (var section in screen.Sections)
            {
                Key(hud, section).Button.onClick.Invoke();
                hud.Draw();
                Assert.AreEqual(section, screen.Chosen);
                Assert.IsTrue(Key(hud, section).On, section + ": its tab is lit");
                if (section != "Debug") Assert.IsFalse(screen.Scroll.Scrolls, section + ": everything fits, so the list does not scroll");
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
                    Assert.GreaterOrEqual(((RectTransform)b.transform).rect.height, min, $"{section}: {b.name}");
            }
            hud.Close();
        }
    }
}
