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
    /// <summary>The warning lines at the top (Core.View's <see cref="TopLine"/>): in their own row with no screen open; with a menu screen open centred in its header, between the title and the Close key, above the screen,
    /// following a screen that opens or closes while the line shows; one line in a header, the highest ranked.</summary>
    public class TopLineTests
    {
        /// <summary>The longest sentence a line says (data/jump.json noCrossing).</summary>
        const string Longest = "The hole pulls at your ship, but it knows no road through yet.";
        const int Top = 40;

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
            var hud = Object.FindAnyObjectByType<HudView>();
            hud.Draw();
            return hud;
        }

        static UiRoot Canvas(string name, Camera cam, int w, int h, bool big)
        {
            var ui = UiRoot.Create(name, 8);
            ui.DrawThrough(cam);
            ui.Apply(w, h, big);
            return ui;
        }

        /// <summary>The pill of a line in art units, x from the left and y from the top.</summary>
        static Rect Pill(TopLine line)
        {
            var pill = (RectTransform)line.Holder.GetChild(line.Holder.childCount - 1);
            var at = line.Holder.anchoredPosition + pill.anchoredPosition;
            return new Rect(at.x, -at.y, pill.sizeDelta.x, pill.sizeDelta.y);
        }

        static float Left(Transform t, Transform art)
        {
            var x = 0f;
            for (; t && t != art; t = t.parent) x += ((RectTransform)t).anchoredPosition.x;
            return x;
        }

        [Test]
        public void ALineStandsInItsRowAndWithAScreenOpenInItsHeaderBetweenTheTitleAndTheKey()
        {
            var hud = Game();
            var cam = Object.FindAnyObjectByType<GameCamera>().Camera;
            foreach (var (w, h, big) in new[] { (1920, 1080, false), (2532, 1170, true), (2340, 1080, true) })
            {
                hud.DrawThrough(cam, w, h, big);
                var ui = Canvas("Test line", cam, w, h, big);
                var line = new TopLine(hud.Slots, ui, "Line", Top, 1);
                line.Show(Longest, Palette.Amber);
                var free = Pill(line);
                Assert.AreEqual(Top, free.y, "no screen: its own row");
                Assert.AreEqual(ui.Width / 2f, free.center.x, 1f, "no screen: the middle");
                foreach (var screen in new[] { "Fit", "Lab", "Missions", "Map", "Settings", "Achievements" })
                {
                    hud.Open(screen);   // the line shows already: it follows
                    var at = $"{screen} {w}x{h}";
                    var art = hud.FrameRoot.Art;
                    var key = art.GetComponentsInChildren<Button>().First(b => b.name == "Button Close" || b.name == "Button Fly").transform as RectTransform;
                    var title = key.parent.GetComponentsInChildren<UiText>().First(t => t.transform.parent == key.parent && t.Size == 2);   // beside the key, on the panel itself
                    var titleEnd = Left(title.transform, art) + UiFont.Width(title.Text, 2);
                    var pill = Pill(line);
                    Assert.Greater(pill.xMin, titleEnd, at + ": right of the title");
                    Assert.Less(pill.xMax, Left(key, art), at + ": left of the key");
                    var keyTop = -(key.anchoredPosition.y + ((RectTransform)key.parent).anchoredPosition.y);
                    Assert.GreaterOrEqual(pill.yMin, keyTop, at + ": in the header");
                    Assert.LessOrEqual(pill.yMax, keyTop + key.sizeDelta.y, at + ": in the header");
                    var canvas = line.Holder.GetComponent<Canvas>();
                    Assert.IsTrue(canvas && canvas.overrideSorting && canvas.sortingOrder > hud.FrameRoot.Canvas.sortingOrder, at + ": above the screen");
                    Assert.IsTrue(line.Shown, at);
                }
                hud.Close();
                Assert.AreEqual(free, Pill(line), "closed: back where it was");
                Assert.IsFalse(line.Holder.GetComponent<Canvas>().overrideSorting, "closed: in its own canvas again");
                line.Hide();
                Assert.IsFalse(line.Shown);
                Object.DestroyImmediate(ui.gameObject);
            }
        }

        [Test]
        public void AHeaderHoldsOneLineTheHighestRankedAndALineTooLongIsMadeSmaller()
        {
            var hud = Game();
            var cam = Object.FindAnyObjectByType<GameCamera>().Camera;
            hud.DrawThrough(cam, 1920, 1080, false);
            var ui = Canvas("Test lines", cam, 1920, 1080, false);
            var low = new TopLine(hud.Slots, ui, "Low", Top, 1);
            var high = new TopLine(hud.Slots, ui, "High", Top + 30, 4);
            low.Show("Edge of the system: asteroids beyond", Palette.Amber);
            high.Show(Longest + " " + Longest + " " + Longest, Palette.Bad);
            Assert.IsTrue(low.Shown && high.Shown, "no screen: each in its own row");
            hud.Open("Lab");
            Assert.That((low.Shown, high.Shown), Is.EqualTo((false, true)));
            var band = hud.Slots.HeaderBand.Value;
            var pill = Pill(high);
            Assert.That(pill.xMin, Is.GreaterThanOrEqualTo(band.xMin));
            Assert.That(pill.xMax, Is.LessThanOrEqualTo(band.xMax));
            high.Hide();
            Assert.IsTrue(low.Shown, "the higher one gone, the other shows");
            hud.Close();
            Assert.IsNull(hud.Slots.HeaderBand);
        }
    }
}
