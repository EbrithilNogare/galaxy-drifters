using System.Collections.Generic;
using GD.Core.Sim;
using GD.Core.View;
using GD.Features.Fit.Sim;
using GD.UI;
using UnityEngine;

namespace GD.Features.Fit.View
{
    /// <summary>The inside of the Fit screen (design/gdd-data.js → ui.screens → fit; the user's round 3 pick "ship centre stage", made fully 3D on 2026-12-14): the ship's numbers across the top as the HUD's stat rows,
    /// the floor keys at the left (Deck 1, Deck 2, Hull), the ship in the middle as a 3D picture of its real model (<see cref="FitPicture"/>: a deck cut open with its grid, the hull whole with its laser slots) with
    /// the modules standing on their cells as their own models (<see cref="FitMarks"/>), and the modules you own at the right as a grid of 3D pictures with their names. Drag a module onto the ship: its model is
    /// picked up, follows the pointer over the ship and snaps onto the place it would go (green), or shows red where it cannot; or tap it, then tap a place. Drag a fitted one to another place to move it, onto the
    /// module list to take it out, or tap it to take it out. Places where the module in hand fits get an orange edge, and the numbers show what it would change. It sends commands and draws what the Sim says; the
    /// Sim decides what is legal. Rebuilt whenever the fitting, the stock or its own state changes, but never in the middle of a drag.</summary>
    public sealed partial class FitScreen : MonoBehaviour, IScreenRefresh, IScreenPose
    {
        ViewContext view;
        FitRules rules;
        bool big;
        RectTransform root;
        long shown = -1;
        int layer, ui;
        string held;
        int heldMark;
        /// <summary>While dragging: true; <see cref="dragFrom"/> is the cell of the fitted module being moved, or -1 for one from the list.</summary>
        bool dragging;
        int dragFrom = -1;
        /// <summary>The place under the pointer while a module is in hand (-1: none) and the point of the picture the pointer is on (null: off the picture).</summary>
        int hover = -1;
        Vector2? pointer;
        readonly Dictionary<string, Color32> colours = new Dictionary<string, Color32>();

        /// <summary>The camera angle (degrees above the horizon) a picture or a test wants instead of data/fit.json's: set before the screen opens.</summary>
        public static float? ViewAngle { get; set; }

        public string Held => held;
        public int Layer => layer;
        /// <summary>The place the module in hand would snap to (-1: none).</summary>
        public int Hover => hover;

        internal void Init(ViewContext view, FitRules rules, bool big)
        {
            this.view = view; this.rules = rules; this.big = big;
            root = (RectTransform)transform;
            foreach (var c in view.Data.Get(Category.Topic())) colours[c.Id] = Palette.Hex(c.Color);
            ModuleIcons.Ensure(view, Wanted());
            Build();
        }

        /// <summary>Every module model at every size a mark gives it.</summary>
        List<string> Wanted()
        {
            var list = new List<string>();
            foreach (var kind in rules.Modules)
                foreach (var mark in rules.Marks)
                {
                    var (w, h) = mark.SizeFor(kind);
                    var id = kind.ModelOf(w, h, mark.Number);
                    if (!list.Contains(id)) list.Add(id);
                }
            return list;
        }

        public void Refresh()
        {
            if (!dragging && Key() != shown) Build();
        }

        void Update()
        {
            ModuleIcons.Settle();
        }

        // ---- what the Sim says

        Simulation Sim => view.Driver.Sim;

        bool Read(out Fitted fitted, out string cls, out List<Placed> fitting, out ModuleStock stock)
        {
            fitted = default; cls = null; fitting = null; stock = null;
            var store = Sim?.World.Find<Fitted>();
            if (store == null || !store.Has(view.Player)) return false;
            fitted = store.Get(view.Player);
            cls = Sim.World.Ships.Get(view.Player).Class;
            fitting = FitFeature.Of(fitted, cls) ?? new List<Placed>();
            stock = Sim.World.Lockers.Has(view.Player) ? Sim.World.Lockers.Get(view.Player).Items : new ModuleStock();
            return true;
        }

        long Key()
        {
            if (!Read(out var f, out var cls, out _, out var stock)) return 0;
            return f.Version * 1000003L ^ f.Refused * 7919L ^ (long)stock.Hash(3) ^ ui * 104729L ^ cls.GetHashCode() * 31L;
        }

        Color32 Colour(string module)
        {
            var kind = rules.Module(module);
            return kind != null && colours.TryGetValue(kind.Cat, out var c) ? c : Palette.Dim;
        }

        /// <summary>The model a placed module shows (its size by its mark).</summary>
        string ModelOf(string module, int mark)
        {
            var kind = rules.Module(module);
            var m = rules.MarkOf(mark);
            if (kind == null || m == null) return null;
            var (w, h) = m.SizeFor(kind);
            return kind.ModelOf(w, h, mark);
        }

        // ---- what the player does

