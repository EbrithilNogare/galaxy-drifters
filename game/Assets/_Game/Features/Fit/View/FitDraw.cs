using System.Collections.Generic;
using GD.Core.Sim;
using GD.Core.View;
using GD.Features.Fit.Sim;
using GD.UI;
using UnityEngine;
using UnityEngine.UI;

namespace GD.Features.Fit.View
{
    /// <summary>The layout of the Fit screen and its middle: the floor keys and the 3D ship. Every place of the fitting is a tile on the real model (<see cref="FitPicture"/>: the deck's own grid cells, the engine
    /// tiles under the engine anchors, the laser anchors) and every fitted module stands on its places as its own model; a 2 × 2 module covers exactly four cells.</summary>
    public sealed partial class FitScreen
    {
        static readonly Color CellEdge = Palette.A(Palette.Holo, .45f), CellFill = Palette.Hex("#6f7c88a0"), EngineEdge = Palette.Hex("#4fd1c5ff"), GunEdge = Palette.Hex("#ff6a5fff"),
            FitsEdge = Palette.Chosen, LandEdge = Palette.Good, LandFill = Palette.A(Palette.Good, .38f), NoEdge = Palette.Bad, NoFill = Palette.A(Palette.Bad, .38f), Clear = new Color(0, 0, 0, 0);

        float zt;
        int w, h, statsH, keysW, storeW;
        Rect shipRect;
        FitPicture picture;
        FitMarks marks;
        RectTransform shipRoot, statsRoot, storeRoot, stage;
        Transform pictureFrame;
        readonly Dictionary<int, GameObject> fittedModels = new Dictionary<int, GameObject>();
        readonly Dictionary<int, Color> normalEdge = new Dictionary<int, Color>();
        readonly HashSet<int> fits = new HashSet<int>();

        void Build()
        {
            if (!Read(out _, out var cls, out _, out _)) return;
            var ship = rules.Ship(cls);
            zt = SizeFactor(big);
            w = (int)root.sizeDelta.x; h = (int)root.sizeDelta.y;
            if (layer > ship.Shape.Floors) layer = 0;
            statsH = Mathf.RoundToInt(2 * 15 * zt + 4 * zt);
            keysW = KeyHeight(big, view.Hud.TapMin);
            storeW = StoreWidth(w, big);
            int gap = Mathf.RoundToInt(8 * zt), top = statsH + gap;
            shipRect = new Rect(keysW + gap, top, w - keysW - storeW - 2 * gap, h - top - Mathf.RoundToInt(14 * zt));
            EnsurePicture(cls);
            for (var i = root.childCount - 1; i >= 0; i--) if (root.GetChild(i) != pictureFrame) Scrap.Kill(root.GetChild(i).gameObject);
            statsRoot = Kit.Rect("Stats", root, 0, 0, w, statsH);
            shipRoot = Kit.Rect("Ship", root, 0, 0, w, h);
            storeRoot = Kit.Rect("Store", root, w - storeW, top, storeW, h - top);
            shown = Key();
            BuildStats();
            BuildShip();
            ModuleIcons.Ensure(view, this, Wanted(), PicturePixels());
            BuildStore();
        }

        /// <summary>The pictures of the Fit screens made: one whose screen is gone is let go before a new one is made (the editor runs no OnDestroy, and the picture pool has few layers).</summary>
        static readonly List<(FitScreen owner, FitPicture picture, FitMarks marks)> Made = new List<(FitScreen, FitPicture, FitMarks)>();
        string pictureClass;

        void EnsurePicture(string cls)
        {
            if (pictureFrame && cls == pictureClass) return;
            FreePicture();
            if (pictureFrame) Scrap.Kill(pictureFrame.gameObject);
            for (var i = Made.Count - 1; i >= 0; i--)
                if (!Made[i].owner) { Made[i].marks?.Dispose(); Made[i].picture.Dispose(); Made.RemoveAt(i); }
            pictureClass = cls;
            var canvas = GetComponentInParent<Canvas>();
            var scale = canvas ? Mathf.Max(1f, canvas.scaleFactor) : 1f;
            var frame = Kit.Card(root, shipRect.x, shipRect.y, shipRect.width, shipRect.height, 5, FrameStyle.Field);
            pictureFrame = frame.transform;
            stage = Kit.Rect("Picture", pictureFrame, 2, 2, shipRect.width - 4, shipRect.height - 4);
            var image = stage.gameObject.AddComponent<RawImage>();
            image.color = new Color(0, 0, 0, 0);
            image.raycastTarget = true;
            stage.gameObject.AddComponent<FitStage>().Screen = this;
            picture = FitPicture.Make(view, Mathf.RoundToInt((shipRect.width - 4) * scale), Mathf.RoundToInt((shipRect.height - 4) * scale), ViewAngle ?? rules.Tuning.ViewAngle, rules.Tuning.RestLight, rules.Tuning.RestColour);
            if (picture == null) return;
            marks = new FitMarks(picture, Resources.Load<ModelSet>(ModuleIcons.Resource));
            Made.Add((this, picture, marks));
            image.texture = picture.Texture;
            image.color = Color.white;
        }

