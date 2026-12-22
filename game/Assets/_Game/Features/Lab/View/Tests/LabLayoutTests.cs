using System.Collections.Generic;
using System.Linq;
using GD.App.View;
using GD.Core.Sim;
using GD.Core.View;
using GD.EditorTools;
using GD.Features.Hud.View;
using GD.Features.Lab.Sim;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace GD.Features.Lab.View.Tests
{
    /// <summary>Where things stand on the Lab screen, desktop and phones: the room runs off the picture with every machine whole in it; the card stands at the bottom left, moves no plate, covers no collector, not the chosen
    /// machine nor its plate, its line crosses no plate and the news stands beside it; the longest card (the crafter with a full queue) stays on the screen.</summary>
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
        public void EveryMachineIsWholeInThePictureAndThePlatesStandOnTheScreen([Values(0, 9, 10)] int collectors)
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
                    var plate = screen.PlateRect(id);
                    Assert.IsTrue(plate.xMin >= 0 && plate.yMin >= 0 && plate.xMax <= area.x && plate.yMax <= area.y, at + " plate " + plate + " in " + area);
                    Assert.IsFalse(plate.Overlaps(screen.NewsRect), at + " plate " + plate + " under the news " + screen.NewsRect);
                    foreach (var gas in Collectors) if (plate.xMax > screen.MachineRect(gas).xMin && plate.xMin < screen.MachineRect(gas).xMax && plate.yMin < screen.MachineRect(gas).center.y)
                        Assert.LessOrEqual(plate.yMax, screen.AnchorOf(gas).y * area.y + 1f, at + " plate " + plate + " hides the head of " + gas);
                    foreach (var other in All)
                        if (other != id) Assert.IsFalse(plate.Overlaps(screen.PlateRect(other)), at + " plate over the plate of " + other);
                }
            }
        }

        [Test]
        public void TheCardStandsAtTheBottomLeftAndHidesNothingItsMachineNeeds([Values(0, 9, 10)] int collectors)
        {
            var hud = Game(collectors, out _);
            foreach (var size in Sizes)
            {
                var screen = Open(hud, size);
                var area = ((RectTransform)screen.transform).sizeDelta;
                var before = All.ToDictionary(id => id, id => screen.PlateRect(id));
                foreach (var id in All)
                {
                    screen.Pick(id);
                    var at = $"{id} {size.w}x{size.h} collectors {collectors}";
                    var card = screen.CardRect;
                    Assert.AreEqual(8f, card.x, at + ": at the left");
                    Assert.That(card.yMax, Is.EqualTo(area.y - 6).Within(1f), at + ": at the bottom");
                    Assert.That(card.yMin, Is.GreaterThanOrEqualTo(0f), at + ": on the screen");
                    foreach (var other in All) Assert.AreEqual(before[other], screen.PlateRect(other), at + ": the plate of " + other + " stays");
                    Assert.IsFalse(card.Overlaps(screen.PlateRect(id)), at + " card " + card + " over its plate " + screen.PlateRect(id));
                    Assert.IsFalse(card.Overlaps(screen.MachineRect(id)), at + " card " + card + " over its machine " + screen.MachineRect(id));
                    foreach (var gas in Collectors) Assert.IsFalse(card.Overlaps(screen.MachineRect(gas)), at + " card " + card + " over " + gas + " " + screen.MachineRect(gas));
                    Assert.IsFalse(card.Overlaps(screen.NewsRect), at + " card " + card + " under the news " + screen.NewsRect);
                    Assert.IsNotEmpty(screen.Links, at + ": a line to its plate");
                    foreach (var piece in screen.Links)
                        foreach (var other in All)
                            if (other != id) Assert.IsFalse(piece.Overlaps(screen.PlateRect(other)), at + " line " + piece + " over the plate of " + other + " " + screen.PlateRect(other));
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
    }
}
