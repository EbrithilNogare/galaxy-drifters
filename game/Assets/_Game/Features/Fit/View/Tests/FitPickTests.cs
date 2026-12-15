using System.Collections.Generic;
using GD.App.View;
using GD.Core.Sim;
using GD.Core.View;
using GD.EditorTools;
using GD.Features.Fit.Sim;
using GD.Features.Hud.View;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace GD.Features.Fit.View.Tests
{
    /// <summary>Which module a pointer is on in the Fit picture (playtest 4: a click on a fitted module took out another one). The picture is 3D, so a module stands above the floor tile it is on and its picture is
    /// shifted up the screen from that tile (more the lower the camera): a click on what the player sees must pick that module, whatever the camera angle (data/fit.json viewAngle, 80 by default; the tests also run
    /// the old 45) and on any layer (a deck, the hull). The tests project points of the module's own model through the picture's camera onto the screen, as a pointer would meet them, and ask the screen.</summary>
    public class FitPickTests
    {
        [OneTimeSetUp]
        public void Bake() => Assert.IsEmpty(DataBake.Run(), "data/ has problems");

        [TearDown]
        public void Clean()
        {
            FitScreen.ViewAngle = null;
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }

        static HudView Game(out GameRoot root)
        {
            EditorSceneManager.OpenScene(ProjectSetup.BootScene);
            root = Object.FindAnyObjectByType<GameRoot>();
            root.Show();
            root.Driver.Freeze();
            root.Driver.Step(2);
            foreach (var sol in Object.FindObjectsByType<GD.Features.Sol.View.SolView>(FindObjectsSortMode.None)) sol.Draw();
            var hud = Object.FindAnyObjectByType<HudView>();
            hud.Draw();
            return hud;
        }

        /// <summary>The Max Fighter (two decks of 4 × 7) with a 2 × 2 shield, a 1 × 2 cargo, a repair bot beside them, a generator, a laser and a thruster fitted.</summary>
        static HudView Fitted(out GameRoot root, out FitRules rules, out List<Placed> fitting)
        {
            var hud = Game(out root);
            var sim = root.Driver.Sim;
            sim.World.Ships.Get(1).Class = "maxf";
            root.Driver.Step(2);
            var stock = Locker.Of(sim.World, 1).Items;
            stock.Add("shield", 3, 1); stock.Add("cargo", 2, 1); stock.Add("repair", 1, 2); stock.Add("generator", 2, 1); stock.Add("laser", 1, 2); stock.Add("thruster", 1, 1);
            void Put(string module, int mark, int cell) => sim.Send(new Command(FitFeature.PlaceOf(module, mark), 1, new Vec2(cell, 0)));
            Put("shield", 3, 0); Put("cargo", 2, 2); Put("repair", 1, 3); Put("repair", 1, 7); Put("generator", 2, 9); Put("laser", 1, 60); Put("laser", 1, 61); Put("thruster", 1, 56);
            root.Driver.Step(2);
            Snapshot.DrawAll(root);
            var data = GameData.Load();
            rules = new FitRules(data);
            fitting = FitFeature.Of(sim.World.Find<Fitted>().Get(1), "maxf");
            Assert.GreaterOrEqual(fitting.Count, 7, "the test's fitting was made");
            return hud;
        }

        static IEnumerable<Vector3> Points(Bounds b)
        {
            yield return b.center;
            var top = b.center + Vector3.up * b.extents.y;
            yield return top;
            foreach (var (sx, sz) in new[] { (-1, -1), (1, -1), (1, 1), (-1, 1) }) yield return top + new Vector3(sx * b.extents.x * .6f, 0f, sz * b.extents.z * .6f);
        }

        void Check(FitScreen screen, FitRules rules, List<Placed> fitting, string what, int minimum)
        {
            var shape = rules.Ship("maxf").Shape;
            var models = screen.Models();
            Assert.GreaterOrEqual(models.Count, minimum, what + ": the fitted modules are drawn");
            foreach (var (cell, box) in models)
            {
                var module = rules.At(shape, fitting, cell);
                Assert.GreaterOrEqual(module, 0, $"{what}: cell {cell} holds a module");
                foreach (var p in Points(box))
                {
                    var hit = screen.PlaceAt(screen.ScreenOf(p, null), null);
                    Assert.AreEqual(module, rules.At(shape, fitting, hit), $"{what}: the point {p - box.center} of {fitting[module].Module} (cell {cell}) picked cell {hit}, which is {(rules.At(shape, fitting, hit) is var i && i >= 0 ? fitting[i].Module : "nothing")}");
                }
            }
        }

        [TestCase(80f)]
        [TestCase(45f)]
        public void AClickOnAFittedModulePicksThatModelOnADeckAndOnTheHull(float angle)
        {
            FitScreen.ViewAngle = angle;
            var hud = Fitted(out _, out var rules, out var fitting);
            hud.Open(FitView.Screen);
            var screen = hud.FrameRoot.GetComponentInChildren<FitScreen>();
            screen.ShowLayer(0);
            Check(screen, rules, fitting, $"{angle}° deck 1", 5);
            screen.ShowLayer(rules.Ship("maxf").Shape.Floors);
            Check(screen, rules, fitting, $"{angle}° hull", 2);
        }

        [Test]
        public void ABareFloorPointStillPicksItsTile()
        {
            var hud = Fitted(out _, out var rules, out _);
            hud.Open(FitView.Screen);
            var screen = hud.FrameRoot.GetComponentInChildren<FitScreen>();
            screen.ShowLayer(0);
            foreach (var (cell, at) in screen.Places())
                if (cell < rules.Ship("maxf").Shape.Inner && screen.Models().TrueForAll(m => m.cell != cell && !m.box.Contains(at)))
                    Assert.AreEqual(cell, screen.PlaceAt(screen.ScreenOf(at, null), null), "the middle of an empty tile picks it");
        }

        [Test]
        public void ADragEndedOnTheListLeavesNoCopyOfTheModule()
        {
            var hud = Fitted(out var root, out _, out _);
            hud.Open(FitView.Screen);
            var screen = hud.FrameRoot.GetComponentInChildren<FitScreen>();
            screen.ShowLayer(2);   // the hull: the laser on slot 60
            Assert.AreEqual(2, screen.VisibleModels("laser", 1), "two lasers are fitted and drawn");
            var gun = screen.Models().Find(m => m.cell == 60);
            Assert.IsTrue(screen.BeginMove(60, screen.ScreenOf(gun.box.center, null), null));
            var onShip = screen.ScreenOf(gun.box.center + Vector3.right * 2f, null);
            screen.Drag(onShip, null);
            Assert.AreEqual(2, screen.VisibleModels("laser", 1), "carried: the one in hand shows, the one picked up is hidden");
            screen.Drag(onShip + Vector2.right * 4000f, null);   // off the picture, over the list
            screen.DropOnList();
            screen.EndDrag();
            Assert.IsFalse(screen.HasGhost, "the 2D picture of the module in hand is gone");
            Assert.AreEqual(1, screen.VisibleModels("laser", 1), "released over the list: only the other laser is drawn, no copy of the one taken out");
            root.Driver.Step(2);
            hud.Draw();
            Assert.AreEqual(1, screen.VisibleModels("laser", 1), "and after the Sim has taken it out");
        }

        /// <summary>A point of the picture (as a screen position) where no tile is: a drop there lands on nothing.</summary>
        static Vector2 EmptySpot(FitScreen screen, Vector2 from)
        {
            for (var k = 0; k < 400; k += 10)
                foreach (var dir in new[] { Vector2.up, Vector2.down, Vector2.left, Vector2.right })
                {
                    var p = from + dir * k;
                    if (screen.PlaceAt(p, null) < 0) return p;
                }
            Assert.Fail("no empty spot near the ship");
            return from;
        }

        [Test]
        public void ADragReleasedOnNothingAfterTheDropLeavesNoCopyEither()
        {
            var hud = Fitted(out var root, out _, out _);
            hud.Open(FitView.Screen);
            var screen = hud.FrameRoot.GetComponentInChildren<FitScreen>();
            screen.ShowLayer(2);
            var gun = screen.Models().Find(m => m.cell == 60);
            var start = screen.ScreenOf(gun.box.center, null);
            Assert.IsTrue(screen.BeginMove(60, start, null));
            var nowhere = EmptySpot(screen, start + Vector2.right * 30f);
            screen.Drag(nowhere, null);
            screen.DropOnShip(nowhere, null);   // the drop handler of the picture runs before the end of the drag
            screen.EndDrag();
            Assert.IsFalse(screen.Dragging);
            Assert.AreEqual(2, screen.VisibleModels("laser", 1), "nothing was taken: both lasers are back where they were, none doubled");
            Assert.IsTrue(screen.Models().Exists(m => m.cell == 60), "the turret is in its slot at once, not after the Sim's answer");
            root.Driver.Step(2);
            hud.Draw();
            Assert.AreEqual(2, screen.VisibleModels("laser", 1));
        }

        [Test]
        public void ADropTheSimWouldRefuseSendsNothingAndShowsTheTurretInPlaceAtOnce()
        {
            var hud = Fitted(out var root, out var rules, out var fitting);
            var sim = root.Driver.Sim;
            sim.World.Ships.Get(1).CombatUntil = sim.Tick + 1000;   // in combat: "Not during combat."
            hud.Open(FitView.Screen);
            var screen = hud.FrameRoot.GetComponentInChildren<FitScreen>();
            screen.ShowLayer(2);
            var gun = screen.Models().Find(m => m.cell == 60);
            var start = screen.ScreenOf(gun.box.center, null);
            Assert.IsTrue(screen.BeginMove(60, start, null));
            screen.Drag(screen.ScreenOf(gun.box.center + Vector3.right * 2f, null), null);
            screen.Drag(start + Vector2.right * 4000f, null);   // over the list
            screen.DropOnList();
            screen.EndDrag();
            Assert.AreEqual(2, screen.VisibleModels("laser", 1), "refused: no copy, the turret is drawn where it is, with no wait for the Sim");
            Assert.IsTrue(screen.Models().Exists(m => m.cell == 60));
            var count = fitting.Count;
            root.Driver.Step(3);
            hud.Draw();
            Assert.AreEqual(count, FitFeature.Of(sim.World.Find<Fitted>().Get(1), "maxf").Count, "nothing was sent: the fitting is as it was");
            Assert.IsTrue(screen.Models().Exists(m => m.cell == 60));
            Assert.AreEqual(2, screen.VisibleModels("laser", 1));
            // the same for a move to another slot
            Assert.IsTrue(screen.BeginMove(60, start, null));
            var free = screen.Places().Find(p => p.cell == 65);
            var there = screen.ScreenOf(free.at, null);
            screen.Drag(there, null);
            screen.DropOnShip(there, null);
            screen.EndDrag();
            Assert.AreEqual(2, screen.VisibleModels("laser", 1), "a refused move: no copy on slot 65");
            Assert.IsTrue(screen.Models().Exists(m => m.cell == 60) && !screen.Models().Exists(m => m.cell == 65));
        }

        [Test]
        public void ADropOnASlotThatTheRulesRefuseSendsNothingAndLeavesNoCopy()
        {
            var hud = Fitted(out var root, out _, out var fitting);
            Locker.Of(root.Driver.Sim.World, 1).Items.Add("thruster", 1, 1);   // a spare engine: it does not go in the grid
            hud.Open(FitView.Screen);
            var screen = hud.FrameRoot.GetComponentInChildren<FitScreen>();
            screen.ShowLayer(0);
            var before = screen.VisibleModels("thruster", 1);
            var cell = screen.Places().Find(p => p.cell == 20);   // an empty cell of the grid
            screen.Carry("thruster", 1, 20);
            Assert.AreEqual(0, screen.Layer, "an engine is carried over the decks");
            screen.DropOnShip(screen.ScreenOf(cell.at, null), null);
            screen.EndDrag();
            Assert.AreEqual(before, screen.VisibleModels("thruster", 1), "refused: no engine copy stays on the grid");
            var count = fitting.Count;
            root.Driver.Step(3);
            hud.Draw();
            Assert.AreEqual(count, FitFeature.Of(root.Driver.Sim.World.Find<Fitted>().Get(1), "maxf").Count, "nothing was sent");
            Assert.AreEqual(before, screen.VisibleModels("thruster", 1));
        }

        [Test]
        public void AModuleDroppedOnAnEmptySlotIsDrawnOnceAtItsNewPlaceUntilTheSimAnswersAndAfter()
        {
            var hud = Fitted(out var root, out _, out _);
            hud.Open(FitView.Screen);
            var screen = hud.FrameRoot.GetComponentInChildren<FitScreen>();
            screen.ShowLayer(2);
            var gun = screen.Models().Find(m => m.cell == 60);
            var free = screen.Places().Find(p => p.cell == 65);   // an empty laser slot
            Assert.IsTrue(screen.BeginMove(60, screen.ScreenOf(gun.box.center, null), null));
            var there = screen.ScreenOf(free.at, null);
            screen.Drag(there, null);
            screen.DropOnShip(there, null);
            screen.EndDrag();
            Assert.AreEqual(2, screen.VisibleModels("laser", 1), "dropped on slot 65: the one landed there and the other laser, the picked one is not drawn twice");
            root.Driver.Step(2);
            hud.Draw();
            Assert.AreEqual(2, screen.VisibleModels("laser", 1), "after the Sim moved it");
            Assert.IsTrue(screen.Models().Exists(m => m.cell == 65) && !screen.Models().Exists(m => m.cell == 60), "now on slot 65 and not on 60");
        }
    }
}
