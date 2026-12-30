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
    /// <summary>The Missions screen on a phone (MissionsScreen.Active.cs, MissionsScreen.Cards.cs): a card for every order, fingers fit every key and nothing leaves the screen, Earth's words open and shut, the lesson can be skipped.</summary>
    public class MissionsPhoneTests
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
        public void EveryOrderHasACardTheMainOneFirstAndAPressOnACardChoosesIt()
        {
            var screen = Open(2340, 1080, true);
            Assert.AreEqual(1, Named("Order m").Length);
            Assert.AreEqual(2, Named("Order c0").Length + Named("Order c1").Length, "the contracts");
            Assert.AreEqual(1, Named("Button + Contract").Length, "one place is free");
            Named("Order c1").Single().onClick.Invoke();
            Assert.AreEqual("c1", screen.Chosen);
            Assert.IsTrue(screen.TableShown, "the table stands beside the words on a phone too");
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
        public void EarthsWordsOpenOnAPressAndShutWithAnotherOrder()
        {
            var screen = Open(844, 390, true);
            Assert.AreEqual(0, Named("Told").Length);
            Named("Words").Single().onClick.Invoke();
            Assert.AreEqual(1, Named("Told").Length, "a press on the words opens them");
            Named("Told").Single().onClick.Invoke();
            Assert.AreEqual(0, Named("Told").Length, "a press on them shuts them");
            screen.Tell(true);
            screen.Show(MissionsScreen.TabActive, "c0");
            Assert.AreEqual(0, Named("Told").Length, "another order starts shut");
        }

        UiButton SkipKey() => hud.FrameRoot.GetComponentsInChildren<UiButton>(true).FirstOrDefault(b => b.name == "Button Skip lesson");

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
    }
}