        void FreePicture()
        {
            marks?.Dispose(); picture?.Dispose();
            Made.RemoveAll(m => m.owner == this);
            marks = null; picture = null;
        }

        /// <summary>The screen is closed: its pictures of the ship and of the modules are released (the tests call it: Unity runs no OnDestroy in edit mode).</summary>
        public void Stop() { FreePicture(); ModuleIcons.Release(this); }

        void OnDestroy() => Stop();

        /// <summary>The floor keys, the tiles and modules on the ship, and the line under it: the part that changes with the layer and the module in hand.</summary>
        void BuildShip()
        {
            for (var i = shipRoot.childCount - 1; i >= 0; i--) Scrap.Kill(shipRoot.GetChild(i).gameObject);
            if (!Read(out var fitted, out var cls, out var fitting, out var stock)) return;
            var ship = rules.Ship(cls);
            var shape = ship.Shape;
            var outside = layer >= shape.Floors || picture != null && layer >= picture.Decks;
            Keys(shape.Floors);
            Kit.Text(shipRoot, ship.Name, shipRect.x + 8 * zt, shipRect.y + 7 * zt, Palette.White, 1.4f * zt, 0, TextLook.Rim);
            Kit.Text(shipRoot, outside ? "Hull" : "Deck " + (layer + 1), shipRect.x + 8 * zt, shipRect.y + 20 * zt, Palette.Label, .9f * zt, 0, TextLook.Rim);
            Line(note ?? fitted.Message, rules.Report(cls, fitting).Stats.Speed <= 0f);
            if (picture == null) return;
            marks.Clear(); fittedModels.Clear(); normalEdge.Clear();
            if (!outside) Deck(shape, fitting, layer); else Hull(shape, fitting);
            Thrusters(shape, fitting);
            foreach (var s in marks.Spots) if (rules.At(shape, fitting, s.Cell) < 0) marks.Empty(s.Centre, s.Cell < shape.Inner ? Palette.Holo : normalEdge[s.Cell]);
            fits.Clear();
            foreach (var s in marks.Spots)
            {
                var copy = new List<Placed>(fitting);
                bool ok = dragging && dragFrom >= 0 ? s.Cell != dragFrom && rules.Move(shape, copy, dragFrom, s.Cell) == null
                    : held != null && rules.Put(shape, stock, copy, new Placed(held, heldMark, s.Cell)) == null;
                if (ok) fits.Add(s.Cell);
            }
            picture.Show(outside ? shape.Floors : layer);
            Highlight();
        }

        // ---- the places on the model

        void Deck(ShipShape shape, List<Placed> fitting, int floor)
        {
            for (var y = 0; y < shape.H; y++)
                for (var x = 0; x < shape.W; x++)
                    Place(shape.W * shape.H * floor + y * shape.W + x, picture.Grid(x + .5f, y + .5f, shape.W, shape.H, floor), CellEdge);
            marks.Frame(picture.Grid(shape.W / 2f, shape.H / 2f, shape.W, shape.H, floor), shape.W, shape.H, Palette.Holo);
            for (var s = 0; s < shape.Engines; s++)
                if (EngineAt(shape, s, out var at, out var deck) && deck == floor) { Place(shape.Inner + s, at, EngineEdge); marks.Frame(at, .8f, .8f, EngineEdge); }   // inside its cell: two engines side by side keep their frames apart
            foreach (var p in fitting)
            {
                var kind = rules.Module(p.Module);
                if (kind == null) continue;
                var (mw, mh) = rules.Size(p);
                if (kind.Kind == SlotKind.Inner)
                {
                    var (f, x, y) = rules.Corner(shape, p);
                    if (f == floor) fittedModels[p.Cell] = marks.Model(ModelOf(p.Module, p.Mark), picture.Grid(x + mw / 2f, y + mh / 2f, shape.W, shape.H, floor), Turn(p.Module, p.Turned));
                }
                else if (kind.Kind == SlotKind.Engine && EngineAt(shape, p.Cell - shape.Inner, out var at, out var deck) && deck == floor)
                    fittedModels[p.Cell] = marks.Model(ModelOf(p.Module, p.Mark), at, 0f);
            }
        }

