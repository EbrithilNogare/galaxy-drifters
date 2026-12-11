using System.Collections.Generic;
using GD.Core.Sim;
using GD.Features.Fit.Sim;
using GD.UI;
using UnityEngine;
using UnityEngine.UI;

namespace GD.Features.Fit.View
{
    /// <summary>The ship's own console (design/gdd-data.js → ui.screens → fit): a steel plate with screws and three screens: the numbers as segment gauges (what the module in hand would change shows green for
    /// gained segments and red for lost ones, with the number beside), the drawers (a tab for every kind, a row with a picture for every module owned) and the module in hand.</summary>
    public sealed partial class FitScreen
    {
        static readonly FrameStyle Steel = new("#9aa4b5", "#4d5667", "#2c3446"), ScreenStyle = new("#1f3a44", "#0e1c26", "#06101a");
        static readonly Color32 Gained = new Color32(0x3f, 0xd6, 0xa8, 255), Lost = new Color32(0xff, 0x5a, 0x4f, 255), Off = new Color32(0x1a, 0x21, 0x30, 255);

        static Image Fill(Transform parent, int x, int y, int width, int height, Color32 colour)
        {
            var img = Kit.Rect("Fill", parent, x, y, width, height).gameObject.AddComponent<Image>();
            img.color = colour; img.raycastTarget = false;
            return img;
        }

        void BuildConsole()
        {
            for (var i = consoleRoot.childCount - 1; i >= 0; i--) Kill(consoleRoot.GetChild(i).gameObject);
            if (!Read(out var fitted, out var cls, out var fitting, out var stock)) return;
            var ship = rules.Ship(cls);
            Kit.Card(consoleRoot, 0, 0, w, ch, 6, Steel);
            foreach (var sx in new[] { 5 * z, w - 9 * z })   // the screws: a light square with a dark slot
                foreach (var sy in new[] { 5 * z, ch - 9 * z })
                {
                    Fill(consoleRoot, sx, sy, 4 * z, 4 * z, Palette.Dim);
                    Fill(consoleRoot, sx + z, sy + 2 * z - z / 2, 2 * z, z, Off);
                }
            int pad = 12 * z, gap = 8 * z, sy0 = (big ? 6 : 10) * z, sh = ch - 2 * sy0;
            int w1 = Mathf.RoundToInt(w * (big ? 0.34f : 0.27f)), w3 = Mathf.RoundToInt(w * (big ? 0.22f : 0.23f)), w2 = w - 2 * pad - w1 - w3 - 2 * gap;
            int x1 = pad, x2 = x1 + w1 + gap, x3 = x2 + w2 + gap;
            foreach (var (x, width) in new[] { (x1, w1), (x2, w2), (x3, w3) }) Kit.Card(consoleRoot, x, sy0, width, sh, 3, ScreenStyle);
            Stats(ship, fitting, stock, x1, sy0, w1, sh);
            Drawers(ship, fitting, stock, x2, sy0, w2, sh);
            Hand(ship, fitting, stock, fitted, x3, sy0, w3, sh);
        }

        // ---- screen 1: the numbers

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

