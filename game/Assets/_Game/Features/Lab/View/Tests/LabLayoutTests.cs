using System.Collections.Generic;
using System.Linq;
using GD.App.View;
using GD.Core.Sim;
using GD.Core.View;
using GD.EditorTools;
using GD.Features.Hud.View;
using GD.Features.Lab.Sim;
using GD.UI;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace GD.Features.Lab.View.Tests
{
    /// <summary>Where things stand on the Lab screen, desktop and phones: the room runs off the picture with every machine whole in it; the card hangs on the big screen on the other side
    /// of the room than its machine; every display is whole, alone and large enough to read; the longest card (the crafter with a full queue) stays on the screen.</summary>
    public class LabLayoutTests
    {
        static readonly (int w, int h, bool big)[] Sizes = { (1920, 1080, false), (1920, 1200, false), (2340, 1080, true), (2532, 1170, true), (2048, 1536, false) };
        static readonly string[] All = { "hydrogen", "helium", "neon", "xenon", "crafter", "rack", "store", "desk", "specimen" };
        static readonly string[] Collectors = { "hydrogen", "helium", "neon", "xenon" };

        [OneTimeSetUp]
        public void Bake() => Assert.IsEmpty(DataBake.Run(), "data/ has problems");

        [TearDown]
        public void Clean() => EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        /// <summary>The game with a full queue of three at the crafter (and, <paramref name="collectors"/> above 0, every collector at that level and the machines at their top one: 9 has the longest price, gas, Lode, Antimatter and hours; 10 is the top).</summary>
        static HudView Game(int collectors, out GameRoot root)
        {
            EditorSceneManager.OpenScene(ProjectSetup.BootScene);
            root = Object.FindAnyObjectByType<GameRoot>();
            root.Show();
            root.Driver.Freeze();
            root.Driver.Step(2);
            var sim = root.Driver.Sim;
            sim.Send(new Command(LabFeature.AwayOf(18000), 1));
            root.Driver.Step(2);
            for (var i = 0; i < 3; i++) sim.Send(new Command(LabFeature.CraftOf("cell"), 1));
            root.Driver.Step(2);
            var room = LabFeature.RoomOf(sim.World, 1);
            Assert.AreEqual(3, room.QueueCount);
            if (collectors > 0) { for (var g = 0; g < room.Plan.Gases; g++) room.Level[g] = collectors; foreach (var id in new[] { "crafter", "rack", "store", "desk" }) room.Level[room.Plan.PartOf(id)] = room.Plan.MachineLevels; room.Version++; }
            var hud = Object.FindAnyObjectByType<HudView>();
            hud.Draw();
            return hud;
        }

        static LabScreen Open(HudView hud, (int w, int h, bool big) size)
        {
            hud.Close();
            hud.DrawThrough(Object.FindAnyObjectByType<GameCamera>().Camera, size.w, size.h, size.big);
            hud.Open(LabView.Screen);
            var screen = hud.FrameRoot.GetComponentInChildren<LabScreen>();
            screen.Tick(0f, true);
            return screen;
        }

        [Test]
        public void EveryMachineAndItsDisplayAreWholeInThePictureAndTheWordsAreLarge([Values(0, 9, 10)] int collectors)
        {
            var hud = Game(collectors, out _);
            foreach (var size in Sizes)
            {
                var screen = Open(hud, size);
                var area = ((RectTransform)screen.transform).sizeDelta;
                foreach (var id in All)
                {
                    var at = $"{id} {size.w}x{size.h} collectors {collectors}";
                    var box = screen.MachineRect(id);
                    Assert.IsTrue(box.width > 0 && box.xMin >= 0 && box.yMin >= 0 && box.xMax <= area.x && box.yMax <= area.y, at + " machine " + box + " in " + area);
                    var display = screen.DisplayRect(id);
                    Assert.IsTrue(display.width > 0 && display.xMin >= 0 && display.yMin >= 0 && display.xMax <= area.x && display.yMax <= area.y, at + " display " + display + " in " + area);
                    Assert.IsFalse(display.Overlaps(screen.NewsRect), at + " display " + display + " under the news " + screen.NewsRect);
                    foreach (var other in All)
                        if (other != id) Assert.IsFalse(display.Overlaps(screen.DisplayRect(other)), at + " display over the display of " + other);
                    Debug.Log($"LAB DISPLAY {at}: {display.width:0} x {display.height:0}, words {screen.DisplaySize(id):0.00}");
                    if (size.big) Assert.GreaterOrEqual(screen.DisplaySize(id), 1.8f, at + ": words as large as the HUD's on a phone");
                }
            }
        }

        [Test]
        public void TheCardHangsOnTheOtherSideAndHidesNothingOfItsMachine([Values(0, 9, 10)] int collectors)
        {
            var hud = Game(collectors, out _);
            foreach (var size in Sizes)
            {
                var screen = Open(hud, size);
                using var pause = size.h == 1080 && !size.big ? null : ShipPicture.Undrawn();   // drawn once as it opened; every machine is drawn in the first size
                var area = ((RectTransform)screen.transform).sizeDelta;
                foreach (var id in All)
                {
                    screen.Pick(id);
                    var at = $"{id} {size.w}x{size.h} collectors {collectors}";
                    var card = screen.CardRect;
                    var self = screen.MachineRect(id);
                    Assert.IsTrue(screen.BoardShown, at + ": on the big screen");
                    Assert.AreEqual(self.center.x < area.x * .6f, card.center.x > area.x / 2f, at + ": on the other side of the room than its machine");
                    Assert.IsTrue(card.xMin >= 8 && card.yMin >= 8 && card.xMax <= area.x - 8 && card.yMax <= area.y - 6, at + ": whole on the screen " + card);
                    Assert.IsFalse(card.Overlaps(self), at + " card " + card + " over its machine " + self);
                    Assert.IsFalse(card.Overlaps(screen.DisplayRect(id)), at + " card " + card + " over its machine's display");
                    Assert.AreEqual(Rect.zero, screen.NewsRect, at + ": the card says it itself");
                }
            }
        }

        [Test]
        public void TheCraftersFullQueueHasItsThreeKeysAndShowsWholeOnADesktop()
        {
            var hud = Game(0, out _);
            foreach (var size in Sizes)
            {
                var screen = Open(hud, size);
                screen.Pick("crafter");
                Assert.AreEqual(3, screen.GetComponentsInChildren<Button>(true).Count(b => b.name == "Button X"), "a take-out key per job");
                var scroll = screen.GetComponentsInChildren<ScrollRect>(true).Single();
                if (!size.big) Assert.LessOrEqual(scroll.content.sizeDelta.y, scroll.viewport.sizeDelta.y, "no scrolling on a desktop");
                Assert.GreaterOrEqual(scroll.viewport.sizeDelta.y, size.big ? hud.Slots.TapMin : 22f, "room for a key at least");
            }
        }

        /// <summary>The user, 2027-01-01 (#577): crafting shows pictures, and every count fits the screen.</summary>
        [Test]
        public void TheShelfShowsPicturesAndEveryCountWithoutScrolling([Values(0, 10)] int collectors)
        {
            var hud = Game(collectors, out var root);
            var room = LabFeature.RoomOf(root.Driver.Sim.World, 1);
            foreach (var size in Sizes)
            {
                var screen = Open(hud, size);
                screen.Pick("crafter");
                var scroll = screen.GetComponentsInChildren<ScrollRect>(true).Single();
                var list = scroll.content;
                var at = $"{size.w}x{size.h}, level {collectors}";
                for (var r = 0; r < room.Plan.Recipes; r++) Assert.IsTrue(list.Find("Recipe " + room.Plan.RecipeId[r]).GetComponentInChildren<RawImage>().texture, at + ": a picture of " + room.Plan.RecipeId[r]);
                Assert.IsTrue(list.Find("Large").GetComponentInChildren<RawImage>().texture, at + ": the large picture");
                foreach (RectTransform part in list)
                {
                    var words = part.GetComponent<UiText>();
                    if (part.name != "Button X" && part.name != "Large" && !(words && (words.Text.StartsWith("QUEUE") || words.Text.StartsWith("IN STORE")))) continue;
                    Assert.LessOrEqual(-part.anchoredPosition.y + (words ? 9f : part.sizeDelta.y), scroll.viewport.sizeDelta.y + .5f, $"{at}: {part.name} is below the card's edge");
                }
                list.Find("Recipe " + LabPlan.PartsId).GetComponent<Button>().onClick.Invoke();
                Assert.AreEqual(room.Plan.RecipeOf(LabPlan.PartsId), screen.Made, "a press on a picture shows it large");
                list = screen.GetComponentsInChildren<ScrollRect>(true).Single().content;
                list.Find("Recipe " + LabPlan.CellId).GetComponent<Button>().onClick.Invoke();
            }
        }
    }
}
