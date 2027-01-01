using System.Collections.Generic;
using System.Linq;
using GD.App.Sim;
using GD.App.View;
using GD.Core.View;
using GD.EditorTools;
using GD.Features.Guide.Editor;
using GD.Features.Guide.Sim;
using GD.Features.Hud.Sim;
using GD.Features.Hud.View;
using GD.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace GD.Features.Guide.View.Tests
{
    /// <summary>The cheat sheet on the real game: every page on a desktop and on the smallest phone keeps its words in their room, every key can be hit, every picture has its model; and the ways in and back.</summary>
    public class GuideScreenTests
    {
        GameRoot root;
        HudView hud;

        [OneTimeSetUp]
        public void Bake() => Assert.IsEmpty(DataBake.Run(), "data/ has problems");

        [SetUp]
        public void Game()
        {
            EditorSceneManager.OpenScene(ProjectSetup.BootScene);
            root = Object.FindAnyObjectByType<GameRoot>();
            root.Show();
            root.Driver.Freeze();
            root.Driver.Step(2);
            hud = Object.FindAnyObjectByType<HudView>();
            hud.Draw();
        }

        [TearDown]
        public void Clean()
        {
            hud.Close();
            ShipPicture.FreeAll();
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }

        void Size(int w, int h, bool big)
        {
            hud.DrawThrough(Object.FindAnyObjectByType<GameCamera>().Camera, w, h, big);
            hud.Draw();
        }

        GuideScreen Sheet => hud.FrameRoot.GetComponentInChildren<GuideScreen>();

        /// <summary>As a pilot who has been everywhere sees it.</summary>
        void MeetAll() => GuideView.Start(new ViewContext(root.Driver, Object.FindAnyObjectByType<GameCamera>(), root.Bodies, GameData.Load(), 1, null, hud.Slots) { OpenScreen = hud.Open }, new Met(GameData.Load(), null, true));

        static Rect In(RectTransform room, RectTransform part)
        {
            var c = new Vector3[4];
            part.GetWorldCorners(c);
            Vector2 a = room.InverseTransformPoint(c[0]), b = room.InverseTransformPoint(c[2]);
            return Rect.MinMaxRect(a.x, a.y, b.x, b.y);
        }

        [TestCase(1920, 1080, false, true)]
        [TestCase(1920, 1080, false, false)]
        [TestCase(844, 390, true, true)]
        [TestCase(844, 390, true, false)]
        public void EveryPageKeepsItsWordsInTheirRoom(int w, int h, bool big, bool everywhere)
        {
            Size(w, h, big);
            if (everywhere) MeetAll();
            hud.Slots.Explain(null);
            var tap = HudTuning.Of(GameData.Load()).PhoneTapMin;
            using (ShipPicture.Undrawn())
                foreach (var sheet in Sheet.Sheets)
                {
                    Sheet.Show(sheet.Id);
                    var screen = Sheet;
                    Assert.AreEqual(sheet.Id, screen.Shown);
                    var page = screen.Page;
                    Assert.IsEmpty(page.GetComponentsInChildren<UiScroll>(true), sheet.Id + ": the right side never scrolls");
                    var words = page.GetComponentsInChildren<UiText>().Where(t => t.transform.parent == page && t.Text.Length > 0).ToList();
                    Assert.IsNotEmpty(words, sheet.Id);
                    var lines = new List<Rect>();
                    foreach (var t in words)
                    {
                        var r = In(page, (RectTransform)t.transform);
                        var line = new Rect(r.x, r.center.y, t.Width, UiFont.Cap * t.Size);   // the capitals stand on the rect's middle
                        Assert.That(line.xMin >= page.rect.xMin && line.xMax <= page.rect.xMax && line.yMin >= page.rect.yMin + 3f && line.yMax <= page.rect.yMax, $"{sheet.Id}: \"{t.Text}\" leaves the page: {line} in {page.rect}");
                        foreach (var other in lines) Assert.IsFalse(other.Overlaps(line), $"{sheet.Id}: \"{t.Text}\" lies on another line");
                        lines.Add(line);
                        Assert.That(t.Text, Does.Not.Contain("{"), sheet.Id);
                        if (big) Assert.GreaterOrEqual(t.Size, 1.8f - .001f, $"{sheet.Id}: \"{t.Text}\" is too small for a phone");
                    }
                    var picture = page.Find("Picture") as RectTransform;
                    if (picture)
                    {
                        var box = In(page, picture);
                        Assert.Greater(box.height, page.rect.height * .36f, sheet.Id + ": the picture is the largest thing");
                        foreach (var line in lines) Assert.IsFalse(box.Overlaps(line), sheet.Id + ": words on the picture");
                    }
                    Assert.LessOrEqual(words.Sum(t => t.Text.Split(' ').Length), 40, sheet.Id + ": too many words");
                    foreach (var key in screen.Keys)
                    {
                        var size = ((RectTransform)key.Value.transform).sizeDelta;
                        if (big) Assert.GreaterOrEqual(size.y, tap, key.Key);
                        var name = key.Value.GetComponentsInChildren<UiText>().Single(t => t.Text.Length > 0);
                        Assert.LessOrEqual(name.transform.localPosition.x + name.Width, size.x, key.Key + ": the name is wider than its key");
                    }
                    var open = In(screen.List.Viewport, (RectTransform)screen.Keys[sheet.Id].transform);
                    Assert.That(open.yMin >= screen.List.Viewport.rect.yMin - .5f && open.yMax <= screen.List.Viewport.rect.yMax + .5f, sheet.Id + ": its key is out of sight");
                }
        }

        [Test]
        public void TheModelListIsUpToDateAndHasEveryModel()
        {
            var set = AssetDatabase.LoadAssetAtPath<ModelSet>(GuideSetup.Asset);
            CollectionAssert.AreEqual(GuideSetup.Wanted(), set.models.Select(e => e.id).ToArray(), "out of date: run GuideSetup");
            foreach (var e in set.models) Assert.IsTrue(e.model, "no model " + e.id);
            foreach (var s in GuideFeature.Sheets(GameData.Load()))
            {
                if (s.Model != null) Assert.IsTrue(set.Find(s.Model), s.Id);
                if (s.Icon != null) Assert.Contains(s.Icon, Icons.Ids, s.Id);
                foreach (var m in s.Marks) Assert.DoesNotThrow(() => GuideScreen.Ink(m.Colour), s.Id);
            }
        }

        [Test]
        public void WhatThePilotHasNotMetIsNotTold()
        {
            Size(1920, 1080, false);
            hud.Slots.Explain("ores.nexium");
            var words = Sheet.GetComponentsInChildren<UiText>().Select(t => t.Text).ToArray();
            Assert.That(words, Has.None.Contains("NEXIUM"));
            Assert.Contains("???", words);
            Assert.IsFalse(Sheet.Page.Find("Picture"), "no picture");
            hud.Slots.Explain("ores.iron");
            Assert.Contains("IRON", Sheet.GetComponentsInChildren<UiText>().Select(t => t.Text).ToArray());
            Assert.IsTrue(Sheet.Page.Find("Picture"));
        }

        [Test]
        public void EveryExplainedScreenHasAKeyToItsPageAndClosingGoesBack()
        {
            Size(1920, 1080, false);
            CollectionAssert.IsSupersetOf(hud.Slots.Explained, new[] { "Fit", "Lab", "Trade", "Garage", "Map", "Missions", "Settings" });
            foreach (var id in hud.Slots.Explained.ToArray())
            {
                hud.Open(id);
                Assert.IsTrue(hud.Slots.TryHelp(id, out var page, out _));
                Key("Button Help").onClick.Invoke();
                Assert.AreEqual(GuideView.Screen, hud.OpenScreen, id);
                if (page != null) Assert.That(Sheet.Shown == page || Sheet.Shown.StartsWith(page + "."), $"{id} opens {Sheet.Shown}, not {page}");
                Assert.IsNull(hud.FrameRoot.Art.GetComponentsInChildren<UnityEngine.UI.Button>().FirstOrDefault(b => b.name == "Button Help"), "the sheet explains itself");
                Key("Button Close").onClick.Invoke();
                Assert.AreEqual(id, hud.OpenScreen, "back to where it was opened");
                Key("Button Close").onClick.Invoke();
                Assert.IsNull(hud.OpenScreen, id);
            }
        }

        [Test]
        public void WithoutTheSheetNoTitleBarHasItsKey()
        {
            Size(1920, 1080, false);
            hud.Slots.Explain = null;
            hud.Open("Fit");
            Assert.IsNull(hud.FrameRoot.Art.GetComponentsInChildren<UnityEngine.UI.Button>().FirstOrDefault(b => b.name == "Button Help"));
        }

        [Test]
        public void APressOnAGroupOpensIt()
        {
            Size(844, 390, true);
            hud.Slots.Explain("enemies");
            Assert.IsFalse(Sheet.Keys.ContainsKey("mouse"));
            Sheet.Keys["controls"].Button.onClick.Invoke();
            Assert.AreEqual("controls", Sheet.Group);
            Assert.IsTrue(Sheet.Keys.ContainsKey("mouse") && !Sheet.Keys.ContainsKey("enemies"), "one group is open at a time");
            Sheet.Keys["finger"].Button.onClick.Invoke();
            Assert.AreEqual("finger", Sheet.Shown);
        }

        UnityEngine.UI.Button Key(string name) => hud.FrameRoot.Art.GetComponentsInChildren<UnityEngine.UI.Button>().First(b => b.name == name);
    }
}
