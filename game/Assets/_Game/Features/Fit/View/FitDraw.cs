using System.Collections.Generic;
using GD.Core.Sim;
using GD.Features.Fit.Sim;
using GD.UI;
using UnityEngine;
using UnityEngine.UI;

namespace GD.Features.Fit.View
{
    /// <summary>The upper part of the Fit screen: the lift, the small 3D picture of the ship and the plates on it. A plate is a flat, see-through tile where a module goes: the grid's cells sit on the middle of the
    /// ship (the decks), the engine plates on the model's engine anchors, the laser plates on its laser anchors. The model is the user's own ship, not a drawing.</summary>
    public sealed partial class FitScreen
    {
        static readonly FrameStyle PlateEmpty = new("#a9b8d0d8", "#46506690", "#0b102058"), PlateEngine = new("#4fd1c5e0", "#1d6b6490", "#0b1a1c58"), PlateGun = new("#ff6a5fe0", "#8a2a2490", "#1c0d0d58");

        int z, cs, gx, gy, topH, ch, w, h;
        float scale = 1f;
        Rect pictureRect;
        FitPicture picture;
        bool drawnOutside;
        RectTransform shipRoot, consoleRoot;
        RawImage pictureImage;

        void Build()
        {
            if (!Read(out _, out var cls, out _, out _)) return;
            var ship = rules.Ship(cls);
            z = big ? 2 : 1;
            w = (int)root.sizeDelta.x; h = (int)root.sizeDelta.y;
            ch = Mathf.RoundToInt(h * 0.4f);
            topH = h - ch - 6;
            if (layer > ship.Shape.Floors) layer = 0;
            var lift = big ? 150 : 84;
            pictureRect = new Rect(lift + 8, 0, w - lift - 8, topH);
            EnsurePicture();
            for (var i = root.childCount - 1; i >= 0; i--) if (root.GetChild(i) != pictureFrame) Kill(root.GetChild(i).gameObject);
            shipRoot = Kit.Rect("Ship", root, 0, 0, w, topH);
            consoleRoot = Kit.Rect("Console", root, 0, topH + 6, w, ch);
            shown = Key();
            BuildShip();
            BuildConsole();
        }

        Transform pictureFrame;

        void EnsurePicture()
        {
            if (pictureFrame) return;
            var canvas = GetComponentInParent<Canvas>();
            scale = canvas ? Mathf.Max(1f, canvas.scaleFactor) : 1f;
            var frame = Kit.Card(root, (int)pictureRect.x, 0, (int)pictureRect.width, topH, 6, new FrameStyle("#8793a8", "#465066", "#0b1020"));
            pictureFrame = frame.transform;
            picture = FitPicture.Make(view, Mathf.RoundToInt((pictureRect.width - 6) * scale), Mathf.RoundToInt((topH - 6) * scale));
            if (picture == null) return;
            var rect = Kit.Rect("Picture", pictureFrame, 3, 3, (int)pictureRect.width - 6, topH - 6);
            pictureImage = rect.gameObject.AddComponent<RawImage>();
            pictureImage.texture = picture.Texture;
            pictureImage.raycastTarget = false;
            drawnOutside = false;
        }

        void OnDestroy() => picture?.Dispose();

        /// <summary>The lift, the picture and the plates: the part that changes when the layer does (the drawers, and a drag from one, stay).</summary>
        void BuildShip()
        {
            for (var i = shipRoot.childCount - 1; i >= 0; i--) Kill(shipRoot.GetChild(i).gameObject);
            spots.Clear();
            if (!Read(out _, out var cls, out var fitting, out _)) return;
            var ship = rules.Ship(cls);
            var shape = ship.Shape;
            var outside = layer == shape.Floors;
            if (picture != null && outside != drawnOutside) { picture.Show(outside); drawnOutside = outside; }
            Lift(shape.Floors, big ? 150 : 84);
            Kit.Text(shipRoot, ship.Name.ToUpperInvariant(), pictureRect.x + 12, 10, Palette.White, big ? 4 : 2, 0, true);
            Size(shape);
            if (!outside) Floor(shape, fitting, layer); else Hull(shape, fitting);
            Highlight();
        }

        // ---- the lift: Floor 2, Floor 1 from the top, the Hull (outside) at the bottom

        void Lift(int floors, int width)
        {
            int bh = big ? view.Hud.TapMin : 22, y = 4;
            for (var n = 0; n <= floors; n++)
            {
                var index = n == floors ? floors : floors - 1 - n;   // Floor 2, Floor 1 from the top, the Hull at the bottom
                var b = Kit.Button(shipRoot, 0, y, width, bh, index == floors ? "Hull" : "Floor " + (index + 1), () => ShowLayer(index), z);
                b.SetOn(index == layer);
                y += bh + 4;
            }
        }

        // ---- the plates

        /// <summary>The size of a plate and where the grid goes: on the middle of the model, the engine row under it. A plate is never smaller than a finger on a phone (data/hud.json phoneTapMin).</summary>
        void Size(ShipShape shape)
        {
            var model = picture != null ? picture.Extent.y * pictureRect.height : pictureRect.height * 0.8f;
            var least = big ? view.Hud.TapMin : 26;
            cs = Mathf.Clamp(Mathf.RoundToInt(model * 0.62f / (shape.H + 1)), least, 64) / 2 * 2;
            var middle = picture != null ? picture.Middle : new Vector2(0.5f, 0.5f);
            var mx = pictureRect.x + middle.x * pictureRect.width;
            var my = middle.y * pictureRect.height;
            gx = Mathf.RoundToInt(mx - cs * shape.W / 2f);
            gy = Mathf.RoundToInt(my - cs * (shape.H + 1) / 2f);
            gy = Mathf.Clamp(gy, 8, Mathf.Max(8, topH - cs * (shape.H + 1) - 8));
        }

