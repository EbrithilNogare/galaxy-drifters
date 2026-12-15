using System.Collections.Generic;
using GD.Core.Sim;
using GD.Features.Fit.Sim;
using GD.UI;
using UnityEngine;
using UnityEngine.UI;

namespace GD.Features.Fit.View
{
    /// <summary>The ship's numbers and the modules you own. The numbers are the HUD's stat rows (<see cref="UiStatRow"/>, the user's note: "the same UI as the HUD's HP"), two rows of four across the top, each
    /// bar full at the most this hull can reach (<see cref="FitLimits"/>; HP is always full, power is what the modules use of what is made) with ten even ticks; the number is the value alone (only power reads "used/made",
    /// so no number reads as a share of a tank); with a module in hand each shows what it would
    /// become (a gain green beyond the fill, a loss red, the change beside it). The modules are a square grid of their 3D pictures with the name under each (the kind's colour on its foot, the mark in its corner,
    /// how many are free of how many owned), grouped by kind in the order of data/categories.json; a tile with none free is dimmed.</summary>
    public sealed partial class FitScreen
    {
        /// <summary>The fitting with the module in hand put where it goes first (a free place, or a swap), or null when there is nothing in hand or it goes nowhere.</summary>
        List<Placed> WithHeld(ShipShape shape, ModuleStock stock, List<Placed> fitting)
        {
            if (held == null || rules.Module(held) == null) return null;
            var kind = rules.Module(held).Kind;
            int from = kind == SlotKind.Inner ? 0 : kind == SlotKind.Engine ? shape.Inner : shape.Inner + shape.Engines;
            int count = kind == SlotKind.Inner ? shape.Inner : kind == SlotKind.Engine ? shape.Engines : shape.Outer;
            for (var pass = 0; pass < 2; pass++)   // a free place first, then a swap
                for (var cell = from; cell < from + count; cell++)
                {
                    var next = new List<Placed>(fitting);
                    if (rules.PutAround(shape, stock, next, new Placed(held, heldMark, cell)) == null && (pass == 1 || next.Count > fitting.Count)) return next;
                }
            return null;
        }

        void BuildStats()
        {
            if (!Read(out _, out var cls, out var fitting, out var stock)) return;
            var ship = rules.Ship(cls);
            var now = rules.Report(cls, fitting);
            var after = WithHeld(ship.Shape, stock, fitting);
            FitReport? next = after == null ? (FitReport?)null : rules.Report(cls, after);
            var most = FitLimits.Most(rules, cls);
            var rows = new (string icon, BarKind? kind, Color32 colour, float value, float max, float? then, bool less)[]
            {
                ("Hp", BarKind.Hp, default, ship.Hull, ship.Hull, null, false),
                ("Shield", BarKind.Shield, default, now.Stats.Shield, most.Stats.Shield, next?.Stats.Shield, false),
                ("Energy", BarKind.Energy, default, now.Energy, most.Energy, next?.Energy, false),
                ("Power", BarKind.Energy, default, now.Use, Mathf.Max(1f, (next ?? now).Supply), next?.Use, true),
                ("Cargo", BarKind.Cargo, default, now.Stats.Cargo, most.Stats.Cargo, next?.Stats.Cargo, false),
                ("Speed", null, Palette.Holo, now.Stats.Speed, most.Stats.Speed, next?.Stats.Speed, false),
                ("Laser", BarKind.Hp, default, now.Stats.Dps, most.Stats.Dps, next?.Stats.Dps, false),
                ("Regen", BarKind.Shield, default, now.Stats.Regen, most.Stats.Regen, next?.Stats.Regen, false),
            };
            int gap = Mathf.RoundToInt(8 * zt), cw = (w - 3 * gap) / 4, rh = Mathf.RoundToInt(15 * zt), bh = Mathf.RoundToInt(10 * zt), deltaW = Mathf.RoundToInt(30 * zt);
            int numbers = UiFont.WidthUnits("/00000", .8f * zt) + Mathf.RoundToInt(2 * zt), end = Mathf.RoundToInt(3 * zt);
            for (var i = 0; i < rows.Length; i++)
            {
                var r = rows[i];
                var colour = r.kind.HasValue ? Palette.Of(r.kind.Value) : r.colour;
                var power = r.icon == "Power";
                var row = Kit.StatRow(statsRoot, (i % 4) * (cw + gap), (i / 4) * (rh + Mathf.RoundToInt(4 * zt)), cw, rh, bh, r.icon, colour, .8f * zt, power ? numbers : end, deltaW: deltaW, tenths: true, showMax: power);
                row.Preview(r.value, Mathf.Max(r.max, r.value, .01f), r.then, r.less);
            }
        }

