using System;
using System.Collections.Generic;
using GD.Core.Sim;
using GD.Features.Fit.Sim;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace GD.Features.Fit.View
{
    /// <summary>The one state machine that turns pointer input on the Fit screen into fit commands (<see cref="FitFeature.Place"/>, <see cref="FitFeature.Take"/>, <see cref="FitFeature.Move"/>), for a module of the list
    /// and for a fitted one, mouse and touch alike (playtest 5). Idle, then Pressed (the pointer is down and has not moved past <see cref="Threshold"/>), then Dragging, then back to Idle on a drop or a cancel.
    /// <list type="bullet">
    /// <item>A click (released while Pressed): on a list module it takes it in hand (a second click puts it down); on the ship with a module in hand it goes to the place; with none in hand a fitted module is taken out.</item>
    /// <item>A drag carries the module: its original is hidden (a fitted one) so there is never a copy. Dropped on a place of the ship it is put there (moved, or swapped with what stands there); dropped anywhere off the grid
    /// (empty space, the list) a fitted one is taken out and one from the list does nothing; dropped on its own place, or on a place the rules refuse, it stays or goes back. A second finger, the pointer leaving the window
    /// or <see cref="Cancel"/> ends it where it began. In the list a move that is mostly vertical is the list's scrolling, not a drag.</item>
    /// </list>
    /// Where the pointer is comes from <see cref="Pick"/> (pointer to the cell of the module or tile under it, -1 off the grid): a later true 3D drag swaps that one function. The EventSystem only says where a press started;
    /// the moves and the release are read from the Input System by <see cref="Poll"/>, so a touch and a mouse go the same way.</summary>
    public sealed class FitInput
    {
        public enum Phase { Idle, Pressed, Dragging }
        public enum Origin { List, Ship }

        /// <summary>Pointer position and its camera to the cell of the module or tile under it on the shown layer (a fitted module answers with its own anchor cell), -1 when off the grid.</summary>
        public delegate int PickFn(Vector2 screen, Camera camera);

        /// <summary>A move this far (screen pixels) from the press is a drag or a scroll; less is still a click.</summary>
        public const float Threshold = 10f;

        readonly FitScreen screen;
        Origin origin;
        string module;
        int mark, from = -1, cell = -1;
        Vector2 pressAt;
        Camera cam;

        public PickFn Pick;
        /// <summary>True when a screen position is over the module list (its vertical moves scroll it).</summary>
        public Func<Vector2, Camera, bool> OverList;
        public Phase State { get; private set; }

        internal FitInput(FitScreen screen)
        {
            this.screen = screen;
            Pick = screen.PickAt;
            OverList = screen.OverList;
        }

        /// <summary>A press on a module of the list (<paramref name="module"/>, <paramref name="mark"/>) or on the ship (the module there, if any, is the one the press is on). A press while another is down is a second
        /// finger: what was going on ends where it began and the new press is ignored.</summary>
        public void Press(Origin origin, string module, int mark, Vector2 at, Camera camera)
        {
            if (State != Phase.Idle) { Cancel(); return; }
            this.origin = origin; this.module = module; this.mark = mark; pressAt = at; cam = camera; from = -1; cell = -1;
            if (origin == Origin.Ship)
            {
                cell = Pick(at, camera);
                this.module = null;
                if (screen.FittedAt(cell, out var p)) { this.module = p.Module; this.mark = p.Mark; from = p.Cell; }
            }
            State = Phase.Pressed;
        }

        public void Move(Vector2 at)
        {
            if (State == Phase.Pressed)
            {
                var d = at - pressAt;
                if (d.magnitude < Threshold) return;
                if (origin == Origin.List && Mathf.Abs(d.y) > Mathf.Abs(d.x) && OverList(at, cam)) { State = Phase.Idle; return; }   // the list scrolls
                if (module == null) { State = Phase.Idle; return; }   // nothing to carry
                State = Phase.Dragging;
                screen.BeginCarry(module, mark, from, at, cam);
            }
            else if (State == Phase.Dragging) screen.Carrying(at, cam, Pick(at, cam));
        }

        public void Release(Vector2 at)
        {
            var was = State;
            State = Phase.Idle;
            if (was == Phase.Pressed) Click();
            else if (was == Phase.Dragging) Drop(Pick(at, cam));
        }

        /// <summary>Ends a drag where it began (a second touch, the pointer left the window); a press that has not become a drag just ends.</summary>
        public void Cancel()
        {
            var was = State;
            State = Phase.Idle;
            if (was == Phase.Dragging) screen.EndCarry(false);
        }

        void Click()
        {
            if (origin == Origin.List) { screen.TapList(module, mark); return; }
            if (cell < 0) return;
            screen.ClearNote();
            if (screen.Held != null) screen.Send(FitFeature.PlaceOf(screen.Held, screen.HeldMark), cell);
            else if (from >= 0) screen.Send(FitFeature.Take, from);
            else return;
            screen.LetGo();   // no rebuild now: the Sim's answer rebuilds
        }

        /// <summary>The drag ended over <paramref name="target"/>: exactly one of the module's places is left, the new one, the old one, or none (taken out).</summary>
        void Drop(int target)
        {
            var rules = screen.Rules;
            var shape = screen.Shape();
            var landed = false;
            if (target < 0) { if (from >= 0) Try(FitFeature.Take, from, 0, next => rules.Take(shape, next, from)); }
            else if (from >= 0)
            {
                if (screen.FittedAt(target, out var there) && there.Cell == from) { }   // on its own place: it stays
                else landed = Try(FitFeature.Move, from, target, next => rules.Move(shape, next, from, target));
            }
            else landed = Try(FitFeature.PlaceOf(module, mark), target, 0, next => rules.PutAround(shape, screen.Stock(), next, new Placed(module, mark, target)));
            screen.EndCarry(landed);
        }

        /// <summary>Sends a command the rules take, or shows why they would not (nothing is sent then and the picture goes back at once).</summary>
        bool Try(string type, float x, float y, Func<List<Placed>, string> rule)
        {
            var no = screen.Refusal(rule);
            if (no != null) { screen.Note(no); return false; }
            screen.Send(type, x, y);
            return true;
        }

        /// <summary>Every frame while the screen is open: moves and the release of the press, from the pointer the Input System says is in use. A second finger or the pointer outside the window cancels a drag.</summary>
        public void Poll()
        {
            if (State == Phase.Idle) return;
            var pointer = Pointer.current;
            if (pointer == null) { Cancel(); return; }
            var at = pointer.position.ReadValue();
            var touches = 0;
            if (Touchscreen.current != null) foreach (var t in Touchscreen.current.touches) if (t.press.isPressed) touches++;
            if (touches > 1 || at.x < 0f || at.y < 0f || at.x > Screen.width || at.y > Screen.height) { Cancel(); return; }
            Move(at);
            if (State != Phase.Idle && (!pointer.press.isPressed || pointer.press.wasReleasedThisFrame)) Release(at);
        }
    }

    /// <summary>A module of the list (<see cref="Module"/> and <see cref="Mark"/>): a press on it starts the screen's <see cref="FitInput"/>; the rest is the state machine's.</summary>
    sealed class FitItem : MonoBehaviour, IPointerDownHandler
    {
        public FitScreen Screen;
        public int Mark;
        public string Module;

        public void OnPointerDown(PointerEventData e) { if (e.button == PointerEventData.InputButton.Left) Screen.Input.Press(FitInput.Origin.List, Module, Mark, e.position, e.pressEventCamera); }
    }

    /// <summary>The 3D picture of the ship: a press on it (a place, or a fitted module) starts the screen's <see cref="FitInput"/>.</summary>
    sealed class FitStage : MonoBehaviour, IPointerDownHandler
    {
        public FitScreen Screen;

        public void OnPointerDown(PointerEventData e) { if (e.button == PointerEventData.InputButton.Left) Screen.Input.Press(FitInput.Origin.Ship, null, 0, e.position, e.pressEventCamera); }
    }
}
