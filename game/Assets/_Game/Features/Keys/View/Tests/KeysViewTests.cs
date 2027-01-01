using System.Collections.Generic;
using System.Linq;
using GD.App.View;
using GD.Core.Sim;
using GD.Core.View;
using GD.EditorTools;
using GD.Features.Hud.View;
using GD.Features.Keys.Sim;
using GD.UI;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;

namespace GD.Features.Keys.View.Tests
{
    /// <summary>The fight keys on the real game: the bar shows what the pilot owns, in their order, and nothing to a new one; a digit and a press fire, the lock lets a key be dragged and nothing fire; it covers no other part of the HUD;
    /// the page Shots sells what the station has (KeysViewTests.Shop.cs).</summary>
    public partial class KeysViewTests
    {
        GameRoot root;
        HudView hud;
        KeysView view;
        FightKey[] all;

        Simulation Sim => root.Driver.Sim;
        List<BarKey> Bar => view.Bar.Keys;
        string Shown => string.Join(" ", Bar.Select(k => k.Key.Id));
        bool Chosen(string id) => KeysFeature.Chosen(Sim.World, 1, all.Single(k => k.Id == id));
        int Count(string id) => KeysFeature.Count(Sim.World, 1, all.Single(k => k.Id == id));

        [OneTimeSetUp]
        public void Bake() => Assert.IsEmpty(DataBake.Run(), "data/ has problems");

        [TearDown]
        public void Clean() => EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        void Game(params (string, int)[] held)
        {
            EditorSceneManager.OpenScene(ProjectSetup.BootScene);
            root = Object.FindAnyObjectByType<GameRoot>();
            root.Show();
            root.Driver.Freeze();
            root.Driver.Step(4);
            hud = Object.FindAnyObjectByType<HudView>();
            view = Object.FindAnyObjectByType<KeysView>();
            all = FightKey.All(GameData.Load());
            if (held.Length > 0) Sim.Systems.ToArray().OfType<KeysSystem>().Single().Load(Sim, 1, new SaveData { Keys = new KeysSave { Shot = "normal", Held = held.Select(h => new SavedCount(h.Item1, h.Item2)).ToList() } }, 0);
            Size(1920, 1080, false);
        }

        void Size(int w, int h, bool phone)
        {
            hud.DrawThrough(Object.FindAnyObjectByType<Camera>(), w, h, phone);
            hud.Draw();
            view.DrawThrough(Object.FindAnyObjectByType<Camera>(), w, h, phone);
        }

        void Step(int ticks = 1) { root.Driver.Step(ticks); view.Draw(); }

        [Test]
        public void ANewPilotSeesNoBar()
        {
            Game();
            Assert.IsEmpty(Bar);
            Assert.IsNull(view.Bar.Lock);
            Assert.AreEqual(0f, hud.Slots.BottomUnder("nobody"), "it takes no room either");
            view.Digit(1);
            Step();
            Assert.IsNull(view.Says, "a digit means nothing yet");
        }

        [Test]
        public void TheKeysStandInThePilotsOrderWithTheirCharges()
        {
            Game(("cell", 2), ("boost1", 57), ("normal", 0), ("leech", 0), ("dark", 5));
            Assert.AreEqual("cell boost1 normal dark", Shown);
            CollectionAssert.AreEqual(new[] { "2", "57", "", "5" }, Bar.Select(k => k.Charges));
            CollectionAssert.AreEqual(new[] { "1", "2", "3", "4" }, Bar.Select(k => k.Digit));
            CollectionAssert.AreEqual(new[] { false, false, true, false }, Bar.Select(k => k.Button.On), "the chosen shot is lit");
            for (var i = 1; i < Bar.Count; i++) Assert.Greater(Bar[i].At.x, Bar[i - 1].At.x + Bar[i].Frame.sizeDelta.x);
            Size(2340, 1080, true);
            Assert.IsNull(Bar[0].Digit, "no digits on a phone");
        }

        [Test]
        public void ADigitAndAPressFire()
        {
            Game(("normal", 0), ("boost1", 3), ("leech", 2));
            view.Digit(2);
            Step(2);
            Assert.IsTrue(Chosen("boost1") && Bar[1].Button.On && !Bar[0].Button.On);
            Bar[0].Button.Button.onClick.Invoke();
            Step(2);
            Assert.IsTrue(Chosen("normal") && Bar[0].Button.On);
            view.Digit(3);
            Step(3);
            Assert.AreEqual(("1", 1), (Bar[2].Charges, Count("leech")));
            Assert.Greater(Bar[2].Dark, .9f, "it rests");
            Assert.Greater(Bar[2].Light, .9f, "and works");
            Step(Simulation.Ticks(10f));
            Assert.That(Bar[2].Dark, Is.EqualTo(KeysFeature.RestShare(Sim.World, 1, Bar[2].Key)).Within(1e-4f).And.InRange(.45f, .55f), "half of the rest is over");
            Assert.AreEqual(0f, Bar[2].Light);
            view.Digit(3);
            Step(2);
            Assert.AreEqual(("Not ready yet.", 1), (view.Says, Count("leech")), "the Sim's words");
            view.Digit(9);
            Assert.AreEqual(1, Count("leech"), "no such place");
        }