        void BuildStore()
        {
            if (!Read(out _, out _, out var fitting, out var stock)) return;
            int pad = Mathf.RoundToInt(6 * zt), cols = big ? 3 : 4, gap = Mathf.RoundToInt(5 * zt), sh = (int)storeRoot.sizeDelta.y;
            var field = Kit.Card(storeRoot, 0, 0, storeW, sh, 6, FrameStyle.Field);
            field.raycastTarget = true;
            if (!storeRoot.TryGetComponent<FitList>(out var list)) list = storeRoot.gameObject.AddComponent<FitList>();
            list.Screen = this;   // a fitted module dropped anywhere on the list comes out (the drop climbs from the tile or the scroll to here)
            Kit.Text(storeRoot, "Modules", pad + 2, pad, Palette.Label, .9f * zt);
            int top = pad + Mathf.RoundToInt(12 * zt), tile = (storeW - 2 * pad - (cols - 1) * gap) / cols, nameH = Mathf.RoundToInt(11 * zt);
            var scroll = UiScroll.Make(storeRoot, pad, top, storeW - 2 * pad, sh - top - pad);
            var n = 0;
            foreach (var category in view.Data.Get(Category.Topic()))
                for (var i = 0; i < stock.Entries; i++)
                {
                    var item = stock.At(i);
                    if (rules.Module(item.Module)?.Cat != category.Id) continue;
                    Tile(scroll.Content, (n % cols) * (tile + gap), (n / cols) * (tile + nameH + gap), tile, nameH, item, FitRules.Free(stock, fitting, item.Module, item.Mark));
                    n++;
                }
            if (n == 0) Kit.Text(storeRoot, "None owned. Stations sell modules.", pad + 2, top + 4, Palette.Dim, .85f * zt);
            scroll.SetContentHeight(((n + cols - 1) / cols) * (tile + nameH + gap));
        }

        void Tile(RectTransform parent, int x, int y, int tile, int nameH, Stocked item, int free)
        {
            var kind = rules.Module(item.Module);
            var colour = Colour(item.Module);
            var chosen = held == item.Module && heldMark == item.Mark;
            var card = Kit.Card(parent, x, y, tile, tile, 4, chosen ? FrameStyle.Chosen : free > 0 ? FrameStyle.Row : FrameStyle.Off);
            card.raycastTarget = true;
            var pointer = card.gameObject.AddComponent<FitPointer>();
            pointer.Screen = this; pointer.Module = item.Module; pointer.Mark = item.Mark;
            var pic = Picture(card.transform, item.Module, item.Mark, tile * .04f, tile * .04f, tile * .92f, tile * .86f);
            if (pic != null && free == 0) pic.color = new Color(1, 1, 1, .35f);
            var foot = Kit.Rect("Kind", card.transform, 3, tile - 4, tile - 6, Mathf.Max(1, Mathf.RoundToInt(2 * zt))).gameObject.AddComponent<Image>();
            foot.color = free > 0 ? colour : Palette.A(colour, .35f); foot.raycastTarget = false;
            Kit.Text(card.transform, "M" + item.Mark, 4, 4, Palette.Dim, .75f * zt);
            Kit.Text(card.transform, free + "/" + item.Count, tile - 4, tile - 8 - UiFont.Cap * .75f * zt, free > 0 ? Palette.Good : Palette.Dim, .75f * zt, 1, TextLook.Rim);
            var name = kind.Name;
            var size = .75f * zt;
            while (size > .5f * zt && UiFont.Width(name, size) > tile) size -= .05f;
            Kit.Text(parent, name, x + tile / 2f, y + tile + 3 * zt, free > 0 ? Palette.Text : Palette.Dim, size, .5f);
        }