        void Stats(ShipClass ship, List<Placed> fitting, ModuleStock stock, int x, int y, int width, int height)
        {
            var now = rules.Report(ship.Id, fitting);
            var after = WithHeld(ship.Shape, stock, fitting);
            var next = after == null ? now : rules.Report(ship.Id, after);
            var rows = new (string label, float a, float b, string kind, bool less)[]
            {
                ("HP", ship.Hull, ship.Hull, "defense", false), ("Shield", now.Stats.Shield, next.Stats.Shield, "defense", false), ("Regen", now.Stats.Regen, next.Stats.Regen, "defense", false),
                ("Cargo", now.Stats.Cargo, next.Stats.Cargo, "cargo", false), ("Speed", now.Stats.Speed, next.Stats.Speed, "engine", false), ("Damage", now.Stats.Dps, next.Stats.Dps, "laser", false),
                ("Power", now.Use, next.Use, "power", true),
            };
            int inner = 8 * z, top = big ? 4 * z : 7 * z, step = (height - top - 4 * z) / rows.Length, seg = 5 * z;
            var labelW = 0;
            foreach (var r in rows) labelW = Mathf.Max(labelW, PixelFont.Width(PixelFont.Normalize(r.label), z));
            var numW = PixelFont.Width(big ? "-00 000" : "-000 0000", z);
            for (var i = 0; i < rows.Length; i++)
            {
                var (label, a, b, kind, less) = rows[i];
                var ty = y + top + i * step;
                var max = kind == "power" ? Mathf.Max(next.Supply, 1f) : Mathf.Max(Mathf.Max(a, b) * 1.25f, 1f);
                var value = kind == "power" ? $"{b:0.#}/{next.Supply:0.#}" : $"{b:0.#}";
                Kit.Text(consoleRoot, label, x + inner, ty, Palette.Dim, z);
                var overload = kind == "power" && b > next.Supply;
                Kit.Text(consoleRoot, value, x + width - inner, ty, overload ? Palette.Bad : Palette.White, z, 1);
                var d = Mathf.Round((b - a) * 10f) / 10f;
                if (d != 0f) Kit.Text(consoleRoot, (d > 0 ? "+" : "-") + Mathf.Abs(d).ToString("0.#"), x + width - inner - PixelFont.Width(PixelFont.Normalize(value), z) - 6 * z, ty, d > 0 != less ? Palette.Good : Palette.Bad, z, 1);
                // a phone has no room for a gauge under its label: one line, the gauge between the label and the numbers
                int gx0 = big ? x + inner + labelW + 8 * z : x + inner, gx1 = big ? x + width - inner - numW - 6 * z : x + width - inner, gy0 = big ? ty + 2 * z : ty + 10 * z;
                int segs = Mathf.Max(1, (gx1 - gx0) / seg);
                int p = Mathf.Min(segs, Mathf.RoundToInt(a / max * segs)), q = Mathf.Min(segs, Mathf.RoundToInt(b / max * segs));
                var on = colours.TryGetValue(kind, out var c) ? c : Palette.Dim;
                for (var s = 0; s < segs; s++)
                    Fill(consoleRoot, gx0 + s * seg, gy0, seg - z, 3 * z, s < Mathf.Min(p, q) ? on : s < p ? Lost : s < q ? Gained : Off);
            }
        }

        // ---- screen 2: the drawers

        void Drawers(ShipClass ship, List<Placed> fitting, ModuleStock stock, int x, int y, int width, int height)
        {
            var categories = view.Data.Get(Category.Topic());
            if (tab >= categories.Count) tab = 0;
            int th = big ? view.Hud.TapMin : 18, gapTab = 3, tx = x + 5;
            var tabW = (width - 10 - gapTab * (categories.Count - 1)) / categories.Count;
            for (var i = 0; i < categories.Count; i++)
            {
                var index = i;
                var name = categories[i].Name;
                if (name.Length > 3) name = name.Substring(0, 3);
                var colour = colours.TryGetValue(categories[i].Id, out var c) ? c : Palette.Dim;
                var dark = Color32.Lerp(colour, new Color32(8, 12, 24, 255), 0.5f);
                var card = Kit.Card(consoleRoot, tx, y + 5, tabW, th, 3, i == tab ? new FrameStyle(colour, colour, Color32.Lerp(colour, new Color32(8, 12, 24, 255), 0.6f)) : new FrameStyle(dark, new Color32(20, 26, 40, 255), new Color32(11, 16, 32, 255)));
                card.raycastTarget = true;
                card.gameObject.AddComponent<FitClick>().Do = () => { tab = index; BuildConsole(); };
                Kit.Text(card.transform, name, tabW / 2f, (th - 7) / 2f, Palette.White, 1, .5f);
                tx += tabW + gapTab;
            }
            int top = y + th + 12, row = big ? view.Hud.TapMin : 26;
            var scroll = UiScroll.Make(consoleRoot, x + 4, top, width - 8, height - (top - y) - 6);
            var n = 0;
            for (var i = 0; i < stock.Entries; i++)
            {
                var item = stock.At(i);
                if (rules.Module(item.Module)?.Cat != categories[tab].Id) continue;
                DrawerRow(scroll.Content, n++ * row, width - 8, row, item, FitRules.Free(stock, fitting, item.Module, item.Mark));
            }
            if (n == 0) Kit.Text(consoleRoot, "None owned. Modules are sold at stations.", x + 8, top + 6, Palette.Dim, z);
            scroll.SetContentHeight(n * row);
        }