        /// <summary>An engine slot's tile: under its anchor (engine slot n = anchor engine_n, as the thrusters in flight); a model without that anchor gets the kit's place for it (per deck, left to right).</summary>
        bool EngineAt(ShipShape shape, int slot, out Vector3 at, out int deck)
        {
            if (picture.EngineTile(slot, shape.H, out at, out deck)) return true;
            var per = Mathf.Max(1, shape.Engines / Mathf.Max(1, shape.Floors));
            deck = slot / per;
            at = picture.Grid(shape.W / 2f - per / 2f + slot % per + .5f, shape.H + FitPicture.EngineRow, shape.W, shape.H, deck);
            return true;
        }

        void Hull(ShipShape shape, List<Placed> fitting)
        {
            for (var i = 0; i < shape.Outer; i++)
            {
                var cell = shape.Inner + shape.Engines + i;
                var at = picture.Anchor("laser_", i, out var node) ? node.position
                    : picture.Grid(i % 2 == 0 ? -1f : shape.W + 1f, .5f + i / 2 * 1.5f, shape.W, shape.H, Mathf.Max(0, picture.Decks - 1));
                Place(cell, at, GunEdge);
                marks.Frame(at, .94f, .94f, GunEdge);
                var placed = fitting.FindIndex(p => p.Cell == cell);
                if (placed >= 0) fittedModels[cell] = marks.Model(ModelOf(fitting[placed].Module, fitting[placed].Mark), at, 0f);
            }
        }

        void Place(int cell, Vector3 at, Color edge)
        {
            marks.Add(cell, at, .94f, edge, CellFill);
            normalEdge[cell] = edge;
        }

        /// <summary>The thrusters of the copy: on an engine slot with a module, as in flight.</summary>
        void Thrusters(ShipShape shape, List<Placed> fitting)
        {
            for (var s = 0; s < shape.Engines; s++)
                if (picture.Anchor("engine_", s, out var node))
                {
                    var at = rules.At(shape, fitting, shape.Inner + s);
                    ModelParts.SetNozzle(node, at >= 0 ? fitting[at].Mark : 0);
                }
        }

        /// <summary>The colours of the tiles and where the module in hand is: an orange edge where it fits; under the pointer its model snaps onto the places it would take (green) or hangs over the place in red.</summary>
        void Highlight()
        {
            if (marks == null || !Read(out _, out var cls, out var fitting, out var stock)) return;
            var shape = rules.Ship(cls).Shape;
            var land = new HashSet<int>();
            Vector3? at = null;
            var turned = 0f;
            List<Placed> after = null;
            if (held != null && hover >= 0 && Landing(shape, fitting, stock, out var landed, out after))
            {
                turned = Turn(landed.Module, landed.Turned);
                at = Centre(shape, landed, land);
            }
            foreach (var s in marks.Spots)
            {
                Color edge = normalEdge.TryGetValue(s.Cell, out var e) ? e : CellEdge, fill = CellFill;
                var lit = true;
                if (land.Contains(s.Cell)) { edge = LandEdge; fill = LandFill; }
                else if (s.Cell == hover && held != null) { edge = NoEdge; fill = NoFill; }
                else if (fits.Contains(s.Cell)) edge = FitsEdge;
                else lit = false;
                marks.Tint(s, edge, fill, lit);
            }
            if (at == null && held != null && dragging)
            {
                var spot = hover >= 0 ? marks.Spots.Find(s => s.Cell == hover) : null;
                if (spot != null) at = spot.Centre + Vector3.up * .45f * picture.Scale;
                else if (pointer.HasValue && new Plane(Vector3.up, new Vector3(0, picture.Floor(Mathf.Min(layer, picture.Decks - 1)) + .45f * picture.Scale, 0)).Raycast(picture.Ray(pointer.Value), out var d))
                    at = picture.Ray(pointer.Value).GetPoint(d);
            }
            var moved = dragging && dragFrom >= 0 ? rules.At(shape, fitting, dragFrom) : -1;
            foreach (var p in fitting)   // the module picked up, and the ones the module in hand would push out, are not where they stand now
                if (fittedModels.TryGetValue(p.Cell, out var model))
                    marks.ShowModel(model, (moved < 0 || fitting[moved].Cell != p.Cell) && (after == null || after.Exists(q => q.Cell == p.Cell && q.Module == p.Module && q.Mark == p.Mark && q.Turned == p.Turned)));
            marks.Hold(held != null && (dragging || hover >= 0) ? ModelOf(held, heldMark) : null, at, turned);
            ShowGhost(dragging && !marks.Holding);
            picture.Render();
        }