        /// <summary>True from a command sent until the screen let go of what was in hand: the picture keeps showing the module where it went until the Sim has run the command (its fitting's version or refusal changes the
        /// key and <see cref="Refresh"/> rebuilds), so the old fitting never flashes for a tick.</summary>
        bool sent;

        void Send(string type, float x, float y = 0f) { Sim.Send(new Command(type, view.Player, new Vec2(x, y))); sent = true; }

        /// <summary>A tap on a module of the list: it is in hand (a second tap puts it down).</summary>
        internal void TapList(string module, int mark)
        {
            if (held == module && heldMark == mark) { held = null; ui++; Build(); }
            else Pick(module, mark);
        }

        /// <summary>A tap on a place of the ship: the module in hand goes there; with nothing in hand a fitted module there comes out.</summary>
        internal void TapPlace(int cell)
        {
            if (cell < 0 || !Read(out _, out var cls, out var fitting, out _)) return;
            note = null;
            if (held != null) { Send(FitFeature.PlaceOf(held, heldMark), cell); held = null; sent = false; return; }   // no rebuild now: the Sim's answer rebuilds
            if (rules.At(rules.Ship(cls).Shape, fitting, cell) >= 0) { Send(FitFeature.Take, cell); sent = false; }
        }

        /// <summary>Takes a module in hand and shows the layer it goes on (lasers on the hull, engines and the rest inside): the places it fits get the orange edge, the numbers show what it would change.</summary>
        void Pick(string module, int mark)
        {
            held = module; heldMark = mark; note = null;
            if (Read(out _, out var cls, out _, out _) && rules.Module(module) is ModuleKind kind)
            {
                var floors = rules.Ship(cls).Shape.Floors;
                layer = kind.Kind == SlotKind.Outer ? floors : layer == floors ? 0 : layer;
            }
            if (!dragging) Build(); else { BuildStats(); BuildShip(); }
        }

        /// <summary>A drag starts on a module of the list (<paramref name="from"/> -1) or on a fitted one (the cell it is in).</summary>
        internal void BeginDrag(string module, int mark, int from, Vector2 screen, Camera eventCamera)
        {
            if (module == null) return;
            dragging = true; dragFrom = from; sent = false; landed = false; note = null;
            if (from < 0) Pick(module, mark);
            else { held = module; heldMark = mark; BuildStats(); BuildShip(); }
            MakeGhost(module, mark);
            Drag(screen, eventCamera);
        }

        /// <summary>The pointer moved while dragging: over the ship the module's model snaps to the place under it; elsewhere its picture follows the pointer.</summary>
        public void Drag(Vector2 screen, Camera eventCamera)
        {
            if (!dragging) return;
            MoveGhost(screen, eventCamera);
            pointer = PictureAt(screen, eventCamera);
            hover = pointer.HasValue && SpotAt(pointer.Value) is { } s ? s.Cell : -1;
            Highlight();
        }

        /// <summary>True when the drop put the module on a place of the ship (it is drawn there until the Sim answers). A drop the Sim would refuse sends nothing (<see cref="Refusal"/>), so it never gets here.</summary>
        bool landed;
        /// <summary>Why the last drop was not sent (shown in red under the ship until the next thing the player does); null: none.</summary>
        string note;

        public void EndDrag()
        {
            KillGhost();
            dragging = false; dragFrom = -1; held = null; hover = -1; pointer = null;
            if (sent)   // a drop the Sim will take: a module put on a place stays there until it has run the command (its answer changes the key and rebuilds); one taken out does not stay anywhere
            {
                sent = false;
                if (!landed) { marks?.Hold(null, null, false); picture?.Render(); }
                return;
            }
            ui++;
            Build();
        }

        /// <summary>A drop on the ship: the module in hand goes to the place under the pointer (a fitted one moves there).</summary>
        public void DropOnShip(Vector2 screen, Camera eventCamera)
        {
            if (!dragging) return;
            var p = PictureAt(screen, eventCamera);
            var spot = p.HasValue ? SpotAt(p.Value) : null;
            if (spot == null) return;
            if (dragFrom == spot.Cell) return;
            var cell = spot.Cell;
            var no = Refusal(next => dragFrom < 0 ? rules.PutAround(Shape(), Stock(), next, new Placed(held, heldMark, cell)) : rules.Move(Shape(), next, dragFrom, cell));
            if (no != null) { note = no; return; }   // nothing is sent: EndDrag draws the fitting as it is, at once
            if (dragFrom < 0) Send(FitFeature.PlaceOf(held, heldMark), cell); else Send(FitFeature.Move, dragFrom, cell);
            landed = true;
        }

        ShipShape Shape() => rules.Ship(Sim.World.Ships.Get(view.Player).Class).Shape;
        ModuleStock Stock() => Sim.World.Lockers.Has(view.Player) ? Sim.World.Lockers.Get(view.Player).Items : new ModuleStock();

