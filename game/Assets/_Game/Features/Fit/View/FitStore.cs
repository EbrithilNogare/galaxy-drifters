using System.Collections.Generic;
using GD.Core.View;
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
        /// <summary>The fitting with the module in hand put where it goes first (a free place, or a swap), or null when there is nothing in hand, it goes nowhere, or it is a fitted module being carried.</summary>
        List<Placed> WithHeld(ShipShape shape, ModuleStock stock, List<Placed> fitting)
        {
            if (held == null || rules.Module(held) == null || dragFrom >= 0) return null;   // a fitted module carried is already counted: a move changes nothing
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
            // with the pilot's skills, as the HUD shows them
            var world = view.Driver.Sim.World;
            ShipStats On(in FitReport r) => Perks.On(world, view.Player, r.Stats);
            ShipStats has = On(now), can = On(most);
            var then = next.HasValue ? On(next.Value) : (ShipStats?)null;
            var hull = Perks.Whole(world, view.Player, Perk.Hull, (int)ship.Hull);
            var rows = new (string icon, BarKind? kind, Color32 colour, float value, float max, float? then, bool less)[]
            {
                ("Hp", BarKind.Hp, default, hull, hull, null, false),
                ("Shield", BarKind.Shield, default, has.Shield, can.Shield, then?.Shield, false),
                ("Energy", BarKind.Energy, default, now.Energy, most.Energy, next?.Energy, false),
                ("Power", BarKind.Energy, default, now.Use, Mathf.Max(1f, (next ?? now).Supply), next?.Use, true),
                ("Cargo", BarKind.Cargo, default, has.Cargo, can.Cargo, then?.Cargo, false),
                ("Speed", null, Palette.Holo, has.Speed, can.Speed, then?.Speed, false),
                ("Laser", BarKind.Hp, default, has.Dps, can.Dps, then?.Dps, false),
                ("Regen", BarKind.Shield, default, has.Regen, can.Regen, then?.Regen, false),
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

        static readonly SlotKind[] Sections = { SlotKind.Inner, SlotKind.Engine, SlotKind.Outer };
        static string SectionName(SlotKind kind) => kind == SlotKind.Inner ? "Inner" : kind == SlotKind.Engine ? "Engines" : "Lasers";
        ScrollRect listScroll;
        float listAt;   // how far the list is scrolled down: it stays there when the screen is drawn again after a module went in or out
        /// <summary>The headings of the list as drawn, top down (the tests read them).</summary>
        public List<string> Headings { get; } = new List<string>();

        /// <summary>How many tiles go across the list: 3 (4 on a desktop), fewer when a tile would be lower than a finger's tap on a phone (<paramref name="big"/>).</summary>
        public static int Columns(int inner, int gap, int tapMin, bool big)
        {
            var cols = big ? 3 : 4;
            while (cols > 1 && big && (inner - (cols - 1) * gap) / cols < tapMin) cols--;
            return cols;
        }

        static float SizeFactor(bool big) => big ? 1.6f : 1f;
        static int StoreWidth(int screen, bool big) => Mathf.RoundToInt(screen * (big ? .33f : .34f));
        /// <summary>The share of a tile its picture takes across and down; the module in hand under the pointer is as large as that.</summary>
        const float PictureAcross = .92f, PictureDown = .86f;

        /// <summary>The side of a tile and how many go across, in a list <paramref name="store"/> units wide.</summary>
        static (int tile, int cols, int pad, int gap) Grid(int store, float zoom, int tapMin, bool phone)
        {
            int pad = Mathf.RoundToInt(6 * zoom), gap = Mathf.RoundToInt(5 * zoom), inner = store - 2 * pad, cols = Columns(inner, gap, tapMin, phone);
            return ((inner - (cols - 1) * gap) / cols, cols, pad, gap);
        }

        /// <summary>The side of a tile of the list on this screen (art units).</summary>
        int TileSide() => Grid(StoreWidth((int)root.sizeDelta.x, big), SizeFactor(big), view.Hud.TapMin, big).tile;

        /// <summary>The most real pixels of the screen a module's picture takes across or down on this screen.</summary>
        float PicturePixels()
        {
            var canvas = GetComponentInParent<Canvas>();
            return TileSide() * PictureAcross * (canvas ? Mathf.Max(1f, canvas.scaleFactor) : 1f);
        }

        /// <summary>The list: under each heading of the ship's sections (Inner, Engines, Lasers; docs/design/01-ship.md) the modules owned for it, each a tile of its real model. A tile is at least the phone's tap height.</summary>
        void BuildStore()
        {
            if (!Read(out _, out _, out var fitting, out var stock)) return;
            var (tile, cols, pad, gap) = Grid(storeW, zt, view.Hud.TapMin, big);
            int sh = (int)storeRoot.sizeDelta.y, inner = storeW - 2 * pad;
            Headings.Clear();
            var field = Kit.Card(storeRoot, 0, 0, storeW, sh, 5, FrameStyle.Field);
            field.raycastTarget = true;
            Kit.Text(storeRoot, "Modules", pad + 2, pad, Palette.Label, .9f * zt);
            int top = pad + Mathf.RoundToInt(12 * zt), nameH = Mathf.RoundToInt(11 * zt), headH = Mathf.RoundToInt(13 * zt);
            var scroll = UiScroll.Make(storeRoot, pad, top, inner, sh - top - pad);
            listScroll = scroll.Viewport.GetComponent<ScrollRect>();
            var y = 0;
            foreach (var section in Sections)
            {
                var items = new List<Stocked>();
                foreach (var category in view.Data.Get(Category.Topic()))
                    for (var i = 0; i < stock.Entries; i++)
                        if (rules.Module(stock.At(i).Module) is ModuleKind kind && kind.Kind == section && kind.Cat == category.Id) items.Add(stock.At(i));
                if (items.Count == 0) continue;
                Headings.Add(SectionName(section));
                Kit.Text(scroll.Content, SectionName(section), 2, y + 1, Palette.Label, .85f * zt);
                var rule = Kit.Rect("Rule", scroll.Content, 0, y + headH - 2, inner, 1).gameObject.AddComponent<Image>();
                rule.color = Palette.A(Palette.Dim, .45f); rule.raycastTarget = false;
                y += headH;
                for (var k = 0; k < items.Count; k++)
                    Tile(scroll.Content, (k % cols) * (tile + gap), y + (k / cols) * (tile + nameH + gap), tile, nameH, items[k], FitRules.Free(stock, fitting, items[k].Module, items[k].Mark));
                y += ((items.Count + cols - 1) / cols) * (tile + nameH + gap) + gap;
            }
            if (y == 0) Kit.Text(storeRoot, "None owned. Stations sell modules.", pad + 2, top + 4, Palette.Dim, .85f * zt);
            scroll.SetContentHeight(y);
            ScrollList(listAt);
            listScroll.onValueChanged.AddListener(_ => listAt = scroll.Content.anchoredPosition.y);
        }

        /// <summary>Scrolls the list down by <paramref name="y"/> art units, as far as it goes (the pictures and tests use it).</summary>
        public void ScrollList(float y)
        {
            if (!listScroll) return;
            var content = listScroll.content;
            listAt = Mathf.Clamp(y, 0f, Mathf.Max(0f, content.rect.height - listScroll.viewport.rect.height));
            content.anchoredPosition = new Vector2(0f, listAt);
        }

        /// <summary>How far down the list stands now.</summary>
        public float ListAt => listScroll ? listScroll.content.anchoredPosition.y : 0f;

        /// <summary>Holds the list still while a module is carried (a wobble of the pointer must not scroll it).</summary>
        internal void Lock(bool on) { if (listScroll) listScroll.enabled = !on; }

        void Tile(RectTransform parent, int x, int y, int tile, int nameH, Stocked item, int free)
        {
            var kind = rules.Module(item.Module);
            var colour = Colour(item.Module);
            var chosen = held == item.Module && heldMark == item.Mark;
            var card = Kit.Card(parent, x, y, tile, tile, 4, chosen ? FrameStyle.Chosen : free > 0 ? FrameStyle.Row : FrameStyle.Off);
            card.raycastTarget = true;
            var pointer = card.gameObject.AddComponent<FitItem>();
            pointer.Screen = this; pointer.Module = item.Module; pointer.Mark = item.Mark;
            var pic = Picture(card.transform, item.Module, item.Mark, tile * (1f - PictureAcross) / 2f, tile * .04f, tile * PictureAcross, tile * PictureDown);
            if (pic != null && free == 0) pic.color = new Color(1, 1, 1, .35f);
            var foot = Kit.Rect("Kind", card.transform, 3, tile - 4, tile - 6, Mathf.Max(1, Mathf.RoundToInt(2 * zt))).gameObject.AddComponent<Image>();
            foot.color = free > 0 ? colour : Palette.A(colour, .35f); foot.raycastTarget = false;
            if (kind.Level(item.Mark) > 0) Kit.Text(card.transform, "M" + item.Mark, 4, 4, Palette.Dim, .75f * zt);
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
            var tile = TileSide();   // the card's own picture, at the card's size
            ghost = Kit.Rect("Ghost", root, 0, 0, tile * PictureAcross, tile * PictureDown);
            Picture(ghost, module, mark, 0, 0, tile * PictureAcross, tile * PictureDown);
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
            if (ghost) Scrap.Kill(ghost.gameObject);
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

        /// <summary>The cell of the module or place of the ship under a screen position (the tests use it), or -1.</summary>
        public int PlaceAt(Vector2 screen, Camera eventCamera) => PickAt(screen, eventCamera);

        /// <summary>The cell the pointer is on, the default <see cref="FitInput.Pick"/>: the anchor cell of the fitted module whose model the pointer's ray meets (nearest first), else the floor tile of the shown layer under it; -1 off the grid.</summary>
        internal int PickAt(Vector2 screen, Camera eventCamera)
        {
            if (PictureAt(screen, eventCamera) is not { } p || marks == null || picture == null) return -1;
            if (marks.ModelAt(picture.Ray(p)) is { } model)
                foreach (var pair in fittedModels) if (pair.Value == model) return pair.Key;
            return marks.At(p)?.Cell ?? -1;
        }

        internal bool OverList(Vector2 screen, Camera eventCamera) => storeRoot && RectTransformUtility.RectangleContainsScreenPoint(storeRoot, screen, eventCamera);
    }
}
