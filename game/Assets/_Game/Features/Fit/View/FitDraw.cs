using System.Collections.Generic;
using GD.Core.Sim;
using GD.Features.Fit.Sim;
using GD.UI;
using UnityEngine;
using UnityEngine.UI;

namespace GD.Features.Fit.View
{
    /// <summary>The layout of the Fit screen and its middle: the floor keys and the ship. The ship is the 3D interior render of one deck (or its outside for the hull) and every plate and module sits on the
    /// deck's own grid cells (<see cref="FitPicture.Cell"/>): a 2 × 2 module covers exactly four cells. Engine plates sit on the model's engine anchors, laser plates on its laser anchors.</summary>
    public sealed partial class FitScreen
    {
        static readonly FrameStyle PlateEmpty = new(Palette.Hex("#5fe0ff70"), Palette.Hex("#06161e30")), PlateEngine = new(Palette.Hex("#4fd1c5b0"), Palette.Hex("#0b1a1c40")),
            PlateGun = new(Palette.Hex("#ff6a5fb0"), Palette.Hex("#1c0d0d40"));

        float zt, cs;
        int w, h, statsH, keysW, storeW;
        Rect shipRect;
        FitPicture picture;
        RectTransform shipRoot, statsRoot, storeRoot;
        Transform pictureFrame;
        int drawnLayer = -1;

        void Build()
        {
            if (!Read(out _, out var cls, out _, out _)) return;
            var ship = rules.Ship(cls);
            zt = big ? 1.6f : 1f;
            w = (int)root.sizeDelta.x; h = (int)root.sizeDelta.y;
            if (layer > ship.Shape.Floors) layer = 0;
            statsH = Mathf.RoundToInt(2 * 15 * zt + 4 * zt);
            keysW = big ? Mathf.Max(view.Hud.TapMin, 64) : 46;
            storeW = Mathf.RoundToInt(w * (big ? .33f : .34f));
            int gap = Mathf.RoundToInt(8 * zt), top = statsH + gap;
            shipRect = new Rect(keysW + gap, top, w - keysW - storeW - 2 * gap, h - top - Mathf.RoundToInt(14 * zt));
            EnsurePicture();
            for (var i = root.childCount - 1; i >= 0; i--) if (root.GetChild(i) != pictureFrame) Kill(root.GetChild(i).gameObject);
            statsRoot = Kit.Rect("Stats", root, 0, 0, w, statsH);
            shipRoot = Kit.Rect("Ship", root, 0, 0, w, h);
            storeRoot = Kit.Rect("Store", root, w - storeW, top, storeW, h - top);
            shown = Key();
            BuildStats();
            BuildShip();
            BuildStore();
        }

        /// <summary>The pictures of the Fit screens made: one whose screen is gone is let go before a new one is made (the editor runs no OnDestroy, and the picture pool has few layers).</summary>
        static readonly List<(FitScreen owner, FitPicture picture)> Made = new List<(FitScreen, FitPicture)>();

        void EnsurePicture()
        {
            if (pictureFrame) return;
            for (var i = Made.Count - 1; i >= 0; i--)
                if (!Made[i].owner) { Made[i].picture.Dispose(); Made.RemoveAt(i); }
            var canvas = GetComponentInParent<Canvas>();
            var scale = canvas ? Mathf.Max(1f, canvas.scaleFactor) : 1f;
            var frame = Kit.Card(root, shipRect.x, shipRect.y, shipRect.width, shipRect.height, 6, FrameStyle.Field);
            pictureFrame = frame.transform;
            picture = FitPicture.Make(view, Mathf.RoundToInt((shipRect.width - 4) * scale), Mathf.RoundToInt((shipRect.height - 4) * scale));
            if (picture == null) return;
            Made.Add((this, picture));
            var image = Kit.Rect("Picture", pictureFrame, 2, 2, shipRect.width - 4, shipRect.height - 4).gameObject.AddComponent<RawImage>();
            image.texture = picture.Texture;
            image.raycastTarget = false;
            drawnLayer = -1;
        }

        void OnDestroy()
        {
            picture?.Dispose();
            Made.RemoveAll(m => m.owner == this);
        }

