using System.Collections.Generic;
using System.Linq;
using System.Reflection;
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
    /// following a screen that opens or closes while the line shows; one line in a header, the highest ranked. On a phone a line in its own row
    /// touches nothing of the HUD: not the status panel, the lines under it, the menu keys or the map, nor another line.</summary>
    public class TopLineTests
    {
        /// <summary>The longest sentence a line says (data/jump.json noCrossing).</summary>
        const string Longest = "The hole pulls at your ship, but it knows no road through yet.";
        const int Top = 40;
        /// <summary>The longest line a mission puts under the status block (data/missions.json "do") and a long goal under it.</summary>
        const string Order = "Fly back and hand in the Iron at Earth Station", Goal = "200/200 Copper to Earth Station";
        static readonly (int w, int h)[] Phones = { (844, 390), (667, 375), (2340, 1080) };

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

        /// <summary>Puts other words on the mission's line and its first goal (the HUD's lines are readers: the test swaps them).</summary>
        static void Mission(HudView hud, string order, string goal)
        {
            var lines = (List<LineReader>)typeof(HudSlots).GetField("lines", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(hud.Slots);
            var at = Enumerable.Range(1, lines.Count - 1).First(hud.Slots.IsDetail) - 1;
            lines[at] = (sim, player) => order;
            lines[at + 1] = (sim, player) => goal;
            hud.Draw();
        }

        /// <summary>Everything the HUD draws at the top, read from what is on screen.</summary>
        static List<(string name, Rect at)> Drawn(HudView hud, int width, params string[] words)
        {
            var art = GameObject.Find("Hud/Hud").transform.Find("Art");
            var slots = hud.Slots;
            var all = new List<(string, Rect)> { ("status panel", Rect.MinMaxRect(slots.StatusLeft, 10, slots.StatusRight, slots.StatusBottom)),
                ("map", new Rect(MenuRow.MapX(width, true), MenuRow.Margin, MenuRow.MapWidth(true), MenuRow.MapSize(true))) };
            foreach (var id in new[] { "Trade", "Garage", "Fit", "Lab", "Missions", "Settings" })
            {
                var key = hud.MenuKey(id);
                if (key && key.gameObject.activeSelf) all.Add((id, new Rect(key.anchoredPosition.x, -key.anchoredPosition.y, key.sizeDelta.x, key.sizeDelta.y)));
            }
            foreach (var word in words)
            {
                var text = art.GetComponentsInChildren<UiText>().First(t => t.Text == UiFont.Normalize(word));
                var top = -((RectTransform)text.transform).anchoredPosition.y - UiFont.Cap * text.Size;
                all.Add((word, new Rect(slots.StatusLeft + 4, top, UiFont.Width(text.Text, text.Size), UiFont.Cap * text.Size)));
            }
            return all;
        }

        [Test]
        public void OnAPhoneALineCoversNothingOfTheHud()
        {
            var hud = Game();
            var cam = Object.FindAnyObjectByType<GameCamera>().Camera;
            foreach (var (w, h) in Phones)
            {
                hud.DrawThrough(cam, w, h, true);
                Mission(hud, Order, Goal);
                var ui = Canvas("Test phone", cam, w, h, true);
                var drawn = Drawn(hud, ui.Width, Order, Goal);
                var lines = new List<TopLine>();
                foreach (var row in new[] { Top, 64, TopLine.UnderStatus })
                {
                    var line = new TopLine(hud.Slots, ui, "Line " + row, row, 1);
                    foreach (var words in new[] { "Radiation eats your shield. Your HP is safe.", Longest })
                    {
                        line.Show(words, Palette.Amber);
                        var pill = Pill(line);
                        var at = $"{w}x{h} row {row} {pill} {words}";
                        foreach (var (name, rect) in drawn) Assert.IsFalse(pill.Overlaps(rect), at + " covers " + name + " " + rect);
                        Assert.That(pill.xMin >= 0 && pill.xMax <= ui.Width && pill.yMax <= ui.Height, at + " leaves the screen");
                        Assert.IsFalse(pill.Overlaps(new Rect(ui.Width / 2f - 28f, ui.Height / 2f - 28f, 56f, 56f)), at + " covers the ship");
                        foreach (var other in lines) Assert.IsFalse(pill.Overlaps(Pill(other)), at + " covers another line");
                    }
                    lines.Add(line);
                }
                foreach (var line in lines) line.Hide();
                Object.DestroyImmediate(ui.gameObject);
            }
        }

        /// <summary>On a low phone the row under the status panel is where the ship is: a line goes beside the ship, or up beside the panel, and one too long for that below the ship.</summary>
        [Test]
        public void OnALowPhoneALineGoesRoundTheShip()
        {
            var hud = Game();
            var cam = Object.FindAnyObjectByType<GameCamera>().Camera;
            hud.DrawThrough(cam, 844, 390, true);
            var ui = Canvas("Test phone", cam, 844, 390, true);
            var line = new TopLine(hud.Slots, ui, "Line", TopLine.UnderStatus, 1);
            Mission(hud, Order, Goal);
            var ship = new Rect(ui.Width / 2f - 28f, ui.Height / 2f - 28f, 56f, 56f);
            line.Show("Dark: you see little, and so do they.", Palette.Amber);
            Assert.AreEqual((float)TopLine.UnderStatus, Pill(line).y, "in its row");
            Assert.Greater(Pill(line).xMin, ship.xMax, "beside the ship");
            var lower = new TopLine(hud.Slots, ui, "Lower", 186, 1);
            lower.Show("Oolm: you are too bright. Go away.", Palette.Amber);
            Assert.Less(Pill(lower).yMax, ship.yMin, "its row is the ship's: up beside the status panel");
            lower.Hide();
            line.Show(Longest, Palette.Amber);
            Assert.Greater(Pill(line).yMin, ship.yMax, "too long for both: below the ship");
        }

        [Test]
        public void ALineStaysInItsRowWhereThereIsRoomAndDoesNotJumpBackForALetter()
        {
            var hud = Game();
            var cam = Object.FindAnyObjectByType<GameCamera>().Camera;
            hud.DrawThrough(cam, 844, 560, true);   // high enough that the row is well above the ship in the middle
            var ui = Canvas("Test phone", cam, 844, 560, true);
            var line = new TopLine(hud.Slots, ui, "Line", TopLine.UnderStatus, 1);
            Mission(hud, "", "");
            line.Show("Radiation eats your shield. Your HP is safe.", Palette.Amber);
            Assert.AreEqual((float)TopLine.UnderStatus, Pill(line).y, "no mission line: its row");
            Assert.AreEqual(ui.Width / 2f, Pill(line).center.x, 1f, "no mission line: the middle");
            Mission(hud, "Rest", "");
            Assert.AreEqual(ui.Width / 2f, Pill(line).center.x, 1f, "a short mission line far enough off: the middle");
            Mission(hud, Order, Goal);
            var words = "Radiation eats your shield";
            line.Show(words, Palette.Amber);
            Assert.AreEqual((float)TopLine.UnderStatus, Pill(line).y, "room beside the mission: its row");
            while (Pill(line).y <= TopLine.UnderStatus && words.Length < 120) line.Show(words += "m", Palette.Amber);
            var low = Pill(line).y;
            Assert.Greater(low, TopLine.UnderStatus, "too long for the row: under the mission");
            for (var i = 0; i < 10; i++)
            {
                line.Show(i % 2 == 0 ? words.Substring(0, words.Length - 1) : words, Palette.Amber);
                Assert.AreEqual(low, Pill(line).y, "a letter more or less: no jump");
            }
            Mission(hud, "", "");
            line.Show(words, Palette.Amber);
            Assert.AreEqual((float)TopLine.UnderStatus, Pill(line).y, "the mission gone: back in its row");
        }
    }
}
