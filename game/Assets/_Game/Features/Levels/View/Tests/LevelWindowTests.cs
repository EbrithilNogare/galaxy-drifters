using System.Linq;
using GD.App.View;
using GD.Core.Sim;
using GD.EditorTools;
using GD.Features.Hud.Sim;
using GD.Features.Hud.View;
using GD.Features.Levels.Sim;
using GD.UI;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GD.Features.Levels.View.Tests
{
    /// <summary>The level window on the real game: the badge opens and closes it, it stays small and inside the screen, its numbers are the Sim's, the lane holds every level and stands on the player's, and it goes on past the last.</summary>
    public class LevelWindowTests
    {
        GameRoot root;
        HudView hud;
        LevelWindow window;
        LevelTuning tuning;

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
            window = Object.FindAnyObjectByType<LevelWindow>();
            tuning = LevelTuning.Of(GameData.Load());
        }

        [TearDown]
        public void Clean() => EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        void Size(int w, int h, bool big)
        {
            var cam = Object.FindAnyObjectByType<GD.Core.View.GameCamera>().Camera;
            hud.DrawThrough(cam, w, h, big);
            window.DrawThrough(cam, w, h, big);
        }

        Button Badge() => hud.Root.GetComponentsInChildren<Button>(true).Single(b => b.name == "Level key");

        void Earn(int xp)
        {
            root.Driver.Sim.Send(new Command(LevelsFeature.Grant, 1, new Vec2(xp, 0)));
            root.Driver.Step(2);
            window.Refresh();
        }

        string[] Words() => window.Lane.Scroll.Content.GetComponentsInChildren<UiText>(true).Select(t => t.Text).ToArray();

        [TestCase(1920, 1080, false)]
        [TestCase(2532, 1170, true)]
        [TestCase(844, 390, true)]
        public void TheBadgeOpensASmallWindowInsideTheScreenAndClosesItAgain(int w, int h, bool big)
        {
            Size(w, h, big);
            var key = (RectTransform)Badge().transform;
            if (big) Assert.That(Mathf.Min(key.rect.width, key.rect.height), Is.GreaterThanOrEqualTo(HudTuning.Of(GameData.Load()).PhoneTapMin), "a finger's size");
            Badge().onClick.Invoke();
            Assert.That(window.Open);
            var card = window.Card;
            Assert.That(-card.anchoredPosition.y, Is.GreaterThanOrEqualTo(hud.Slots.StatusBottom), "under the status panel");
            Assert.That(-card.anchoredPosition.y + card.rect.height, Is.LessThanOrEqualTo(window.Root.Height));
            Assert.That(card.anchoredPosition.x + card.rect.width, Is.LessThan(window.Root.Width / 2f), "the ship in the middle stays in sight");
            Badge().onClick.Invoke();
            Assert.That(window.Open, Is.False);
            Assert.That(window.Root.Full.childCount + window.Root.Art.childCount, Is.Zero, "nothing left that catches a press");
        }

        [Test]
        public void APressOutsideClosesIt()
        {
            Size(1920, 1080, false);
            window.Show(true);
            var outside = window.Root.Full.GetComponentInChildren<IPointerClickHandler>();
            outside.OnPointerClick(new PointerEventData(EventSystem.current) { position = new Vector2(1500, 300) });
            Assert.That(window.Open, Is.False);
        }

        [Test]
        public void AMenuScreenThatOpensClosesIt()
        {
            Size(1920, 1080, false);
            window.Show(true);
            hud.Open("Lab");
            window.Refresh();
            Assert.That(window.Open, Is.False);
            hud.Close();
        }

        [Test]
        public void TheNumbersAreTheSimsAndFollowIt()
        {
            Size(1920, 1080, false);
            window.Show(true);
            var most = LevelsFeature.TotalAt(tuning.Last, tuning.PerLevel);
            Assert.That((window.NextText, window.TotalText), Is.EqualTo(("0/" + tuning.PerLevel, "0/" + most)));
            Earn(tuning.PerLevel + 5);
            Assert.That((window.NextText, window.TotalText), Is.EqualTo(("5/" + 2 * tuning.PerLevel, tuning.PerLevel + 5 + "/" + most)));
        }

        [Test]
        public void TheLaneHoldsEveryLevelWithWhatTheDataOpensAndStandsOnYours()
        {
            Size(1920, 1080, false);
            Earn((int)LevelsFeature.TotalAt(20, tuning.PerLevel));
            window.Show(true);
            Assert.That(window.Lane.Levels, Is.EqualTo(Enumerable.Range(1, tuning.Last)));
            var y = window.Lane.MiddleOf(20) - window.Lane.Scroll.Content.anchoredPosition.y;
            Assert.That(y, Is.InRange(0f, window.Lane.Scroll.Viewport.rect.height), "your level is in sight");
            var all = string.Join("|", Words());
            foreach (var ship in GameData.Load().Get(Ships.Topic())) Assert.That(all, Does.Contain(UiFont.Normalize(ship.Name)));
        }

        [Test]
        public void PastTheLastLevelTheLaneGoesOn([Values(0, 1, 5, 200)] int past)
        {
            Size(844, 390, true);
            var level = tuning.Last + past;
            Earn((int)LevelsFeature.TotalAt(level, tuning.PerLevel));
            window.Show(true);
            Assert.That(window.Lane.Levels, Has.Member(level).And.Member(level + 1));
            Assert.That(window.Lane.Levels.Count, Is.LessThan(tuning.Last + 20), "the lane stays short however far he goes");
        }

        [Test]
        public void FromTheLastLevelOnNothingCountsToIt()
        {
            Size(1920, 1080, false);
            window.Show(true);
            Earn((int)LevelsFeature.TotalAt(tuning.Last - 1, tuning.PerLevel));
            Assert.That(window.TotalText, Is.Not.Empty);
            Earn((int)(LevelsFeature.TotalAt(tuning.Last, tuning.PerLevel) - LevelsFeature.TotalAt(tuning.Last - 1, tuning.PerLevel)));
            Assert.That((window.TotalText, window.NextText), Is.EqualTo(("", "0/" + tuning.Last * tuning.PerLevel)));
        }

        [Test]
        public void TheHighestLevelASaveHoldsIsTheEndOfTheLane()
        {
            Size(1920, 1080, false);
            Earn(int.MaxValue / 2);
            window.Show(true);
            Assert.That(window.Lane.Levels.Last(), Is.EqualTo(Save.MaxLevel));
        }
    }
}
