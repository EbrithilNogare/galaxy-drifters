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
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace GD.Features.Achievements.View.Tests
{
    /// <summary>The Achievements screen ("Kind dials", Settings → Achievements) on the real game: a dial per kind that selects it, the list under the dials that scrolls when it is longer than the room, the kind it opens
    /// on, and on a phone every key at least a finger high.</summary>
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
            AchievementsScreen.Forget();
        }

        [TearDown]
        public void Clean()
        {
            ScreenRemote.Open("Settings", -1f, "Graphics");   // the section is kept for the run: leave Settings as the other tests expect it
            hud.Close();
            AchievementsScreen.Forget();
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }

        AchievementsScreen Open(int w, int h, bool big)
        {
            hud.DrawThrough(Object.FindAnyObjectByType<Camera>(), w, h, big);
            ScreenRemote.Open("Settings", -1f, "Achievements");
            hud.Draw();
            var screen = hud.FrameRoot.GetComponentInChildren<AchievementsScreen>();
            Assert.IsNotNull(screen, "Settings has no Achievements section");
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

        static string[] Of(string kind) => GameData.Load().Get(Achievement.Topic()).Where(a => a.Kind == kind).Select(a => a.Id).ToArray();

        [Test]
        public void ThereIsOneDialPerKindAndPressingOneShowsThatKindsAchievementsInOrder()
        {
            var screen = Open(1920, 1080, false);
            var kinds = GameData.Load().Get(AchievementKind.Topic()).Select(k => k.Id).ToArray();
            Assert.That(screen.Dials.Keys, Is.EquivalentTo(kinds), "six dials, one per kind of data/achkinds.json");
            foreach (var kind in kinds)
            {
                screen.Dials[kind].onClick.Invoke();
                hud.Draw();
                Assert.AreEqual(kind, screen.Chosen);
                Assert.That(screen.Shown, Is.EqualTo(Of(kind)), kind + ": its rows, in the order of the data");
                Assert.IsTrue(hud.FrameRoot.GetComponentsInChildren<UiButton>(true).Single(b => b.name == "Dial " + kind).On, kind + ": its dial is lit");
                Assert.AreEqual(1, hud.FrameRoot.GetComponentsInChildren<UiButton>(true).Count(b => b.name.StartsWith("Dial ", System.StringComparison.Ordinal) && b.On), "only one dial is lit");
            }
        }

        [Test]
        public void TheFirstOpenStandsOnTheKindCountedLastAndAfterThatOnTheOnePressed()
        {
            ref var a = ref Mine();
            a.Touched = System.Array.IndexOf(a.Ids, "jumps");
            var screen = Open(1920, 1080, false);
            Assert.AreEqual("travel", screen.Chosen, "jumps belong to Travel");
            screen.Dials["history"].onClick.Invoke();
            hud.Close();
            screen = Open(1920, 1080, false);
            Assert.AreEqual("history", screen.Chosen, "the last one pressed is kept");
        }

        [Test]
        public void WithNothingCountedItOpensOnTheFirstKind()
        {
            var screen = Open(1920, 1080, false);
            Assert.AreEqual("mining", screen.Chosen);
        }

        /// <summary>The section in a room of that height, lower than any screen gives it.</summary>
        AchievementsScreen Low(int height)
        {
            Open(2340, 1080, true);
            var rt = Kit.Rect("Low room", hud.FrameRoot.Art, 0, 0, 1000, height);
            hud.Slots.ScreenOf("Achievements")(rt, true);
            var screen = rt.GetComponentInChildren<AchievementsScreen>();
            screen.Dials["travel"].onClick.Invoke();
            Assert.AreEqual(5, screen.Shown.Count);
            return screen;
        }

        [Test]
        public void EveryKindFitsWithoutScrollingOnTheLowestStageOfAPhone()
        {
            var screen = Open(1600, 720, true);
            foreach (var kind in screen.Dials.Keys.ToArray())
            {
                screen.Dials[kind].onClick.Invoke();
                hud.Draw();
                Assert.IsFalse(screen.List.Scrolls, kind);
            }
        }

        [Test]
        public void AListLongerThanTheRoomScrollsToItsLastRow()
        {
            var screen = Low(200);
            var list = screen.List;
            Assert.IsTrue(list.Scrolls);
            var max = list.Content.sizeDelta.y - list.Viewport.rect.height;
            list.Content.anchoredPosition = new Vector2(0, max);   // the end of the list (the ScrollRect clamps a drag to it)
            Canvas.ForceUpdateCanvases();
            var last = list.Content.GetComponentsInChildren<RectTransform>().Single(r => r.name == "Row " + screen.Shown.Last());
            var bottom = list.Viewport.InverseTransformPoint(last.TransformPoint(new Vector3(0, -last.rect.height, 0))).y + list.Viewport.rect.height;
            Assert.That(max, Is.GreaterThan(0));
            Assert.That(bottom, Is.LessThanOrEqualTo(list.Viewport.rect.height + 6), "scrolled to the end, the last row stands in view");
        }

        [Test]
        public void ARebuildBecauseACounterMovedKeepsTheScrollPlace()
        {
            var screen = Low(200);
            var y = Mathf.Min(40f, screen.List.Content.sizeDelta.y - screen.List.Viewport.rect.height);
            screen.List.Content.anchoredPosition = new Vector2(0, y);
            ref var a = ref Mine();
            a.Counts[System.Array.IndexOf(a.Ids, "ships")] = 2;
            screen.Refresh();
            Assert.AreEqual(y, screen.List.Content.anchoredPosition.y, .01f);
            Assert.That(y, Is.GreaterThan(0));
        }

        [Test]
        public void OnAPhoneEveryKeyIsAtLeastThePhoneTapHeightHigh()
        {
            var min = HudTuning.Of(GameData.Load()).PhoneTapMin;
            var screen = Open(2340, 1080, true);
            foreach (var kind in screen.Dials.Keys.ToArray())
            {
                screen.Dials[kind].onClick.Invoke();
                hud.Draw();
                var dials = screen.Dials.Values.ToArray();
                Assert.AreEqual(6, dials.Length);
                foreach (var b in dials)   // the drawing is smaller, what takes the press is not
                {
                    var reach = (RectTransform)b.transform.Find("Reach");
                    Assert.IsTrue(reach.GetComponent<UnityEngine.UI.Image>().raycastTarget);
                    Assert.GreaterOrEqual(Mathf.Min(reach.rect.height, reach.rect.width), min, kind + ": " + b.name);
                }
            }
        }

        [Test]
        public void AnAchievementEarnedAfterTheScreenOpenedShowsAsEarned()
        {
            var screen = Open(1920, 1080, false);
            ref var a = ref Mine();
            a.Counts[System.Array.IndexOf(a.Ids, "rocks")] = 10_000;
            root.Driver.Step(2);
            hud.Draw();
            Assert.IsTrue(Mine().Got[1], "Prospector");
            Assert.IsTrue(hud.FrameRoot.GetComponentsInChildren<UiText>(true).Any(t => t.Text.ToUpperInvariant() == "ALL OF MINING: EMBER RUST PAINT"), "what the whole kind gives");
            Assert.AreEqual(2, hud.FrameRoot.GetComponentsInChildren<Transform>(true).Count(t => t.name == "Chip" && t.gameObject.activeInHierarchy), "in its two colours");
            Assert.IsTrue(hud.FrameRoot.GetComponentsInChildren<UiText>(true).Any(t => t.Text.ToLowerInvariant() == "earned"), "its row says Earned");
            Assert.AreEqual("mining", screen.Chosen);
        }
    }
}