        [Test]
        public void NoDigitFiresUnderAnOpenScreen()
        {
            Game(("normal", 0), ("boost1", 3));
            hud.Open("Settings");
            view.Digit(2);
            Step(2);
            Assert.IsFalse(Chosen("boost1"));
            hud.Close();
            view.Digit(2);
            Step(2);
            Assert.IsTrue(Chosen("boost1"));
        }

        /// <summary>A finger that goes down on a key, moves to another place of the bar and lets go.</summary>
        void Swipe(int from, int to)
        {
            BarKey key = Bar[from];
            var cam = view.Root.Canvas.worldCamera;
            Vector2 At(int i) => RectTransformUtility.WorldToScreenPoint(cam, Bar[i].Frame.position);
            Vector2 start = At(from), end = At(to);
            var e = new PointerEventData(null) { pressPosition = start, position = start + (end - start) * .1f, pointerPressRaycast = new RaycastResult { module = view.Root.GetComponent<BaseRaycaster>() }, eligibleForClick = true };
            key.OnBeginDrag(e);
            Assert.AreEqual(!view.Bar.Open, e.eligibleForClick, "letting go after a move is no press");
            e.position = end;
            key.OnDrag(e);
            key.OnEndDrag(e);
        }

        [Test]
        public void OnlyTheOpenLockLetsAKeyMoveAndThenNoneFires()
        {
            Game(("normal", 0), ("boost1", 3), ("leech", 2), ("cell", 1));
            Swipe(3, 0);
            Step(2);
            Assert.AreEqual("normal boost1 leech cell", Shown, "the lock is shut");
            view.Bar.Lock.Button.onClick.Invoke();
            view.Draw();
            Assert.IsTrue(view.Bar.Open);
            Swipe(3, 0);
            Assert.AreEqual("cell normal boost1 leech", Shown, "at once");
            Step(2);
            Assert.AreEqual("cell normal boost1 leech", Shown, "and the Sim has it");
            Swipe(0, 2);
            Step(2);
            Assert.AreEqual("normal boost1 cell leech", Shown);
            CollectionAssert.AreEqual(new[] { "1", "2", "3", "4" }, Bar.Select(k => k.Digit));
            view.Digit(2);
            Bar[1].Button.Button.onClick.Invoke();
            Step(2);
            Assert.IsFalse(Chosen("boost1"), "no key fires while the lock is open");
            Assert.AreEqual(KeysView.ShutIt, view.Says);
            view.Bar.Lock.Button.onClick.Invoke();
            view.Draw();
            view.Digit(2);
            Step(2);
            Assert.IsTrue(Chosen("boost1"));
            Swipe(0, 3);
            Step(2);
            Assert.AreEqual("normal boost1 cell leech", Shown, "shut again: the order stays");
        }

        [TestCase(1920, 1080, false)] [TestCase(1024, 600, false)] [TestCase(2340, 1080, true)] [TestCase(1334, 750, true)] [TestCase(1600, 720, true)] [TestCase(844, 390, true)]
        public void TheBarCoversNothingElse(int w, int h, bool phone)
        {
            Game(("normal", 0), ("boost1", 100), ("boost2", 100), ("boost3", 100), ("dark", 100), ("leech", 100), ("cell", 100));
            foreach (var panel in new[] { 0f, 90f })
            {
                hud.Slots.Bottom("daily", panel);   // the daily reward's panel stands under it
                foreach (var corner in new[] { 0f, 1f })
                {
                    foreach (var id in new[] { "bell", "cloak", "robot" }) hud.Slots.Corner(id, corner);   // all three module keys
                    Size(w, h, phone);
                    var box = view.Bar.Box;
                    Assert.AreEqual(7, Bar.Count);
                    Assert.GreaterOrEqual(box.xMin, 8f, "on the screen");
                    Assert.LessOrEqual(box.xMax, CornerSpot.Left(hud.Slots, view.Root), "left of the keys at the right");
                    Assert.LessOrEqual(box.yMax, view.Root.Height - panel, "on the panel");
                    Assert.Greater(hud.Slots.BottomUnder("jump"), panel + box.height, "what comes after stands on both");
                    foreach (var part in hud.Slots.TopTaken) Assert.IsFalse(part.Overlaps(box), "a part of the HUD at " + part);
                    if (phone) Assert.GreaterOrEqual(Bar[0].Frame.sizeDelta.y, hud.Slots.TapMin, "a finger high");
                    var share = ShipLabels.Floor;
                    Assert.Greater(ShipLabels.FloorAt(share.center.x, 0f), 0f);
                    Assert.AreEqual(0f, ShipLabels.FloorAt(share.xMax + .02f, .01f), "beside it names stand where they did");
                }
            }
        }

        [Test]
        public void EveryKeyHasItsIcon()
        {
            foreach (var key in FightKey.All(GameData.Load())) CollectionAssert.Contains(Icons.Ids, BarKey.IconOf(key));
        }
    }
}
