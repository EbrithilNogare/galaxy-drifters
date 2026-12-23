using System.Linq;
using GD.App.View;
using GD.Core.View;
using GD.EditorTools;
using GD.UI;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace GD.Features.Hud.View.Tests
{
    /// <summary>The user, 2026-12-23: a menu window can be dragged aside; then there is no dim and the press beside it is the game's; closed and opened again it is in its usual place.</summary>
    public class WindowMoveTests
    {
        HudView hud;
        Camera cam;

        [SetUp]
        public void Open()
        {
            EditorSceneManager.OpenScene(ProjectSetup.BootScene);
            var root = Object.FindAnyObjectByType<GameRoot>();
            root.Show();
            root.Driver.Freeze();
            root.Driver.Step(1);
            hud = Object.FindAnyObjectByType<HudView>();
            hud.Draw();
            cam = Object.FindAnyObjectByType<GameCamera>().Camera;
        }

        [TearDown]
        public void Clean()
        {
            UiScale.Percent = UiScale.Normal;
            hud.Close();
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }

        RectTransform Window => (RectTransform)hud.FrameRoot.Art.Find("Notch");

        [TestCase(1920, 1080, false)] [TestCase(2340, 1080, true)]
        public void AWindowDraggedAsideHasNoDimAndComesBackToItsPlace(int w, int h, bool big)
        {
            hud.DrawThrough(cam, w, h, big);
            foreach (var id in new[] { "Settings", "Fit", "Lab", "Missions", "Trade", "Garage", "Map" })
            {
                hud.Open(id);
                Assert.IsNotNull(hud.FrameRoot.Full.Find("Dim"), id);
                Assert.IsNotNull(Window.Find("Button Close"), id + ": the cross");
                var usual = Window.anchoredPosition;
                var band = hud.Slots.HeaderBand.Value;
                hud.ScreenBar.Put(usual + new Vector2(-300, -120));
                Assert.IsTrue(hud.ScreenMoved, id);
                Assert.AreEqual(0, hud.FrameRoot.Full.childCount, id + ": nothing takes the press beside it");
                Assert.AreEqual(band.y + 120, hud.Slots.HeaderBand.Value.y, .5f, id + ": the warning line goes along");
                hud.Open(id);
                Assert.AreEqual(usual, Window.anchoredPosition, id + ": opened again");
                Assert.IsFalse(hud.ScreenMoved);
            }
            Window.Find("Button Close").GetComponent<Button>().onClick.Invoke();
            Assert.IsNull(hud.OpenScreen);
        }

        [TestCase(1920, 1080, false)] [TestCase(2340, 1080, true)]
        public void AWarningLineStandsInTheHeaderAlsoWhenTheMenuIsSmallerThanTheHud(int w, int h, bool big)
        {
            UiScale.Percent = 400;
            hud.DrawThrough(cam, w, h, big);
            hud.Open("Lab");
            Assert.Less(hud.FrameRoot.Scale, hud.Root.Scale, "the menu grows less than the HUD");
            Assert.AreEqual(hud.Root.Scale, hud.FrameRoot.HudScale, 1e-4f);
            var band = hud.Slots.HeaderBand.Value;
            var close = (RectTransform)Window.Find("Button Close");
            var top = -(Window.anchoredPosition.y + close.anchoredPosition.y) * hud.FrameRoot.Scale;
            Assert.AreEqual(top, band.y * hud.Root.Scale, 1f, "real pixels");
            Assert.Less(band.xMax * hud.Root.Scale, (Window.anchoredPosition.x + close.anchoredPosition.x) * hud.FrameRoot.Scale);
        }
    }
}