        /// <summary>The floor keys, the plates and the modules on the ship, and the line under it: the part that changes with the layer and the module in hand.</summary>
        void BuildShip()
        {
            for (var i = shipRoot.childCount - 1; i >= 0; i--) Kill(shipRoot.GetChild(i).gameObject);
            spots.Clear();
            if (!Read(out var fitted, out var cls, out var fitting, out _)) return;
            var ship = rules.Ship(cls);
            var shape = ship.Shape;
            var outside = layer == shape.Floors;
            if (picture != null && layer != drawnLayer) { picture.Show(outside, layer); drawnLayer = layer; }
            Keys(shape.Floors);
            Kit.Text(shipRoot, ship.Name, shipRect.x + 8 * zt, shipRect.y + 7 * zt, Palette.White, 1.4f * zt, 0, TextLook.Rim);
            Kit.Text(shipRoot, outside ? "Hull" : "Deck " + (layer + 1), shipRect.x + 8 * zt, shipRect.y + 20 * zt, Palette.Label, .9f * zt, 0, TextLook.Rim);
            cs = CellSize(shape);
            if (!outside) Floor(shape, fitting, layer); else Hull(shape, fitting);
            Line(fitted.Message);
            Highlight();
        }

        // ---- the floor keys: small square keys, "Deck" over a big number, the Hull with a laser (the phone version of the user's pick, on every screen)

        void Keys(int floors)
        {
            int kh = big ? Mathf.Max(view.Hud.TapMin, 64) : 46, gap = Mathf.RoundToInt(6 * zt);
            for (var n = 0; n <= floors; n++)
            {
                var index = n;
                var b = Kit.Button(shipRoot, 0, shipRect.y + n * (kh + gap), keysW, kh, "", () => ShowLayer(index), zt);
                b.SetOn(index == layer);
                var ink = index == layer ? Palette.White : Palette.Menu;
                Kit.Text(b.transform, index == floors ? "Hull" : "Deck", keysW / 2f, kh * .16f, Palette.Label, .75f * zt, .5f);
                if (index == floors) Kit.Icon(b.transform, "Laser", keysW / 2f, kh * .62f, kh * .42f / Icons.Size).color = ink;
                else Kit.Text(b.transform, (index + 1).ToString(), keysW / 2f, kh * .42f, ink, 2.4f * zt, .5f, index == layer ? TextLook.Glow : TextLook.Plain);
            }
        }

        // ---- the plates

        /// <summary>A grid point in the screen's units (x columns from the left edge, y rows from the front).</summary>
        Vector2 At(ShipShape shape, float x, float y)
        {
            var p = picture != null ? picture.Cell(x, y, shape.W, shape.H) : new Vector2(.5f + (x - shape.W / 2f) * .08f, .5f + (y - shape.H / 2f) * .08f);
            return new Vector2(shipRect.x + 2 + p.x * (shipRect.width - 4), shipRect.y + 2 + p.y * (shipRect.height - 4));
        }

        float CellSize(ShipShape shape) => Mathf.Abs(At(shape, 1, 0).x - At(shape, 0, 0).x);

        Vector2 Art(Vector2 where) => new Vector2(shipRect.x + 2 + where.x * (shipRect.width - 4), shipRect.y + 2 + where.y * (shipRect.height - 4));

        void Floor(ShipShape shape, List<Placed> fitting, int floor)
        {
            for (var y = 0; y < shape.H; y++)
                for (var x = 0; x < shape.W; x++)
                {
                    var p = At(shape, x, y);
                    Slot(p.x, p.y, cs, cs, shape.W * shape.H * floor + y * shape.W + x, PlateEmpty);
                }
            var n = Mathf.Max(1, shape.Engines / shape.Floors);
            var engineAt = new Vector2[n];
            var below = At(shape, 0, shape.H).y + .25f * cs;   // the deck's engine tiles lie just behind the grid
            var columns = EngineColumns(shape);
            for (var i = 0; i < n; i++)
            {
                var x = columns.Count >= n ? columns[i] : At(shape, (i + .5f) * shape.W / n, 0).x;
                engineAt[i] = new Vector2(x - cs / 2f, below);
                Slot(engineAt[i].x, engineAt[i].y, cs, cs, shape.Inner + floor * n + i, PlateEngine);
            }
            foreach (var p in fitting)
            {
                var kind = rules.Module(p.Module);
                var (mw, mh) = rules.Size(p);
                if (kind.Kind == SlotKind.Inner)
                {
                    var (f, x, y) = FitRules.Where(shape, p.Cell);
                    if (f == floor) { var at = At(shape, x, y); Module(at.x, at.y, mw * cs, mh * cs, p); }
                }
                else if (kind.Kind == SlotKind.Engine && (p.Cell - shape.Inner) / n == floor)
                    Module(engineAt[(p.Cell - shape.Inner) % n].x, engineAt[(p.Cell - shape.Inner) % n].y, cs, cs, p);
            }
        }

