using System.Linq;
using System.Reflection;
using GD.App.View;
using GD.Core.Sim;
using GD.EditorTools;
using GD.Features.Hud.View;
using GD.Features.Missions.Sim;
using GD.UI;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace GD.Features.Missions.View.Tests
{
    /// <summary>A side mission on the Missions screen: its card beside the main one with three contracts and two bounties, its own words and keys, the line about a boss that is away, and its line on the Done tab.</summary>
    public class MissionsSideTests
    {
        GameRoot root;
        HudView hud;

        [OneTimeSetUp]
        public void Bake() => Assert.IsEmpty(DataBake.Run(), "data/ has problems");

        [TearDown]
        public void Clean()
        {
            hud.Close();
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }

        MissionsScreen Open(SaveData save, int w, int h, bool big)
        {
            EditorSceneManager.OpenScene(ProjectSetup.BootScene);
            root = Object.FindAnyObjectByType<GameRoot>();
            typeof(GameRoot).GetField("carried", BindingFlags.NonPublic | BindingFlags.Static).SetValue(null, save);
            var cam = root.Show();
            root.Driver.Freeze();
            root.Driver.Step(4);
            hud = Object.FindAnyObjectByType<HudView>();
            hud.DrawThrough(cam, w, h, big);
            hud.Open(MissionsView.Screen);
            hud.Draw();
            return hud.FrameRoot.GetComponentInChildren<MissionsScreen>();
        }

        static SaveData Pilot(params string[] done)
        {
            var save = new SaveData { Xp = 300000 };
            save.Missions.Done.AddRange(done);
            return save;
        }

        string[] Words() => hud.FrameRoot.GetComponentsInChildren<UiText>().Select(t => t.Text).ToArray();
        Button[] Named(string name) => hud.FrameRoot.GetComponentsInChildren<Button>().Where(b => b.name == name).ToArray();

        [Test]
        public void ItsCardStandsAfterTheMainOneAmongThreeContractsAndTwoBountiesAndHasNoDrop()
        {
            var save = Pilot("night-shift", "past-mars", "copper");
            for (var i = 0; i < 3; i++) save.Missions.Contracts.Add(new SavedJob("iron", 150 + i * 50, 0, 180, 0));
            save.Bounties.Taken.AddRange(new[] { "shardback", "long-thread" });
            var screen = Open(save, 844, 390, true);
            var cards = new[] { "m", "s:raiders-belt", "c0", "c1", "c2", "b:shardback", "b:long-thread" }.Select(k => (RectTransform)Named("Order " + k).Single().transform).ToArray();
            for (var i = 1; i < cards.Length; i++) Assert.Greater(cards[i].anchoredPosition.x, cards[i - 1].anchoredPosition.x, "card " + i + " stands right of the one before");
            Named("Order s:raiders-belt").Single().onClick.Invoke();
            Assert.AreEqual("s:raiders-belt", screen.Chosen);
            CollectionAssert.Contains(Words(), "RAIDERS AT THE BELT");
            CollectionAssert.Contains(Words(), "SIDE STORY: THE WAKEFUL");
            Assert.AreEqual("Set course to the Wakeful ship", screen.BigKey.Value.Label);
            Assert.AreEqual(0, Named("Button Drop").Length, "a side mission cannot be dropped");
            Named("Button Track").Single().onClick.Invoke();
            root.Driver.Step(2);
            Assert.AreEqual("s:raiders-belt", root.Driver.Sim.World.Find<Orders>().Get(1).Track);
            var lines = Enumerable.Range(0, hud.Slots.LineCount).Select(i => hud.Slots.ReadLine(i, root.Driver.Sim, 1) ?? "").ToArray();
            CollectionAssert.IsSubsetOf(new[] { "Raiders at the belt", "Destroy the Wakeful ship" }, lines, "the HUD's lines");
        }

        [Test]
        public void TheBriefSaysWhenTheBossIsAway()
        {
            var save = Pilot("night-shift", "past-mars", "copper", "impossible-star", "sieve", "pulse", "other-side", "raiders-belt", "where-sleep");
            var screen = Open(save, 1920, 1080, false);
            screen.Show(MissionsScreen.TabActive, "s:oru-again");
            Assert.IsFalse(Words().Any(t => t.Contains("IS AWAY")), "he is at home");
            var away = Pilot(save.Missions.Done.ToArray());
            away.Lairs.Add(new LairDeath("oru", System.DateTimeOffset.UtcNow.ToUnixTimeSeconds() - 60));
            screen = Open(away, 1920, 1080, false);
            screen.Show(MissionsScreen.TabActive, "s:oru-again");
            var line = string.Join(" ", Words());
            StringAssert.Contains("ORU IS AWAY. BACK IN", line);
        }

        [Test]
        public void TheDoneTabHasItsLine()
        {
            var screen = Open(Pilot("night-shift", "raiders-belt"), 1920, 1080, false);
            screen.Show(MissionsScreen.TabDone);
            CollectionAssert.Contains(Words(), "RAIDERS AT THE BELT");
        }

        [Test]
        public void EarthControlSaysASideMissionWhenItOpensOnceNoScreenCoversTheFlightAndShowsIt()
        {
            Open(Pilot(), 1920, 1080, false);
            root.Driver.Sim.Send(new Command(MissionsFeature.Skip, 1));
            root.Driver.Step(2);
            var comms = Object.FindAnyObjectByType<Comms>();
            comms.Refresh();
            ref var o = ref root.Driver.Sim.World.Find<Orders>().Get(1);
            o.MainDone.Add("night-shift"); o.Version++;
            comms.Refresh();
            Assert.IsFalse(comms.Showing, "the Missions screen covers the flight: it waits");
            hud.Close();
            comms.Refresh();
            StringAssert.Contains("A Wakeful ship is stripping the belt", comms.Line);
            comms.GetComponentsInChildren<UiButton>().Single(b => b.name == "Show").Button.onClick.Invoke();
            Assert.AreEqual(MissionsView.Screen, hud.OpenScreen);
            CollectionAssert.Contains(Words(), "RAIDERS AT THE BELT");
            Assert.IsFalse(comms.Showing);
            hud.Close();
            comms.Refresh();
            Assert.IsFalse(comms.Showing, "said once");
        }

        [Test]
        public void ASideMissionThatWasOpenWhenTheGameStartedIsNotSaidAgain()
        {
            Open(Pilot("night-shift", "past-mars"), 1920, 1080, false);
            hud.Close();
            var comms = Object.FindAnyObjectByType<Comms>();
            comms.Refresh(); comms.Refresh();
            Assert.IsFalse(comms.Showing);
        }
    }
}