        /// <summary>Where the module in hand would end up if let go over <see cref="hover"/>, and the fitting then (<paramref name="after"/>): false when it cannot go there.</summary>
        bool Landing(ShipShape shape, List<Placed> fitting, ModuleStock stock, out Placed landed, out List<Placed> after)
        {
            landed = default;
            after = new List<Placed>(fitting);
            if (dragFrom >= 0)
            {
                var i = rules.At(shape, fitting, dragFrom);
                if (i < 0) { after = null; return false; }
                if (hover == dragFrom || rules.At(shape, fitting, hover) == i) { landed = fitting[i]; return true; }
                if (rules.Move(shape, after, dragFrom, hover) != null) { after = null; return false; }
                var j = rules.At(shape, after, hover);
                if (j < 0) { after = null; return false; }
                landed = after[j];
                return true;
            }
            if (rules.PutAround(shape, stock, after, new Placed(held, heldMark, hover)) != null) { after = null; return false; }
            landed = after[after.Count - 1];
            return true;
        }

        /// <summary>How far round (degrees) a turned module lies: across the ship; one with a shape of its own looks the other way, which is what changing its x and y places does to an L.</summary>
        float Turn(string module, bool turned) => !turned ? 0f : rules.Module(module) is not { Cells: not null } m || m.BoxW == 1 || m.BoxH == 1 ? 90f : m.BoxW == m.BoxH ? 180f : 270f;   // turned = rows and columns swapped: an L goes half round, a T its stem to the right

        /// <summary>The middle of the places a module takes, in the world, with those places added to <paramref name="cells"/>.</summary>
        Vector3 Centre(ShipShape shape, in Placed p, HashSet<int> cells)
        {
            var kind = rules.Module(p.Module);
            if (kind.Kind == SlotKind.Inner)
            {
                var (f, x, y) = rules.Corner(shape, p);
                var (mw, mh) = rules.Size(p);
                for (var v = 0; v < mh; v++) for (var u = 0; u < mw; u++) if (kind.Fills(u, v, p.Turned)) cells.Add(shape.W * shape.H * f + (y + v) * shape.W + x + u);
                return picture.Grid(x + mw / 2f, y + mh / 2f, shape.W, shape.H, f);
            }
            var cell = p.Cell;
            cells.Add(cell);
            var spot = marks.Spots.Find(s => s.Cell == cell);
            return spot != null ? spot.Centre : picture.Copy.position;
        }

        /// <summary>The line under the ship: what to do, the module in hand, or why the Sim said no (in red); with no engine fitted and nothing in hand, the warning that the ship cannot fly.</summary>
        void Line(string message, bool noEngine)
        {
            float y = shipRect.yMax + 4 * zt;
            string text; Color32 colour;
            if (message != null) { text = message; colour = Palette.Bad; }
            else if (held != null && rules.Module(held) is ModuleKind kind && rules.MarkOf(heldMark) is Mark mark)
            {
                var (mw, mh) = mark.SizeFor(kind);
                var power = kind.Use * (kind.Grows ? mw * mh : 1);
                text = dragFrom >= 0 ? kind.Name + " M" + heldMark + ": drop on a lit place to move it, off the ship to take it out."
                    : kind.Name + " M" + heldMark + ": " + kind.Note + " Power " + power.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) + ". Put it on a lit place.";
                colour = Palette.ChosenText;
            }
            else if (noEngine) { text = ShipSpeeds.NoEngine; colour = Palette.Bad; }
            else { text = "Drag a module onto the ship, or tap it, then a place. Tap a fitted one to take it out."; colour = Palette.Dim; }
            var size = .85f * zt;
            if (UiFont.Width(text, size) > shipRect.width - 8 && held == null && message == null && !noEngine) text = "Drag a module onto the ship. Tap a fitted one to take it out.";
            Kit.Text(shipRoot, text, shipRect.x + 4, y, colour, Mathf.Min(size, (shipRect.width - 8) / Mathf.Max(1f, UiFont.Width(text, 1f))));   // never under the list at its right
        }
    }
}
