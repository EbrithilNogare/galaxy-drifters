using System.Linq;
using GD.App.View;
using GD.Core.Sim;
using GD.Core.View;
using GD.EditorTools;
using GD.Features.Hud.Sim;
using GD.Features.Hud.View;
using GD.Features.Missions.Sim;
using GD.UI;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace GD.Features.Missions.View.Tests
{
    /// <summary>The Missions screen on a phone, the thumb deck (MissionsDeck.cs): one card for each order with a dot for each, the swipe, the tap on the peek and on a dot that move it, every key a finger high,
    /// no text under size 2 and nothing off the screen at the smallest phone (844 x 390) and a large one; a desktop has no deck.</summary>
    public class MissionsDeckTests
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
            ref var o = ref root.Driver.Sim.World.Find<Orders>().Get(1);   // the main order and two contracts: three cards
            o.Active.Clear();
            foreach (var n in new[] { 150, 250 }) o.Active.Add(new Job { Resource = "iron", N = n, Pay = n * 12 / 10, Line = 0 });
            o.Version++;
        }

        [TearDown]
        public void Clean()
        {
            hud.Close();
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }

        MissionsScreen Open(int w, int h, bool big)
        {
            hud.DrawThrough(Object.FindAnyObjectByType<Camera>(), w, h, big);
            hud.Open(MissionsView.Screen);
            hud.Draw();
            var screen = hud.FrameRoot.GetComponentInChildren<MissionsScreen>();
            Assert.IsNotNull(screen, "the Missions screen did not open");
            screen.Show(MissionsScreen.TabActive, MissionsFeature.Main);
            return screen;
        }

        Button[] Named(string name) => hud.FrameRoot.GetComponentsInChildren<Button>(true).Where(b => b.name == name).ToArray();

        [Test]
        public void TheDeckHasACardAndADotForEveryOrderAndTheMainOrderComesFirst()
        {
            var screen = Open(2340, 1080, true);
            Assert.AreEqual(3, screen.DeckCount, "the main order and two contracts");
            Assert.AreEqual(0, screen.DeckIndex);
            Assert.AreEqual(3, Named("Dot").Length, "a dot for each");
            Assert.AreEqual(1, Named("Peek next").Length, "the next card peeks in at the right edge");
            Assert.AreEqual(0, Named("Peek before").Length, "nothing before the first");
        }

        [Test]
        public void ASwipeATapOnThePeekAndATapOnADotMoveTheDeckAndItStopsAtItsEnds()
        {
            var screen = Open(2340, 1080, true);
            screen.Swipe(-1);
            Assert.AreEqual(0, screen.DeckIndex, "nothing before the first card");
            screen.Swipe(1);
            Assert.AreEqual(1, screen.DeckIndex);
            Assert.AreEqual(MissionsFeature.Contract(0), screen.Chosen);
            Named("Peek next").Single().onClick.Invoke();
            Assert.AreEqual(2, screen.DeckIndex, "a tap on the peek");
            Assert.AreEqual(0, Named("Peek next").Length, "the last card has no next");
            Assert.AreEqual(1, Named("Peek before").Length, "the one before shows at its left edge instead");
            screen.Swipe(1);
            Assert.AreEqual(2, screen.DeckIndex, "nothing after the last card");
            Named("Peek before").Single().onClick.Invoke();
            Assert.AreEqual(1, screen.DeckIndex);
            Named("Dot")[0].onClick.Invoke();
            Assert.AreEqual(0, screen.DeckIndex, "a tap on a dot");
            Assert.AreEqual(MissionsFeature.Main, screen.Chosen);
        }

        [Test]
        public void ASidewaysDragOverTheCardsMovesTheDeckAndASmallOrUpAndDownOneDoesNot()
        {
            var screen = Open(2340, 1080, true);
            var swipe = hud.FrameRoot.GetComponentInChildren<UiSwipe>();
            Assert.IsNotNull(swipe, "the cards are watched for a swipe");
            Assert.AreEqual(0, swipe.Release(new Vector2(800, 400), new Vector2(790, 400)), "a tap that slipped");
            Assert.AreEqual(0, swipe.Release(new Vector2(800, 100), new Vector2(780, 700)), "a drag up or down scrolls the card");
            Assert.AreEqual(0, screen.DeckIndex);
            Assert.AreEqual(1, swipe.Release(new Vector2(1200, 400), new Vector2(700, 380)), "the finger goes left: the next card");
            Assert.AreEqual(1, screen.DeckIndex);
            swipe = hud.FrameRoot.GetComponentInChildren<UiSwipe>();
            Assert.AreEqual(-1, swipe.Release(new Vector2(700, 400), new Vector2(1200, 420)), "the finger goes right: the one before");
            Assert.AreEqual(0, screen.DeckIndex);
        }

        [TestCase(2340, 1080)]
        [TestCase(844, 390)]
        public void OnAPhoneEveryKeyIsAFingerHighNoTextIsUnderSize2AndNoKeyLeavesTheScreen(int w, int h)
        {
            var min = HudTuning.Of(GameData.Load()).PhoneTapMin;
            var screen = Open(w, h, true);
            var art = new Vector3[4];
            hud.FrameRoot.Art.GetWorldCorners(art);
            foreach (var shown in new[] { "m", "c0", "tab1", "tab1open", "tab2" })
            {
                if (shown == "tab1") screen.Show(MissionsScreen.TabContracts);
                else if (shown == "tab1open") { screen.Show(MissionsScreen.TabContracts); screen.OpenRow(-2); }
                else if (shown == "tab2") screen.Show(MissionsScreen.TabDone);
                else screen.Show(MissionsScreen.TabActive, shown);
                var corners = new Vector3[4];
                foreach (var b in hud.FrameRoot.GetComponentsInChildren<UiButton>(true))
                {
                    var rt = (RectTransform)b.transform;
                    Assert.GreaterOrEqual(rt.rect.height, min, shown + ": " + b.name + " is a finger high");
                    if (b.GetComponentInParent<UiScroll>() != null) continue;   // a key of the open row scrolls into view
                    rt.GetWorldCorners(corners);
                    Assert.GreaterOrEqual(corners[0].x, art[0].x - 1f, shown + ": " + b.name + " left of the screen");
                    Assert.LessOrEqual(corners[2].x, art[2].x + 1f, shown + ": " + b.name + " right of the screen");
                    Assert.GreaterOrEqual(corners[0].y, art[0].y - 1f, shown + ": " + b.name + " under the screen");
                }
                foreach (var t in hud.FrameRoot.GetComponentsInChildren<UiText>(true))
                    Assert.GreaterOrEqual(t.Size, 2f, shown + ": \"" + t.Text + "\" is size " + t.Size);
            }
        }

        [Test]
        public void TheCardScrollsAndKeepsItsPlaceWhenTheScreenIsMadeAgainForTheSameOrderOnly()
        {
            var screen = Open(844, 390, true);
            Assert.IsTrue(screen.ScrollCardToEnd(), "five blocks at size 2 are longer than a card of the smallest phone");
            var at = hud.FrameRoot.GetComponentInChildren<UiScroll>().Content.anchoredPosition.y;
            Assert.That(at, Is.GreaterThan(0));
            screen.Show(MissionsScreen.TabActive, MissionsFeature.Main);
            Assert.AreEqual(at, hud.FrameRoot.GetComponentInChildren<UiScroll>().Content.anchoredPosition.y, .01f, "the same order: the place is kept");
            screen.Swipe(1);
            Assert.AreEqual(0f, hud.FrameRoot.GetComponentInChildren<UiScroll>().Content.anchoredPosition.y, .01f, "another card starts at its top");
        }

        [Test]
        public void ADesktopHasNoDeck()
        {
            var screen = Open(1920, 1080, false);
            Assert.AreEqual(0, screen.DeckCount);
            Assert.IsNull(hud.FrameRoot.GetComponentInChildren<UiSwipe>());
            Assert.AreEqual(0, Named("Dot").Length);
        }

        UiButton SkipKey() => hud.FrameRoot.GetComponentsInChildren<UiButton>(true).FirstOrDefault(b => b.GetComponentsInChildren<UiText>(true).Any(t => t.Text == "Skip lesson"));

        [Test]
        public void WhileATeachingStepIsOpenTheActiveCardHasASkipLessonKeyThatEndsTheChainWithoutTheCommsCard()
        {
            var screen = Open(2340, 1080, true);
            Assert.IsNotNull(SkipKey(), "a step is open: the key is there");
            var orders = root.Driver.Sim.World.Find<Orders>();
            Assert.IsNotNull(MissionsFeature.OpenStep(GameData.Load(), orders.Get(1)));
            root.Driver.Sim.Send(new Command(MissionsFeature.Skip, 1));   // sent long after the comms card has gone: the command needs no card
            root.Driver.Step(2);
            Assert.IsNull(MissionsFeature.OpenStep(GameData.Load(), orders.Get(1)), "the chain is over");
            screen.Show(MissionsScreen.TabActive, MissionsFeature.Main);
            Assert.IsNull(SkipKey(), "no step open: no key");
        }

        [TestCase(-300f, 5f, 1)]
        [TestCase(300f, -5f, -1)]
        [TestCase(-20f, 0f, 0)]
        [TestCase(-300f, 300f, 0)]
        [TestCase(0f, -300f, 0)]
        public void ASwipeIsSidewaysAndLongEnough(float dx, float dy, int way) => Assert.AreEqual(way, UiSwipe.Direction(new Vector2(dx, dy), 100f));
    }
}
