using System.Linq;
using GD.App.View;
using GD.Core.Sim;
using GD.Core.View;
using GD.EditorTools;
using GD.Features.Achievements.Sim;
using GD.Features.Hud.Sim;
using GD.Features.Hud.View;
using GD.UI;
using NUnit.Framework;
using GD.Features.Achievements.Editor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace GD.Features.Achievements.View.Tests
{
    /// <summary>The Achievements screen ("Shift tags") on the real game: a place on the wall for every achievement, a tag where it is earned, a press that chooses it, names that can be read and places a finger can hit on every
    /// screen, and the ways in.</summary>
    public class AchievementsScreenTests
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
            foreach (var sol in Object.FindObjectsByType<GD.Features.Sol.View.SolView>(FindObjectsSortMode.None)) sol.Draw();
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

        AchievementsScreen Open(int w, int h, bool big)
        {
            hud.DrawThrough(Object.FindAnyObjectByType<Camera>(), w, h, big);
            ScreenRemote.Open(AchievementsView.Screen, -1f, null);
            hud.Draw();
            var screen = hud.FrameRoot.GetComponentInChildren<AchievementsScreen>();
            Assert.IsNotNull(screen, "no Achievements screen");
            return screen;
        }

        [TestCase(1920, 1080, false)]
        [TestCase(2532, 1170, true)]
        public void ThePopupStandsAtTheBottomRightOverTheFullscreenKeyAndThePanelsThere(int w, int h, bool big)
        {
            var view = Object.FindAnyObjectByType<AchievementsView>();
            view.DrawThrough(Object.FindAnyObjectByType<Camera>(), w, h, big);
            for (var i = 0; i < GameData.Load().Get(Achievement.Topic()).Count; i++)
            {
                view.Popup(i);
                Check(view, (big ? 78f : 37f));   // the fullscreen key of the web page: 52 CSS pixels up from the corner
            }
            hud.Slots.Bottom("test panel", 150f);
            view.Popup(1);
            Check(view, 150f);
            hud.Slots.Bottom("test panel", 0f);
        }

        /// <summary>The card lies on the screen, right of the middle third (where a fight is) and higher than <paramref name="clear"/> units from the bottom.</summary>
        static void Check(AchievementsView view, float clear)
        {
            var card = (RectTransform)view.Root.Art.GetChild(0);
            float x = card.anchoredPosition.x, y = -card.anchoredPosition.y;
            Assert.GreaterOrEqual(x, view.Root.Width * 2f / 3f - 1f, "right of the fight");
            Assert.LessOrEqual(x + card.sizeDelta.x, view.Root.Width, "on the screen");
            Assert.LessOrEqual(y + card.sizeDelta.y, view.Root.Height - clear, "over what is at the bottom");
        }

        ref Achieved Mine() => ref root.Driver.Sim.World.Find<Achieved>().Get(1);

        static Achievement[] All => GameData.Load().Get(Achievement.Topic()).ToArray();

        static string[] Words(Transform t) => t.GetComponentsInChildren<UiText>(true).Select(x => x.Text.ToUpperInvariant()).ToArray();

        void Count(string counter, int n)
        {
            ref var a = ref Mine();
            a.Touched = System.Array.IndexOf(a.Ids, counter);
            a.Counts[a.Touched] = n;
            root.Driver.Step(2);
        }

        [Test]
        public void TheModelListHasTheWallAndEveryIconIsDrawn()
        {
            var set = AssetDatabase.LoadAssetAtPath<ModelSet>(TagsSetup.Asset);
            Assert.NotNull(set, $"{TagsSetup.Asset} is missing: run TagsSetup");
            CollectionAssert.AreEqual(TagsSetup.Wanted(), set.models.Select(e => e.id).ToArray(), "out of date: run TagsSetup");
            foreach (var a in All) CollectionAssert.Contains(Icons.Ids, a.Icon, a.Id);
        }

        /// <summary>Every achievement has a place on the wall, none lies on another or under the panel, and a finger hits it.</summary>
        [TestCase(1920, 1080, false, 1f)] [TestCase(1024, 768, false, 1f)] [TestCase(2340, 1080, true, 1.2f)] [TestCase(844, 390, true, 1.1f)] [TestCase(667, 375, true, .9f)]
        public void EveryAchievementHasAPlaceThatCanBeReadAndPressed(int w, int h, bool big, float names)
        {
            var screen = Open(w, h, big);
            var size = ((RectTransform)screen.transform).sizeDelta;
            var least = big ? HudTuning.Of(GameData.Load()).PhoneTapMin : 24f;
            var panel = -((RectTransform)screen.Line.GetChild(0)).anchoredPosition.y / size.y;
            var boxes = All.Select(a => (a.Id, Box: screen.BoxOf(a.Id))).ToArray();
            Assert.That(screen.NameSize, Is.GreaterThanOrEqualTo(names), "the names can be read");
            foreach (var (id, box) in boxes)
            {
                Assert.That(box.xMin, Is.GreaterThanOrEqualTo(0f), id); Assert.That(box.xMax, Is.LessThanOrEqualTo(1f), id);
                Assert.That(box.yMin, Is.GreaterThanOrEqualTo(0f), id); Assert.That(box.yMax, Is.LessThanOrEqualTo(panel + .001f), id + " is over the panel");
                Assert.That(Mathf.Min(box.width * size.x, box.height * size.y), Is.GreaterThanOrEqualTo(least), id + ": a finger");
                screen.PressAt(box.center.x, box.center.y);
                Assert.AreEqual(id, screen.Chosen);
            }
            for (var i = 0; i < boxes.Length; i++) for (var k = 0; k < i; k++)
            {
                var a = boxes[i].Box; var b = boxes[k].Box;
                Assert.IsFalse(Mathf.Min(a.xMax, b.xMax) - Mathf.Max(a.xMin, b.xMin) > .001f && Mathf.Min(a.yMax, b.yMax) - Mathf.Max(a.yMin, b.yMin) > .001f, $"{boxes[i].Id} and {boxes[k].Id} meet");
            }
        }

        [Test]
        public void APressTellsWhatToDoHowFarItIsAndWhatTheWholeKindGives()
        {
            Count("rocks", 3400);
            var screen = Open(1920, 1080, false);
            Assert.AreEqual("rock1k", screen.Chosen, "it opens on what was counted last");
            var words = Words(screen.Line);
            CollectionAssert.IsSubsetOf(new[] { "PROSPECTOR", "PICK UP 10 000 ROCKS: TANGERINE PAINT", "3 400 / 10 000", "ALL OF MINING", "0 / 4", "EMBER RUST PAINT" }, words);
            Assert.AreEqual(2, screen.Line.GetComponentsInChildren<Transform>(true).Count(t => t.name == "Chip"), "the paint's two colours");
            var box = screen.BoxOf("boss1");
            screen.PressAt(box.center.x, box.center.y);
            CollectionAssert.Contains(Words(screen.Line), "DESTROY A BOSS");
            screen.PressAt(.5f, .999f);
            Assert.AreEqual("boss1", screen.Chosen, "a press beside every place changes nothing");
        }

        [Test]
        public void ATagHangsWhereAnAchievementIsEarnedAndANewOneIsHungUpBeforeThePlayersEyes()
        {
            var screen = Open(1920, 1080, false);
            Assert.IsFalse(screen.Hangs("rock1k"));
            Count("rocks", 10_000);
            hud.Draw();
            Assert.IsTrue(screen.Hangs("rock1k"), "Prospector");
            Assert.IsTrue(screen.Falling("rock1k"), "on its way to the hook");
            for (var i = 0; i < 40; i++) screen.Tick(.05f);
            Assert.IsFalse(screen.Falling("rock1k"));
            Assert.IsTrue(screen.Moving, "it swings");
            using (ShipPicture.Undrawn()) for (var i = 0; i < 70; i++) screen.Tick(.1f);
            Assert.IsFalse(screen.Moving, "and comes to rest");
            Assert.IsFalse(screen.Hangs("rock20k"));
        }

        [Test]
        public void WhatWasEarnedSinceTheLastLookIsHungUpOnceWhenTheScreenOpens()
        {
            var view = Object.FindAnyObjectByType<AchievementsView>();
            Count("rocks", 10_000);
            view.Fresh.Add(1);   // the View's Update does it; edit mode runs none
            var screen = Open(1920, 1080, false);
            Assert.AreEqual("rock1k", screen.Chosen, "it opens on the new one");
            Assert.IsTrue(screen.Falling("rock1k"));
            for (var i = 0; i < 30; i++) screen.Tick(.05f);
            hud.Close();
            Assert.IsFalse(Open(1920, 1080, false).Falling("rock1k"), "once");
        }

        [Test]
        public void AWholeKindIsAskedForByItsIdAndOpensOnItsFirstOneStillToEarn()
        {
            Count("fullhold", 1);
            Open(1920, 1080, false);
            ScreenRemote.Open(AchievementsView.Screen, -1f, AchievementsFeature.All("mining"));
            Assert.AreEqual("rock1k", hud.FrameRoot.GetComponentInChildren<AchievementsScreen>().Chosen);
        }

        [Test]
        public void ShowOnALockedPaintOpensTheWallOnTheAchievementThatGivesIt()
        {
            hud.DrawThrough(Object.FindAnyObjectByType<Camera>(), 1920, 1080, false);
            var rack = hud.Slots.RackOf("Garage");
            rack.Pick("nano", "bone", hud.transform);   // Snow Orange comes from Too many to count
            rack.Deed("nano");
            Assert.AreEqual(AchievementsView.Screen, hud.OpenScreen);
            Assert.AreEqual("kill1k", hud.FrameRoot.GetComponentInChildren<AchievementsScreen>().Chosen);
        }

        [Test]
        public void TheAccountScreenHasAKeyToTheWallAndSettingsHasNoSectionForIt()
        {
            hud.DrawThrough(Object.FindAnyObjectByType<Camera>(), 1920, 1080, false);
            ScreenRemote.Open("Settings", -1f, "Account");
            Assert.IsFalse(hud.Slots.Sections.Any(s => s.Id == AchievementsView.Screen));
            var key = hud.FrameRoot.GetComponentsInChildren<UiButton>(true).Single(b => b.name == "Door " + AchievementsView.Screen);
            CollectionAssert.Contains(Words(key.transform), "0 / " + All.Length);
            key.Button.onClick.Invoke();
            Assert.AreEqual(AchievementsView.Screen, hud.OpenScreen);
            ScreenRemote.Open("Settings", -1f, "Graphics");   // the section is kept for the run: leave Settings as the other tests expect it
        }
    }
}