        /// <summary>The 3D picture of a module (its piece of <see cref="ModuleIcons"/>' sheet; <paramref name="w"/> × <paramref name="h"/> units at x, y, kept in proportion and centred) on <paramref name="parent"/>.</summary>
        RawImage Picture(Transform parent, string module, int mark, float x, float y, float w, float h)
        {
            if (!ModuleIcons.TryGet(ModelOf(module, mark), out var tex, out var uv)) return null;
            float aspect = uv.width * tex.width / Mathf.Max(1f, uv.height * tex.height), pw = w, ph = h;
            if (pw / ph > aspect) pw = ph * aspect; else ph = pw / aspect;
            var rt = Kit.Rect("Picture", parent, x + (w - pw) / 2f, y + (h - ph) / 2f, pw, ph);
            var img = rt.gameObject.AddComponent<RawImage>();
            img.texture = tex; img.uvRect = uv; img.raycastTarget = false;
            return img;
        }

        // ---- the module in hand off the ship: its 3D picture under the pointer

        RectTransform ghost;

        void MakeGhost(string module, int mark)
        {
            KillGhost();
            var size = Mathf.RoundToInt(40 * zt);
            ghost = Kit.Rect("Ghost", root, 0, 0, size, size);
            Picture(ghost, module, mark, 0, 0, size, size);
            ghost.gameObject.SetActive(false);
        }

        void MoveGhost(Vector2 screen, Camera eventCamera)
        {
            if (!ghost || !RectTransformUtility.ScreenPointToLocalPointInRectangle(root, screen, eventCamera, out var local)) return;
            var r = root.rect;   // the ghost's anchor is the root's top left
            ghost.anchoredPosition = new Vector2(local.x - r.xMin - ghost.sizeDelta.x / 2f, local.y - r.yMax + ghost.sizeDelta.y / 2f);
            ghost.SetAsLastSibling();
        }

        void ShowGhost(bool on) { if (ghost && ghost.gameObject.activeSelf != on) ghost.gameObject.SetActive(on); }

        void KillGhost()
        {
            if (ghost) Kill(ghost.gameObject);
            ghost = null;
        }

        /// <summary>The point of the ship's picture under a screen position (0..1 from the left and the top), or null when it is off the picture.</summary>
        Vector2? PictureAt(Vector2 screen, Camera eventCamera)
        {
            if (!stage || !RectTransformUtility.ScreenPointToLocalPointInRectangle(stage, screen, eventCamera, out var local)) return null;
            var r = stage.rect;
            var p = new Vector2((local.x - r.xMin) / r.width, (r.yMax - local.y) / r.height);
            return p.x >= 0f && p.x <= 1f && p.y >= 0f && p.y <= 1f ? p : (Vector2?)null;
        }

        /// <summary>Where a point of the world (in the picture's copy of the ship) is on the screen as a pointer sees it: the picture's camera, then the stage's rect (the tests click there).</summary>
        public Vector2 ScreenOf(Vector3 world, Camera eventCamera)
        {
            var p = picture.Where(world);
            var r = stage.rect;
            var local = new Vector2(r.xMin + p.x * r.width, r.yMax - p.y * r.height);
            return RectTransformUtility.WorldToScreenPoint(eventCamera, stage.TransformPoint(local));
        }

        /// <summary>The place of the ship under a screen position (the tests and FitStage use it), or -1.</summary>
        public int PlaceAt(Vector2 screen, Camera eventCamera) => PictureAt(screen, eventCamera) is { } p && SpotAt(p) is { } s ? s.Cell : -1;

        /// <summary>The tile under a point of the picture (0..1 from the left and the top): the module standing there if the pointer is on one, else the floor tile (<see cref="FitMarks.At(Ray, Vector2)"/>).</summary>
        FitMarks.Spot SpotAt(Vector2 p) => marks == null || picture == null ? null : marks.At(picture.Ray(p), p);
    }
}
