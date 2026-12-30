using GD.App.View;
using GD.Core.View;
using GD.EditorTools;
using GD.UI;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace GD.Features.Hud.View.Tests
{
    /// <summary>The panel of a menu screen (<see cref="ScreenFrame"/>): full for a screen that wishes nothing, else the wished size cut to the full one, centred, then as high as the screen asks
    /// with the top edge and the width where they were; and where a warning line goes when the header of a narrow panel is too short for it.</summary>
    public class ScreenSizeTests
    {
        const string Longest = "The hole pulls at your ship, but it knows no road through yet.";

        [OneTimeSetUp]
        public void Bake() => Assert.IsEmpty(DataBake.Run(), "data/ has problems");

        [TearDown]
        public void Clean() => EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        static HudView Game(int width, int height, bool big)
        {
            EditorSceneManager.OpenScene(ProjectSetup.BootScene);
            var root = Object.FindAnyObjectByType<GameRoot>();
            root.Show();
            root.Driver.Freeze();
            root.Driver.Step(2);
            var hud = Object.FindAnyObjectByType<HudView>();
            hud.DrawThrough(Object.FindAnyObjectByType<GameCamera>().Camera, width, height, big);
            hud.Draw();
            return hud;
        }

        /// <summary>The panel in art units, x from the left and y from the top.</summary>
        static Rect Panel(HudView hud)
        {
            var card = (RectTransform)hud.FrameRoot.Art.Find("Notch");
            return new Rect(card.anchoredPosition.x, -card.anchoredPosition.y, card.sizeDelta.x, card.sizeDelta.y);
        }

        static Rect Full(HudView hud) => new Rect(20, 12, hud.FrameRoot.Width - 40, hud.FrameRoot.Height - 24);

        [TestCase(1920, 1080, false)]
        [TestCase(2340, 1080, true)]
        public void AScreenWithoutAWishKeepsTheFullPanel(int width, int height, bool big)
        {
            var hud = Game(width, height, big);
            foreach (var id in big ? new[] { "Lab", "Fit" } : new[] { "Fit" })   // a desktop's Lab is half (the next test)
            {
                hud.Open(id);
                Assert.AreEqual(Full(hud), Panel(hud), id);
                Assert.IsNull(hud.FrameRoot.GetComponentInChildren<ScreenPanel>(), id);
            }
            hud.Open("Missions");   // as high as the screen (its lists take less: MissionsTableTests); a desktop's is narrow like Trade
            Rect full = Full(hud), panel = Panel(hud);
            Assert.AreEqual(full.height, panel.height, "Missions");
            if (big) Assert.AreEqual(full, panel, "Missions"); else Assert.Less(panel.width, full.width * .9f, "Missions");
        }

        [Test]
        public void TheLabIsHalfTheScreenOnADesktopAndStandsInItsMiddle()
        {
            var hud = Game(1920, 1080, false);
            hud.Open("Lab");
            var panel = Panel(hud);
            var full = Full(hud);
            Assert.Less(panel.width, full.width * .9f);
            Assert.Less(panel.height, full.height * .9f);
            Assert.AreEqual(full.center.x, panel.center.x, 1f);
            Assert.AreEqual(full.center.y, panel.center.y, 1f);
        }

        [Test]
        public void EveryScreenHasItsOwnWallAndOneThatNamesNoneHasTheDefault()
        {
            var hud = Game(1920, 1080, false);
            MenuPattern Wall() => hud.FrameRoot.GetComponentInChildren<Backdrop>().Pattern;
            foreach (var (id, pattern) in new[] { ("Missions", MenuPattern.StarChart), ("Fit", MenuPattern.Blueprint), ("Lab", MenuPattern.AlienPages), ("Achievements", MenuPattern.Honeycomb) })
            {
                hud.Open(id);
                Assert.AreEqual(pattern, Wall(), id);
            }
            foreach (var (section, pattern) in new[] { ("Graphics", MenuPattern.Circuit), ("Account", MenuPattern.Circuit) })
            {
                ScreenRemote.Open("Settings", -1f, section);
                Assert.AreEqual(pattern, Wall(), section);
            }
            ScreenRemote.Open("Settings", -1f, "Graphics");   // the section is kept for the run
            hud.Slots.Screen("Test", (content, _) => { });
            hud.Open("Test");
            Assert.AreEqual(default(MenuPattern), Wall());
            Assert.IsFalse(hud.FrameRoot.GetComponentInChildren<Backdrop>().raycastTarget, "it takes no press");
        }

        [TestCase(1920, 1080, false)]
        [TestCase(2340, 1080, true)]
        public void APressBesideTheScreenOnAMenuKeyOpensThatScreenAndElsewhereCloses(int width, int height, bool big)
        {
            var hud = Game(width, height, big);
            var camera = Object.FindAnyObjectByType<GameCamera>().Camera;
            Vector2 On(string id)
            {
                var key = hud.MenuKey(id);
                return RectTransformUtility.WorldToScreenPoint(camera, key.TransformPoint(key.rect.center));
            }
            hud.Open("Settings");
            hud.PressOutside(On("Lab"), camera);
            Assert.AreEqual("Lab", hud.OpenScreen, "one press switches");
            hud.PressOutside(On("Fit"), camera);
            Assert.AreEqual("Fit", hud.OpenScreen);
            hud.PressOutside(On("Fit"), camera);
            Assert.IsNull(hud.OpenScreen, "the open screen's own key closes it");
            hud.Open("Settings");
            hud.PressOutside(new Vector2(-50f, -50f), camera);
            Assert.IsNull(hud.OpenScreen);
        }

        [TestCase(1920, 1080, false)]
        [TestCase(1800, 810, true)]
        public void AWishedSizeIsCutToTheFullPanelAndTheHeightFollowsWhatIsAsked(int width, int height, bool big)
        {
            var hud = Game(width, height, big);
            var wish = new Vector2(float.PositiveInfinity, float.PositiveInfinity);
            ScreenPanel panel = null;
            hud.Slots.Screen("Test", (content, _) => panel = content.GetComponent<ScreenPanel>(), _ => wish);

            hud.Open("Test");
            Assert.AreEqual(Full(hud), Panel(hud), "all of it wished: the full panel");
            var header = Full(hud).height - panel.Room - 12;
            Assert.AreEqual(panel.Room, panel.Fit(100000), "never higher than the full panel");
            Assert.AreEqual(Full(hud), Panel(hud));

            wish = new Vector2(5000, 100000);
            hud.Open("Test");
            Assert.AreEqual(Full(hud), Panel(hud), "larger than the screen: cut");

            wish = new Vector2(300, 200);
            hud.Open("Test");
            var first = Panel(hud);
            Assert.AreEqual(324, first.width);
            Assert.AreEqual(hud.FrameRoot.Width / 2f, first.center.x, 1f, "in the middle");
            Assert.AreEqual(hud.FrameRoot.Height / 2f, first.y + (header + 200 + 12) / 2f, 1f, "centred for the height it names");
            Assert.AreEqual(60, panel.Fit(60));
            Assert.AreEqual(new Rect(first.x, first.y, 324, header + 60 + 12), Panel(hud), "only the bottom edge moves");
            var room = panel.Room;
            Assert.AreEqual(room, panel.Fit(100000));
            Assert.LessOrEqual(Panel(hud).yMax, hud.FrameRoot.Height - 12, "on the screen");
        }

        [Test]
        public void ALineTooLongForANarrowHeaderStandsAboveThePanelOnlyWhenItHasRoomThere()
        {
            var hud = Game(1920, 1080, false);
            var cam = Object.FindAnyObjectByType<GameCamera>().Camera;
            var stand = 100f;
            hud.Slots.Screen("Test", (content, _) => { }, _ => new Vector2(440, stand));   // too narrow for the line between the title and the cross
            var ui = UiRoot.Create("Test lines", 8);
            ui.DrawThrough(cam);
            ui.Apply(1920, 1080, false);
            var line = new TopLine(hud.Slots, ui, "Line", 40, 1);
            line.Show(Longest, Palette.Amber);

            hud.Open("Test");
            var pill = (RectTransform)line.Holder.GetChild(line.Holder.childCount - 1);
            Assert.AreEqual(Vector2.zero, line.Holder.anchoredPosition, "its own row");
            Assert.LessOrEqual(-pill.anchoredPosition.y + pill.sizeDelta.y, Panel(hud).y, "above the panel, over no content");
            Assert.IsTrue(line.Holder.GetComponent<Canvas>().overrideSorting, "and over the dim");

            stand = 10000;   // the panel now reaches the top: no room above it
            hud.Open("Test");
            var band = hud.Slots.HeaderBand.Value;
            pill = (RectTransform)line.Holder.GetChild(line.Holder.childCount - 1);
            var at = line.Holder.anchoredPosition + pill.anchoredPosition;
            Assert.GreaterOrEqual(at.x, band.xMin, "in the header, made smaller");
            Assert.LessOrEqual(at.x + pill.sizeDelta.x, band.xMax);
            Assert.That(-at.y, Is.InRange(band.yMin, band.yMax));
            Object.DestroyImmediate(ui.gameObject);
        }
    }
}