        /// <summary>Why the Sim would refuse a fitting change (the words it would say), or null when it takes it: the combat lock, then the rule on a copy of the fitting. Cargo that would no longer fit is the one thing only the Sim knows; its
        /// answer comes a tick later and rebuilds the screen like any answer.</summary>
        string Refusal(System.Func<List<Placed>, string> rule)
        {
            if (!Read(out _, out var cls, out var fitting, out _)) return "No ship.";
            if (Sim.Tick < Sim.World.Ships.Get(view.Player).CombatUntil) return "Not during combat.";
            return rule(new List<Placed>(fitting));
        }

        /// <summary>A drop on the module list: a fitted module dragged there comes out.</summary>
        public void DropOnList()
        {
            if (!dragging || dragFrom < 0) return;
            var from = dragFrom;
            var no = Refusal(next => rules.Take(Shape(), next, from));
            if (no != null) { note = no; return; }
            Send(FitFeature.Take, from);
            landed = false;
        }

        /// <summary>Shows a layer of the ship: a floor (0 up), or the hull (the number of floors).</summary>
        public void ShowLayer(int index) { layer = index; held = null; note = null; ui++; Build(); }

        static void Kill(GameObject go) { if (Application.isPlaying) Destroy(go); else DestroyImmediate(go); }

        /// <summary>Takes a module in hand, as a tap on its picture does (the pictures and tests use it): the places it fits get the orange edge.</summary>
        public void Select(string module, int mark) => Pick(module, mark);

        /// <summary>A module of the list carried over a place of the ship, as a drag does (the pictures and tests use it): its model snaps there, green when it fits, red when it does not. -1: off the ship.</summary>
        public void Carry(string module, int mark, int cell)
        {
            dragging = true; dragFrom = -1;
            Pick(module, mark);
            hover = cell;
            pointer = null;
            Highlight();
        }

        /// <summary>What a scenario's snapshot asks (<see cref="ScreenRemote"/>): <c>Deck-2</c> shows deck 2, <c>Hull</c> the hull, <c>Carry-repair-2</c> carries a Repair Bot M1 over cell 2 as a drag does.</summary>
        public void Pose(float seconds, string tab)
        {
            if (tab == null || !Read(out _, out var cls, out _, out _)) return;
            var parts = tab.Split('-');
            if (parts[0] == "Hull") ShowLayer(rules.Ship(cls).Shape.Floors);
            else if (parts[0] == "Deck" && parts.Length == 2 && int.TryParse(parts[1], out var deck)) ShowLayer(deck - 1);
            else if (parts[0] == "Carry" && parts.Length == 3 && int.TryParse(parts[2], out var cell)) Carry(parts[1], 1, cell);
        }

        /// <summary>The places drawn on the ship now: the cell and the middle of its tile in the world (the tests check them against the Sim's grid and the model).</summary>
        public List<(int cell, Vector3 at)> Places()
        {
            var list = new List<(int, Vector3)>();
            if (marks != null) foreach (var s in marks.Spots) list.Add((s.Cell, s.Centre));
            return list;
        }

        /// <summary>The fitted modules drawn now: the cell of each (its anchor cell) and the box of its model in the world (the tests click on them).</summary>
        public List<(int cell, Bounds box)> Models()
        {
            var list = new List<(int, Bounds)>();
            foreach (var pair in fittedModels) if (pair.Value && pair.Value.activeSelf) list.Add((pair.Key, FitMarks.BoxOf(pair.Value)));
            return list;
        }

        /// <summary>True while a module is being dragged.</summary>
        public bool Dragging => dragging;
        /// <summary>How many models of this module id are visible in the picture now (the fitted ones and the one in hand): a drag that has ended must leave exactly the fitted ones.</summary>
        public int VisibleModels(string module, int mark) => marks == null ? 0 : marks.Visible(ModelOf(module, mark));
        /// <summary>Whether the 2D picture of the module in hand (off the ship) exists.</summary>
        public bool HasGhost => ghost;

        /// <summary>The copy of the ship in the picture (null when there is none), and the world height of a deck's floor in it.</summary>
        public Transform ShipCopy => picture?.Copy;
        public float FloorOf(int deck) => picture != null ? picture.Floor(deck) : 0f;
        /// <summary>The lamps of a deck of the picture (null without a picture or deck).</summary>
        public Lamps LampsOf(int deck) => picture?.LampsOf(deck);

        /// <summary>A drag that starts on the ship: a fitted module at that place is picked up to be moved; false when there is none.</summary>
        public bool BeginMove(int cell, Vector2 screen, Camera eventCamera)
        {
            if (cell < 0 || !Read(out _, out var cls, out var fitting, out _)) return false;
            var i = rules.At(rules.Ship(cls).Shape, fitting, cell);
            if (i < 0) return false;
            BeginDrag(fitting[i].Module, fitting[i].Mark, cell, screen, eventCamera);
            return true;
        }
    }
}
