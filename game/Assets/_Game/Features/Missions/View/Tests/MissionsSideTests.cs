using System.Linq;
using System.Reflection;
using GD.App.View;
using GD.Core.Sim;
using GD.Core.View;
using GD.EditorTools;
using GD.Features.Hud.View;
using GD.Features.Missions.Sim;
using GD.UI;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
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

        /// <summary>Everything before Go on is done but the side missions, so each of the three stories has one open beside it.</summary>
        static SaveData Busiest()
        {
            var save = Pilot(GameData.Load().Get(MainMission.Topic()).Where(m => !m.Side && m.Id != "go-on").Select(m => m.Id).ToArray());
            for (var i = 0; i < 3; i++) save.Missions.Contracts.Add(new SavedJob("iron", 150 + i * 50, 0, 180, 0));
            save.Bounties.Taken.AddRange(new[] { "shardback", "long-thread", "debtor", "pale-drift", "deaf-one" });
            return save;
        }

        /// <summary>The user's pick, 2027-01-01: the main order is a poster, twice as wide as a contract, with the sky of the place its next step is in.</summary>
        [Test]
        public void TheMainOrderIsAPosterWithTheSkyOfItsPlace()
        {
            var save = Pilot("night-shift", "past-mars", "copper");
            save.Missions.Contracts.Add(new SavedJob("iron", 150, 0, 180, 0));
            Open(save, 1920, 1080, false);
            RectTransform main = (RectTransform)Named("Order m").Single().transform, other = (RectTransform)Named("Order c0").Single().transform;
            Assert.Greater(main.rect.width, 2f * other.rect.width);
            Assert.Greater(other.anchoredPosition.x, main.anchoredPosition.x + main.rect.width);
            var sky = main.GetComponentsInChildren<RawImage>().Single(p => p.name == "Sky");
            Assert.AreEqual("Sky of fence", sky.texture.name, "after the copper comes the impossible star, which is in the Fence");
            Assert.AreEqual(0, other.GetComponentsInChildren<RawImage>().Count(p => p.name == "Sky"), "a contract has none");
        }

        [Test]
        public void TheWheelTurnedDownGoesOnToTheLaterCardsAndTheRowIsNotMadeAgainWhileItIsDragged()
        {
            var screen = Open(Busiest(), 844, 390, true);
            UiScroll Now() => hud.FrameRoot.GetComponentsInChildren<UiScroll>().Single(s => s.Content.Find("Order m"));
            var row = Now();
            var pointer = new PointerEventData(null) { scrollDelta = new Vector2(0f, -1f) };
            ExecuteEvents.Execute(row.gameObject, pointer, ExecuteEvents.scrollHandler);
            Assert.Greater(row.Slid, 0f);
            pointer.scrollDelta = new Vector2(0f, 1f);
            ExecuteEvents.Execute(row.gameObject, pointer, ExecuteEvents.scrollHandler);
            Assert.AreEqual(0f, row.Slid, .01f, "and up goes back");
            ExecuteEvents.Execute(row.gameObject, pointer, ExecuteEvents.beginDragHandler);
            root.Driver.Sim.World.Find<Orders>().Get(1).Version++;
            screen.Refresh();
            Assert.IsTrue(row, "still the one under the finger");
            ExecuteEvents.Execute(row.gameObject, pointer, ExecuteEvents.endDragHandler);
            screen.Refresh();
            Assert.AreNotSame(row, Now(), "let go: the screen is made again");
        }

        [TestCase(844, 390, true)]
        [TestCase(2340, 1080, true)]
        [TestCase(1280, 720, false)]
        [TestCase(1920, 1080, false)]
        public void TheMostOrdersAPilotCanHaveEachStandWideEnoughToPress(int w, int h, bool phone)
        {
            var screen = Open(Busiest(), w, h, phone);
            var cards = hud.FrameRoot.GetComponentsInChildren<Button>().Where(b => b.name.StartsWith("Order ", System.StringComparison.Ordinal)).Select(b => (RectTransform)b.transform).ToArray();
            CollectionAssert.AreEqual(new[] { "m", "s:voice-dark", "s:missing-sun", "s:raiders-belt", "c0", "c1", "c2", "b:shardback", "b:long-thread", "b:debtor", "b:pale-drift", "b:deaf-one" }, cards.Select(c => c.name.Substring(6)).ToArray(), "main, three stories, three contracts, every bounty");
            var least = phone ? hud.Slots.TapMin : 44;
            var rects = cards.Select(c => new Rect(c.anchoredPosition.x, -c.anchoredPosition.y, c.rect.width, c.rect.height)).ToArray();
            for (var i = 0; i < rects.Length; i++)
            {
                Assert.GreaterOrEqual(rects[i].width, least, cards[i].name);
                Assert.GreaterOrEqual(rects[i].height, phone ? hud.Slots.TapMin : 24, cards[i].name);
                for (var k = 0; k < i; k++) Assert.IsFalse(rects[i].Overlaps(rects[k]), cards[i].name + " lies on " + cards[k].name);
            }
            Assert.AreEqual(1, rects.Select(r => r.y).Distinct().Count(), "one row");
            var row = hud.FrameRoot.GetComponentsInChildren<UiScroll>().SingleOrDefault(s => s.Content.Find(cards[0].name));
            Assert.IsTrue(row ? row.Scrolls : rects[11].xMax <= ((RectTransform)screen.transform).rect.width + .5f, "what does not fit slides");
            if (phone && w == 844) Assert.IsTrue(row, "a small phone's row holds no twelve");
            if (row)
            {
                var room = row.Viewport.rect.width;
                UiScroll Now() => hud.FrameRoot.GetComponentsInChildren<UiScroll>().Single(s => s.Content.Find("Order m"));   // made again with the screen
                screen.Show(MissionsScreen.TabActive, "b:deaf-one");
                var last = (RectTransform)Now().Content.Find("Order b:deaf-one");
                Assert.That(last.anchoredPosition.x - Now().Slid, Is.InRange(-.5f, room - last.rect.width + .5f), "the chosen order's card is brought into sight");
                Now().SetContentWidth((int)Now().Content.sizeDelta.x, 0f);
                screen.Show(MissionsScreen.TabActive, "b:deaf-one");
                Assert.AreEqual(0f, Now().Slid, "and the player's own sliding stays when the screen is made again");
                screen.Show(MissionsScreen.TabActive, "m");
            }
            cards = hud.FrameRoot.GetComponentsInChildren<Button>().Where(b => b.name.StartsWith("Order ", System.StringComparison.Ordinal)).Select(b => (RectTransform)b.transform).ToArray();
            Assert.IsTrue(screen.TableShown);
            CollectionAssert.AreEqual(new[] { false, true, true }, new[] { "m", "s:voice-dark", "s:missing-sun" }.Select(k => Named("Order " + k).Single().GetComponentsInChildren<RawImage>().Any(p => p.name == "Picture")), "a side find's card shows a ship of its people, the main find the sign of a find");
            var words = screen.WordsRoom.rect;
            foreach (var key in cards.Select(c => c.name.Substring(6)).ToArray())   // showing an order makes the cards again
            {
                screen.Show(MissionsScreen.TabActive, key);
                foreach (var text in screen.WordsRoom.GetComponentsInChildren<UiText>())
                    Assert.LessOrEqual(-((RectTransform)text.transform).anchoredPosition.y + UiFont.Cap * text.Size, words.height + 1f, key + ": \"" + text.Text + "\" runs into the keys");
            }
        }

        [Test]
        public void TheGlassIsHandedInWithTheBigKeyAndTheMissionsKeyHasItsDot()
        {
            var save = Pilot(GameData.Load().Get(MainMission.Topic()).Where(m => m.Id != "glass-hums" && m.Id != "go-on").Select(m => m.Id).ToArray());
            save.System = "setik";
            var screen = Open(save, 844, 390, true);
            var sim = root.Driver.Sim;
            for (var id = 1; id < sim.World.NextId; id++)
                if (sim.World.Docks.Has(id) && sim.World.Docks.Get(id).Name == "Folio Station") sim.World.Bodies.Set(1, Body.At(sim.World.Bodies.Get(id).Pos));
            var key = MissionsFeature.SideKey("glass-hums");
            bool Dot() => hud.Slots.HasBadge(MissionsView.Screen, sim, 1);
            Assert.IsFalse(Dot(), "nothing in the hold");
            sim.World.Find<Hold>().Get(1).Items.Add("voidglass", 120);
            Assert.IsTrue(Dot(), "it can be handed in here");
            var wants = new System.Collections.Generic.List<CargoWant>();
            hud.Slots.Wants(sim, 1, wants);
            CollectionAssert.Contains(wants.Select(c => (c.Order, c.Have, c.Need)).ToArray(), (key, 120, 200), "the cargo window");
            screen.Show(MissionsScreen.TabActive, key);
            CollectionAssert.Contains(Words(), "SIDE STORY: THE HUSH");
            Assert.AreEqual("Hand in", screen.BigKey.Value.Label);
            screen.BigKey.Value.Click();
            root.Driver.Step(2);
            var o = sim.World.Find<Orders>().Get(1);
            Assert.AreEqual((120, 0, false), (MissionsFeature.ProgressOf(o, GameData.Load().Get(MainMission.Topic()).Single(m => m.Id == "glass-hums")), o.Progress, Dot()));
        }

        [Test]
        public void TheMapMarksThePlacesOfTheMainMissionAndOfASideOneTogether()
        {
            var save = Pilot("night-shift");
            save.Missions.Progress = 1;   // the parts of Past Mars are aboard
            save.Missions.Track = MissionsFeature.Main;
            Open(save, 1920, 1080, false);
            var marks = new System.Collections.Generic.List<MapMark>();
            hud.Slots.CollectMarks(root.Driver.Sim, 1, marks);
            CollectionAssert.IsSubsetOf(new[] { "the miners", "the Wakeful ship" }, marks.Where(m => m.Kind == MapKind.Goal).Select(m => m.Name).ToArray());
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