        void DrawerRow(RectTransform parent, int y, int width, int row, Stocked item, int free)
        {
            var kind = rules.Module(item.Module);
            var colour = Colour(item.Module);
            var card = Kit.Card(parent, 0, y, width, row - 2, 3, held == item.Module && heldMark == item.Mark ? Orange : new FrameStyle(Color32.Lerp(colour, new Color32(8, 12, 24, 255), 0.5f), new Color32(20, 26, 40, 255), new Color32(14, 20, 38, 255)));
            card.raycastTarget = true;
            var pointer = card.gameObject.AddComponent<FitPointer>();
            pointer.Screen = this; pointer.Module = item.Module; pointer.Mark = item.Mark;
            int pic = Mathf.Min(row - 8, 20 * z);
            var icon = Kit.Rect("Art", card.transform, 5, (row - 2 - pic) / 2, pic, pic).gameObject.AddComponent<Image>();
            icon.sprite = ModuleArt.Of(kind.Cat, free > 0 ? colour : Color32.Lerp(colour, new Color32(20, 26, 40, 255), 0.6f)); icon.raycastTarget = false;
            float ty = (row - 2 - 7 * z) / 2f;
            var tag = "M" + item.Mark;
            Kit.Text(card.transform, tag, 5 + pic + 6, ty, Palette.Dim, z);
            Kit.Text(card.transform, kind.Name, 5 + pic + 6 + PixelFont.Width(PixelFont.Normalize(tag), z) + 6 * z, ty, free > 0 ? Palette.White : Palette.Dim, z);
            Kit.Text(card.transform, free + "/" + item.Count, width - 8, ty, free > 0 ? Palette.Good : Palette.Dim, z, 1);
        }

        // ---- screen 3: the module in hand

        void Hand(ShipClass ship, List<Placed> fitting, ModuleStock stock, in Fitted fitted, int x, int y, int width, int height)
        {
            int ty = y + 8 * z, step = 11 * z, tx = x + 8 * z;
            if (held != null && rules.Module(held) is ModuleKind kind)
            {
                var mark = rules.MarkOf(heldMark);
                var (mw, mh) = mark.SizeFor(kind);
                var title = (kind.Name + " M" + heldMark).ToUpperInvariant();
                Kit.Text(consoleRoot, title, tx, ty, Palette.White, PixelFont.Width(PixelFont.Normalize(title), 2 * z) < width - 16 * z ? 2 * z : z);
                ty += (PixelFont.Width(PixelFont.Normalize(title), 2 * z) < width - 16 * z ? 18 : 11) * z;
                Kit.Text(consoleRoot, kind.Cat, tx, ty, Colour(held), z); ty += step + 2 * z;
                var factor = mark.FactorFor(kind);
                foreach (var pair in kind.Out) { Kit.Text(consoleRoot, "+" + (pair.Value * factor).ToString("0.#") + " " + Label(pair.Key), tx, ty, Palette.Good, z); ty += step; }
                Kit.Text(consoleRoot, "Size", tx, ty, Palette.Dim, z);
                for (var u = 0; u < mw; u++)
                    for (var v = 0; v < mh; v++) Fill(consoleRoot, tx + 36 * z + u * 7 * z, ty + v * 7 * z - z, 6 * z, 6 * z, Colour(held));
                ty += (mh * 7 + 4) * z;
                Kit.Text(consoleRoot, "Power " + (kind.Use * mw * mh).ToString("0.#"), tx, ty, Palette.Coins, z); ty += step;
                Kit.Text(consoleRoot, FitRules.Free(stock, fitting, held, heldMark) + " free of " + stock.Count(held, heldMark), tx, ty, Palette.Dim, z);
            }
            else Wrapped(consoleRoot, "Drag a module onto the ship, or tap it, then tap a place. Tap a fitted one to take it out.", tx, ty, width - 16 * z, Palette.Dim);
            if (fitted.Message != null)
            {
                var lines = Lines(fitted.Message, width - 16 * z);
                Wrapped(consoleRoot, fitted.Message, tx, y + height - 6 * z - lines * step, width - 16 * z, Palette.Bad);
            }
        }
    }
}