        /// <summary>Where across the engines sit (the model's engine anchors, one column for each, left to right; the decks share them), in the screen's units.</summary>
        List<float> EngineColumns(ShipShape shape)
        {
            var xs = new List<float>();
            for (var i = 0; picture != null && i < shape.Engines; i++)
                if (picture.Anchor("engine_", i, out var at))
                {
                    var x = Art(at).x;
                    if (!xs.Exists(v => Mathf.Abs(v - x) < cs * .3f)) xs.Add(x);
                }
            xs.Sort();
            return xs;
        }

        void Hull(ShipShape shape, List<Placed> fitting)
        {
            var middle = At(shape, shape.W / 2f, shape.H / 2f);
            for (var i = 0; i < shape.Outer; i++)
            {
                var cell = shape.Inner + shape.Engines + i;
                var at = picture != null && picture.Anchor("laser_", i, out var found) ? Art(found)
                    : new Vector2(middle.x + (i % 2 == 0 ? -1 : 1) * (cs * shape.W / 2f + cs), middle.y - cs * (shape.H / 2f) + i / 2 * (cs + 4));
                Slot(at.x - cs / 2f, at.y - cs / 2f, cs, cs, cell, PlateGun);
                var placed = fitting.FindIndex(p => p.Cell == cell);
                if (placed >= 0) Module(at.x - cs / 2f, at.y - cs / 2f, cs, cs, fitting[placed]);
            }
        }

        FitPointer Slot(float x, float y, float width, float height, int cell, FrameStyle style)
        {
            var frame = Kit.Card(shipRoot, x + 1, y + 1, width - 2, height - 2, 2, style);
            frame.raycastTarget = true;
            spots.Add(new Spot { Frame = frame, Cell = cell, Normal = style });
            var p = frame.gameObject.AddComponent<FitPointer>();
            p.Screen = this; p.Cell = cell;
            return p;
        }

        /// <summary>A fitted module: its picture over its cells (turned when it lies across), a thin edge in its kind's colour and its mark in the corner.</summary>
        void Module(float x, float y, float width, float height, in Placed placed)
        {
            var colour = Colour(placed.Module);
            var style = new FrameStyle(Palette.A(colour, .85f), new Color32(0, 0, 0, 0), colour);
            var card = Kit.Card(shipRoot, x + 1, y + 1, width - 2, height - 2, 2, style);
            card.raycastTarget = true;
            spots.Add(new Spot { Frame = card, Cell = placed.Cell, Normal = style });
            var p = card.gameObject.AddComponent<FitPointer>();
            p.Screen = this; p.Cell = placed.Cell; p.Module = placed.Module; p.Mark = placed.Mark;
            Picture(card.transform, placed.Module, placed.Mark, 0, 0, width - 2, height - 2, placed.Turned);
            var tag = Kit.Text(card.transform, "M" + placed.Mark, width - 4 - 2 * zt, height - 4 - UiFont.Cap * .75f * zt - 2 * zt, Palette.White, .75f * zt, 1, TextLook.Rim);
            tag.transform.SetAsLastSibling();
        }

        /// <summary>The line under the ship: what to do, the module in hand, or why the Sim said no (in red).</summary>
        void Line(string message)
        {
            float y = shipRect.yMax + 4 * zt;
            string text; Color32 colour;
            if (message != null) { text = message; colour = Palette.Bad; }
            else if (held != null && rules.Module(held) is ModuleKind kind && rules.MarkOf(heldMark) is Mark mark)
            {
                var (mw, mh) = mark.SizeFor(kind);
                var power = kind.Use * (kind.Grows ? mw * mh : 1);
                text = kind.Name + " M" + heldMark + ": " + kind.Note + " Power " + power.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) + ". Tap a lit place.";
                colour = Palette.ChosenText;
            }
            else { text = "Drag a module onto the ship, or tap it, then a place. Tap a fitted one to take it out."; colour = Palette.Dim; }
            Kit.Text(shipRoot, text, shipRect.x + 4, y, colour, .85f * zt);
        }
    }
}
