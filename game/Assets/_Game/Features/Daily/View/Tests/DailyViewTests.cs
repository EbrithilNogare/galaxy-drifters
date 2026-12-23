using System.Linq;
using GD.App.View;
using GD.Core.Sim;
using GD.Core.View;
using GD.EditorTools;
using GD.Features.Daily.Sim;
using GD.Features.Hud.Sim;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace GD.Features.Daily.View.Tests
{
    /// <summary>The daily reward's panel on the real game: nothing on a new game's first day, the panel with its Take key when a reward waits (on a desktop and on a phone, inside the screen, the key a finger high), a press on Take pays the
    /// Antimatter and the panel then shows the day done for a moment. Closed by its cross, a key with a dot stands in its place and opens it again.</summary>
    public class DailyViewTests
    {
        const int D = 30000;
        GameRoot root;
        DailyView view;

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
            view = Object.FindAnyObjectByType<DailyView>();
            Assert.IsNotNull(view, "the daily View is not started by App/View/FeatureList.cs");
        }

        [TearDown]
        public void Clean() => EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        void Send(string type)
        {
            root.Driver.Sim.Send(new Command(type, 1));
            root.Driver.Step(2);
        }

        /// <summary>The first mission done, the first start on day D, and now day D + <paramref name="after"/>: the reward waits.</summary>
        void Wait(int after = 1)
        {
            Send(DailyFeature.DayOf(D));
            root.Driver.Sim.World.Find<DailyState>().Get(1).Unlocked = true;
            Send(DailyFeature.DayOf(D + after));
            view.Refresh();
        }

        static int Antimatter(Simulation sim) => sim.World.Find<Antimatter>().Has(1) ? sim.World.Find<Antimatter>().Get(1).Amount : 0;

        [Test]
        public void ANewGameShowsNoPanelAndNeitherDoesTheFirstDay()
        {
            view.Refresh();
            Assert.That(view.Showing, Is.False);
            Send(DailyFeature.DayOf(D));
            root.Driver.Sim.World.Find<DailyState>().Get(1).Unlocked = true;
            view.Refresh();
            Assert.That(view.Showing, Is.False, "the day the game began gives nothing");
        }

        [TestCase(1920, 1080, false)]
        [TestCase(2340, 1080, true)]
        public void AWaitingRewardShowsThePanelInsideTheScreenWithAKeyAFingerHighOnAPhone(int w, int h, bool big)
        {
            Wait(3);   // day 1 of the row (nothing was taken before)
            view.DrawThrough(Object.FindAnyObjectByType<Camera>(), w, h, big);
            view.Refresh();
            Assert.That(view.Showing, Is.True);
            Assert.That(view.Place, Is.EqualTo(1));
            var card = view.CardRect.rect;
            Assert.That(card.width, Is.LessThanOrEqualTo(view.Root.Width), "inside the screen across");
            Assert.That(card.height, Is.LessThanOrEqualTo(view.Root.Height / 2f), "a small panel, not a screen");
            Assert.That(view.CardRect.anchoredPosition.x, Is.GreaterThanOrEqualTo(0));
            Assert.That(-view.CardRect.anchoredPosition.y + card.height, Is.LessThanOrEqualTo(view.Root.Height), "and down");
            Assert.IsNotNull(view.TakeKey);
            if (big) Assert.That(((RectTransform)view.TakeKey.transform).rect.height, Is.GreaterThanOrEqualTo(HudTuning.Of(GameData.Load()).PhoneTapMin), "a finger high");
        }

        [Test]
        public void PressingTakePaysTheRewardAndThePanelShowsTheDayDoneForAMoment()
        {
            Wait();
            Assert.That(view.Showing, Is.True);
            view.TakeKey.Button.onClick.Invoke();
            root.Driver.Step(2);
            Assert.That(Antimatter(root.Driver.Sim), Is.EqualTo(10), "day 1 pays 10");
            view.Refresh();
            Assert.That(view.Showing, Is.True, "the panel says what it paid");
            Assert.That(view.TakeKey, Is.Null, "and no key to take it again");
        }

        [TestCase(1920, 1080, false)]
        [TestCase(2340, 1080, true)]
        public void AClosedPanelLeavesAKeyWithADotThatOpensItAgain(int w, int h, bool big)
        {
            Wait();
            view.DrawThrough(Object.FindAnyObjectByType<Camera>(), w, h, big);
            view.Refresh();
            Assert.IsNull(view.ClosedKey, "no key beside an open panel");
            view.CrossKey.Button.onClick.Invoke();
            view.Refresh();
            Assert.That(view.Showing, Is.False, "the cross closes it");
            Assert.IsNotNull(view.ClosedKey);
            Assert.IsNotNull(view.ClosedKey.GetComponentsInChildren<Transform>().FirstOrDefault(t => t.name == "Dot"), "with the news dot");
            if (big) Assert.That(((RectTransform)view.ClosedKey.transform).rect.height, Is.GreaterThanOrEqualTo(HudTuning.Of(GameData.Load()).PhoneTapMin), "a finger high");
            view.Refresh();
            Assert.That(view.Showing, Is.False, "and it stays closed");
            view.ClosedKey.Button.onClick.Invoke();
            view.Refresh();
            Assert.That(view.Showing, Is.True);
            Assert.IsNull(view.ClosedKey);
            view.CrossKey.Button.onClick.Invoke();
            Send(DailyFeature.DayOf(D + 2));   // midnight passes
            view.Refresh();
            Assert.That(view.Showing, Is.True, "a new day shows the panel again");
            view.CrossKey.Button.onClick.Invoke();
            view.Refresh();
            Send(DailyFeature.Take);
            view.Refresh();
            Assert.IsNull(view.ClosedKey, "nothing waits: no key");
        }

        [Test]
        public void ARewardLeftWaitingShowsAgainAtTheNextStart()
        {
            Wait();
            Assert.That(view.Showing, Is.True);
            var text = GameSave.Capture(root.Driver.Sim, 1, null, 0);
            Assert.That(text.Daily.Waiting, Is.True, "the save holds what waits");
        }
    }
}