        Vector2 Art(Vector2 where) => new Vector2(pictureRect.x + where.x * pictureRect.width, where.y * pictureRect.height);

        void Floor(ShipShape shape, List<Placed> fitting, int floor)
        {
            for (var y = 0; y < shape.H; y++)
                for (var x = 0; x < shape.W; x++) Slot(gx + x * cs, gy + y * cs, shape.W * shape.H * floor + y * shape.W + x, PlateEmpty);
            var n = Mathf.Max(1, shape.Engines / shape.Floors);
            var below = gy + cs * shape.H + 4;
            var engineAt = new Vector2[n];
            for (var i = 0; i < n; i++)
            {
                var at = TryAnchor("engine_", floor * n + i, out var found) ? found : new Vector2(gx + (i + 0.5f) * cs * shape.W / n, below + cs / 2f);
                engineAt[i] = new Vector2(Mathf.RoundToInt(at.x - cs / 2f), Mathf.Clamp(Mathf.RoundToInt(at.y - cs / 2f), below, Mathf.Max(below, topH - cs - 4)));
                Slot((int)engineAt[i].x, (int)engineAt[i].y, shape.Inner + floor * n + i, PlateEngine);
            }
            foreach (var p in fitting)
            {
                var kind = rules.Module(p.Module);
                var (mw, mh) = rules.Size(p);
                if (kind.Kind == SlotKind.Inner)
                {
                    var (f, x, y) = FitRules.Where(shape, p.Cell);
                    if (f == floor) Module(gx + x * cs, gy + y * cs, mw * cs, mh * cs, p);
                }
                else if (kind.Kind == SlotKind.Engine && (p.Cell - shape.Inner) / n == floor)
                    Module((int)engineAt[(p.Cell - shape.Inner) % n].x, (int)engineAt[(p.Cell - shape.Inner) % n].y, cs, cs, p);
            }
        }

        /// <summary>Where the model's anchor of a slot is in the art pixels of the ship part, or false when there is no picture or no such anchor.</summary>
        bool TryAnchor(string kind, int index, out Vector2 at)
        {
            at = default;
            if (picture == null || !picture.Anchor(kind, index, out var where)) return false;
            at = Art(where);
            return true;
        }

        void Hull(ShipShape shape, List<Placed> fitting)
        {
            var middle = Art(picture != null ? picture.Middle : new Vector2(0.5f, 0.5f));
            for (var i = 0; i < shape.Outer; i++)
            {
                var cell = shape.Inner + shape.Engines + i;
                var at = TryAnchor("laser_", i, out var found) ? found : new Vector2(middle.x + (i % 2 == 0 ? -1 : 1) * (cs * shape.W / 2f + cs), middle.y - cs * (shape.H / 2f) + i / 2 * (cs + 4));
                int x = Mathf.RoundToInt(at.x - cs / 2f), y = Mathf.Clamp(Mathf.RoundToInt(at.y - cs / 2f), 4, Mathf.Max(4, topH - cs - 4));
                Slot(x, y, cell, PlateGun);
                var held = fitting.FindIndex(p => p.Cell == cell);
                if (held >= 0) Module(x, y, cs, cs, fitting[held]);
            }
        }

        FitPointer Slot(int x, int y, int cell, FrameStyle style)
        {
            var frame = Kit.Card(shipRoot, x + 1, y + 1, cs - 2, cs - 2, 3, style);
            frame.raycastTarget = true;
            spots.Add(new Spot { Frame = frame, Cell = cell, Corner = 3, Normal = style });
            var p = frame.gameObject.AddComponent<FitPointer>();
            p.Screen = this; p.Cell = cell;
            return p;
        }

        void Module(int x, int y, int width, int height, in Placed placed)
        {
            var colour = Colour(placed.Module);
            var style = new FrameStyle(colour, Color32.Lerp(colour, new Color32(0, 0, 0, 255), 0.5f), Color32.Lerp(colour, new Color32(8, 12, 24, 255), 0.7f));
            var card = Kit.Card(shipRoot, x + 1, y + 1, width - 2, height - 2, 3, style);
            card.raycastTarget = true;
            spots.Add(new Spot { Frame = card, Cell = placed.Cell, Corner = 3, Normal = style });
            var p = card.gameObject.AddComponent<FitPointer>();
            p.Screen = this; p.Cell = placed.Cell; p.Module = placed.Module; p.Mark = placed.Mark;
            var category = rules.Module(placed.Module).Cat;
            var pic = Mathf.Min(width, height) - 2 - 10 * z;
            var icon = Kit.Rect("Art", card.transform, (width - 2 - pic) / 2, 3, pic, pic).gameObject.AddComponent<Image>();
            icon.sprite = ModuleArt.Of(category, colour); icon.raycastTarget = false;
            Kit.Text(card.transform, "M" + placed.Mark, (width - 2) / 2f, height - 2 - 8 * z, Palette.White, z, .5f);
        }
    }
}
