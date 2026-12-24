using System.Collections.Generic;
using System.Linq;
using GD.App.View;
using GD.Core.Sim;
using GD.Core.View;
using GD.EditorTools;
using GD.Features.Fit.Sim;
using GD.Features.Hud.View;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace GD.Features.Fit.View.Tests
{
    /// <summary>The Fit screen's pointer state machine (<see cref="FitInput"/>, playtest 5) on the real game with a fake pick function: a position says its own cell (<see cref="At"/>), off the grid (<see cref="Off"/>) or over the
    /// list (<see cref="List"/>), so every path of a drag is driven exactly. After every path the Sim's fitting holds the module in exactly one place (or none after a take-out) and the picture draws it once, at once and after the Sim answered.</summary>
    public class FitInputTests
    {
        const float Base = 5000f;
        static Vector2 At(int cell, float dy = 0f) => new Vector2(Base + cell * 100f + 50f, dy);
        static readonly Vector2 Off = new Vector2(100f, 0f), List = new Vector2(4500f, 0f);

        [OneTimeSetUp]
        public void Bake() => Assert.IsEmpty(DataBake.Run(), "data/ has problems");

        [TearDown]
        public void Clean() => EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        sealed class Rig
        {
            public HudView Hud;
            public GameRoot Root;
            public FitScreen Screen;
            public FitRules Rules;
            public Simulation Sim => Root.Driver.Sim;
            public FitInput Input => Screen.Input;
            public List<Placed> Fitting => FitFeature.Of(Sim.World.Find<Fitted>().Get(1), "maxf");
            public long Version => Sim.World.Find<Fitted>().Get(1).Version;
            public int Count(string module) => Fitting.Count(p => p.Module == module);
            public void Settle() { Root.Driver.Step(3); Hud.Draw(); }

            /// <summary>Press on <paramref name="from"/>, move out of the click threshold and on to <paramref name="to"/>, and (when <paramref name="release"/>) let go there.</summary>
            public void Drag(FitInput.Origin origin, string module, Vector2 from, Vector2 to, bool release = true)
            {
                Input.Press(origin, module, 1, from, null);
                Input.Move(from + Vector2.left * 40f);   // out of the click threshold, on the same cell, not vertical in the list
                Input.Move(to);
                if (release) Input.Release(to);
            }

            public void DragShip(int cell, Vector2 to, bool release = true) => Drag(FitInput.Origin.Ship, null, At(cell), to, release);

            /// <summary>What every path must leave: nothing in hand or dragged, no picture of a module in hand, and the module drawn exactly <paramref name="expect"/> times, now and after the Sim answered.</summary>
            public void Rested(string module, int expect, string what)
            {
                Assert.AreEqual(FitInput.Phase.Idle, Input.State, what + ": the machine is idle");
                Assert.IsFalse(Screen.Dragging, what + ": not dragging");
                Assert.IsFalse(Screen.HasGhost, what + ": no picture of the module under the pointer");
                Assert.AreEqual(expect, Screen.VisibleModels(module, 1), what + ": drawn " + expect + " time(s) at once");
                Settle();
                Assert.AreEqual(expect, Count(module), what + ": the Sim's fitting holds " + expect);
                Assert.AreEqual(expect, Screen.VisibleModels(module, 1), what + ": drawn " + expect + " time(s) after the Sim answered");
            }
        }

        /// <summary>The Max Fighter of <see cref="FitPickTests"/> plus a spare Repair Bot, Thruster and Pulse Laser in the hold, the Fit screen open on <paramref name="layer"/> and the fake pick installed.</summary>
        static Rig Open(int layer, bool fake = true)
        {
            var rig = new Rig { Hud = FitPickTests.Fitted(out var root, out var rules, out _), Root = root, Rules = rules };
            var items = Locker.Of(root.Driver.Sim.World, 1).Items;
            items.Add("repair", 1, 1); items.Add("thruster", 1, 1); items.Add("laser", 1, 1);
            rig.Hud.Open(FitView.Screen);
            rig.Screen = rig.Hud.FrameRoot.GetComponentInChildren<FitScreen>();
            rig.Screen.ShowLayer(layer);
            if (fake) rig.Input.Pick = (p, c) => p.x < Base ? -1 : (int)((p.x - Base) / 100f);
            rig.Input.OverList = (p, c) => p.x > 4000f && p.x < Base;
            return rig;
        }

        [Test]
        public void AFittedModelDraggedToAFreePlaceMovesAndIsNeverDrawnTwice()
        {
            var rig = Open(2);
            rig.DragShip(60, At(65), release: false);
            Assert.IsTrue(rig.Screen.Dragging);
            Assert.IsFalse(rig.Screen.Models().Exists(m => m.cell == 60), "carried: the original on slot 60 is hidden");
            Assert.AreEqual(2, rig.Screen.VisibleModels("laser", 1), "carried: the one in hand and the other laser, not three");
            rig.Input.Release(At(65));
            rig.Rested("laser", 2, "move to slot 65");
            Assert.IsTrue(rig.Fitting.Exists(p => p.Cell == 65) && !rig.Fitting.Exists(p => p.Cell == 60), "now on slot 65 and not on 60");
        }

        [Test]
        public void ADropOnACellTheRulesRefuseSendsNothingAndTheModuleGoesBack()
        {
            var rig = Open(2);
            var version = rig.Version;
            rig.DragShip(60, At(20));   // a laser on a cell of the grid
            rig.Rested("laser", 2, "laser on a grid cell");
            Assert.AreEqual(version, rig.Version, "nothing was sent");
            Assert.IsTrue(rig.Screen.Models().Exists(m => m.cell == 60), "the laser is back on slot 60 at once");
        }

        [Test]
        public void ADropOnAFittedModuleSwapsTwoAndLeavesBothOnce()
        {
            var rig = Open(2);
            rig.DragShip(60, At(61));
            rig.Rested("laser", 2, "laser onto laser");
            Assert.IsTrue(rig.Fitting.Exists(p => p.Cell == 60) && rig.Fitting.Exists(p => p.Cell == 61));
            rig = Open(0);
            var inner = rig.Fitting.Count(p => rig.Rules.Module(p.Module).Kind == SlotKind.Inner);
            rig.DragShip(3, At(7));   // a Repair Bot onto the other one
            rig.Settle();
            Assert.AreEqual(inner, rig.Fitting.Count(p => rig.Rules.Module(p.Module).Kind == SlotKind.Inner), "a swap of two on the grid loses none");
            Assert.AreEqual(2, rig.Count("repair"));
        }

        [TestCase("off the grid", 1)]
        [TestCase("over the list", 2)]
        public void AFittedModuleDroppedOffTheGridIsTakenOut(string where, int which)
        {
            var rig = Open(2);
            var free = FitRules.Free(Locker.Of(rig.Sim.World, 1).Items, rig.Fitting, "laser", 1);
            rig.DragShip(60, which == 1 ? Off : List);
            rig.Rested("laser", 1, "laser dropped " + where);
            Assert.AreEqual(free + 1, FitRules.Free(Locker.Of(rig.Sim.World, 1).Items, rig.Fitting, "laser", 1), "it is back in the hold");
            Assert.IsFalse(rig.Screen.Models().Exists(m => m.cell == 60));
        }

        [Test]
        public void ADragEndedByCancelOrASecondTouchLeavesTheModuleWhereItWas()
        {
            var rig = Open(2);
            var version = rig.Version;
            rig.DragShip(60, At(65), release: false);
            rig.Input.Cancel();
            rig.Rested("laser", 2, "cancelled");
            Assert.IsTrue(rig.Screen.Models().Exists(m => m.cell == 60), "back on slot 60");
            rig.DragShip(60, Off, release: false);
            rig.Input.Press(FitInput.Origin.Ship, null, 0, At(61), null);   // a second finger goes down
            rig.Rested("laser", 2, "second touch");
            Assert.AreEqual(version, rig.Version, "nothing was sent");
            Assert.IsTrue(rig.Screen.Models().Exists(m => m.cell == 60));
        }

        [Test]
        public void ThePointerLeavingTheWindowCancelsTheDrag()
        {
            var mouse = InputSystem.AddDevice<Mouse>();
            try
            {
                var rig = Open(2);
                void Move(Vector2 at) { InputSystem.QueueStateEvent(mouse, new MouseState { position = at }.WithButton(MouseButton.Left)); InputSystem.Update(); }
                Move(new Vector2(5, 5));
                rig.DragShip(60, At(65), release: false);
                Move(new Vector2(-30, 5));   // outside the window with the button down
                Assert.AreEqual(Pointer.current, mouse, "the test mouse is the pointer in use");
                rig.Input.Poll();
                rig.Rested("laser", 2, "pointer left the window");
                Assert.IsTrue(rig.Screen.Models().Exists(m => m.cell == 60));
            }
            finally { InputSystem.RemoveDevice(mouse); }
        }

        [Test]
        public void ADropOnItsOwnPlaceChangesNothing()
        {
            var rig = Open(2);
            var version = rig.Version;
            rig.DragShip(60, At(60, 80));
            rig.Rested("laser", 2, "dropped where it was");
            Assert.AreEqual(version, rig.Version, "nothing was sent");
        }

        [Test]
        public void AModuleFromTheListGoesOnAPlaceOrDoesNothing()
        {
            var rig = Open(0);
            rig.Drag(FitInput.Origin.List, "repair", List, At(20));
            Assert.AreEqual(3, rig.Screen.VisibleModels("repair", 1), "put on cell 20: drawn at once");
            rig.Settle();
            Assert.AreEqual(3, rig.Count("repair"));
            Assert.IsTrue(rig.Fitting.Exists(p => p.Module == "repair" && p.Cell == 20));
            rig = Open(0);
            rig.Drag(FitInput.Origin.List, "repair", List, Off);   // off the grid: nothing
            rig.Rested("repair", 2, "list module dropped off the grid");
            Assert.AreEqual(1, FitRules.Free(Locker.Of(rig.Sim.World, 1).Items, rig.Fitting, "repair", 1), "still in the hold");
            var version = rig.Version;
            rig.Drag(FitInput.Origin.List, "thruster", List, At(20));   // an engine on a grid cell: refused (its engine tile is on deck 2: the grid shows none)
            Assert.IsFalse(rig.Screen.Dragging);
            rig.Settle();
            Assert.AreEqual(1, rig.Count("thruster"), "engine on the grid: none added");
            Assert.AreEqual(version, rig.Version, "nothing was sent");
        }

        [Test]
        public void AVerticalMoveInTheListScrollsAndAHorizontalOneDrags()
        {
            var rig = Open(0);
            rig.Input.Press(FitInput.Origin.List, "repair", 1, List, null);
            rig.Input.Move(List + Vector2.up * 60f);
            Assert.AreEqual(FitInput.Phase.Idle, rig.Input.State, "mostly vertical in the list: the list scrolls, nothing is dragged");
            Assert.IsFalse(rig.Screen.Dragging);
            rig.Input.Release(List + Vector2.up * 60f);
            rig.Input.Press(FitInput.Origin.List, "repair", 1, List, null);
            rig.Input.Move(List + new Vector2(-60f, 20f));
            Assert.AreEqual(FitInput.Phase.Dragging, rig.Input.State, "mostly horizontal: a drag");
            rig.Input.Cancel();
            rig.Input.Press(FitInput.Origin.List, "repair", 1, new Vector2(4010f, 0f), null);
            rig.Input.Move(new Vector2(3990f, 300f));
            Assert.AreEqual(FitInput.Phase.Dragging, rig.Input.State, "vertical but out of the list: a drag");
            rig.Input.Cancel();
            rig.Rested("repair", 2, "scroll and drags");
        }

        [Test]
        public void AClickTakesAModuleInHandThenPutsItOnAPlace()
        {
            var rig = Open(0);
            rig.Input.Press(FitInput.Origin.List, "repair", 1, List, null);
            rig.Input.Release(List + Vector2.up * 3f);
            Assert.AreEqual("repair", rig.Screen.Held, "a click on the list takes it in hand");
            rig.Input.Press(FitInput.Origin.Ship, null, 0, At(20), null);
            rig.Input.Release(At(20, 4f));
            rig.Settle();
            Assert.AreEqual(3, rig.Count("repair"));
            Assert.IsNull(rig.Screen.Held);
            rig.Input.Press(FitInput.Origin.Ship, null, 0, At(3), null);   // nothing in hand: a click on a fitted module takes it out
            rig.Input.Release(At(3));
            rig.Settle();
            Assert.AreEqual(2, rig.Count("repair"));
            Assert.IsFalse(rig.Fitting.Exists(p => p.Module == "repair" && p.Cell == 3), "the one clicked, not another");
        }

        static IEnumerable<Vector3> Points(Bounds b)
        {
            yield return b.center;
            var top = b.center + Vector3.up * b.extents.y;
            yield return top;
            foreach (var (sx, sz) in new[] { (-1, -1), (1, -1), (1, 1), (-1, 1) }) yield return top + new Vector3(sx * b.extents.x * .6f, 0f, sz * b.extents.z * .6f);
        }

        [Test]
        public void TheRealPickAnswersTheClickedModulesOwnCellOnEveryPointOfItsModel()
        {
            foreach (var angle in new[] { 80f, 65f })
            {
                FitScreen.ViewAngle = angle;
                var rig = Open(0);
                foreach (var (cell, box) in rig.Screen.Models())
                    foreach (var p in Points(box))
                        Assert.AreEqual(cell, FitInputDefault(rig, p), $"{angle}°: a point of the model anchored at {cell} picks that module's own cell");
                rig.Screen.ShowLayer(2);
                foreach (var (cell, box) in rig.Screen.Models())
                    foreach (var p in Points(box))
                        Assert.AreEqual(cell, FitInputDefault(rig, p), $"{angle}° hull: the gun on slot {cell}");
                Clean();
            }
            FitScreen.ViewAngle = null;
        }

        static int FitInputDefault(Rig rig, Vector3 world) => rig.Screen.PlaceAt(rig.Screen.ScreenOf(world, null), null);

        [Test]
        public void AClickOnATwoByTwoModuleTakesOutThatModuleAndNoOtherWhereverItIsHit()
        {
            var rig = Open(0, fake: false);   // the real pick
            var shield = rig.Screen.Models().Find(m => m.cell == 0);
            var others = rig.Fitting.Where(p => p.Module != "shield").ToList();
            var point = shield.box.center + Vector3.up * shield.box.extents.y + new Vector3(shield.box.extents.x * .6f, 0f, shield.box.extents.z * .6f);   // the far corner of its top
            var at = rig.Screen.ScreenOf(point, null);
            rig.Input.Press(FitInput.Origin.Ship, null, 0, at, null);
            rig.Input.Release(at);
            rig.Settle();
            Assert.AreEqual(0, rig.Count("shield"), "the shield is out");
            CollectionAssert.AreEquivalent(others.Select(p => (p.Module, p.Cell)), rig.Fitting.Select(p => (p.Module, p.Cell)), "and every other module is where it was");
        }
    }
}
