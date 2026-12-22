using System.Collections.Generic;
using GD.Core.Sim;
using GD.Features.Trade.Sim;
using GD.UI;
using UnityEngine;
using TradeCommands = GD.Features.Trade.Sim.TradeFeature;

namespace GD.Features.Trade.View
{
    /// <summary>The Sell and Cells tabs of the Trade screen, panels over the hall: the clerk's counter offer, every resource on its own and the spare modules; the fuel cells and the module parts held.</summary>
    public sealed partial class TradeScreen
    {
        // ---- parts every tab uses

        /// <summary>A row of the table: a dim card, the name on the left; returns its rect. The caller adds what goes right of the name.</summary>
        RectTransform Row(Transform parent, int y, int w, string name, Color32 colour)
        {
            var card = Kit.Card(parent, 0, y, w, row - 3, 3, FrameStyle.Row).rectTransform;
            Kit.Text(card, name, 10 * zf, (row - 3 - UiFont.Cap * zf) / 2f, colour, zf);
            return card;
        }

        /// <summary>Right-aligned words in a row, x being their right end; returns the x left of them.</summary>
        float Right(RectTransform card, float x, string text, Color32 colour)
        {
            Kit.Text(card, text, x, (row - 3 - UiFont.Cap * zf) / 2f, colour, zf, 1f);
            return x - UiFont.Width(text, zf) - 12 * zf;
        }

        UiButton Key(RectTransform card, int w, string label, string command, bool can = true, bool lit = false)
        {
            var b = Kit.Button(card, w - bw - 3, 2, bw, row - 7, label, () => Send(command), zf);
            b.Interactable = can;
            b.SetOn(lit && can);
            return b;
        }

        TradeTuning Tuning => TradeTuning.Of(view.Data);

        // ---- Sell: the counter offer and the hold, one resource at a time

        void Sell(Simulation sim, RectTransform body)
        {
            int w = (int)body.sizeDelta.x, h = (int)body.sizeDelta.y, offerW = Mathf.RoundToInt(w * .42f), listX = offerW + 12 * z, listW = w - listX;
            var holds = sim.World.Find<Hold>();
            var items = new List<(string id, string name, int amount, int worth)>();
            if (holds != null && holds.Has(view.Player))
            {
                var stock = holds.Get(view.Player).Items;
                for (var i = 0; i < stock.Count; i++)
                {
                    if (stock.AmountAt(i) <= 0) continue;
                    var res = Resource.Find(view.Data, stock.IdAt(i));
                    items.Add((stock.IdAt(i), res.Name, stock.AmountAt(i), Perks.Whole(sim.World, view.Player, Perk.Sell, Tuning.Worth(res.Tier, stock.AmountAt(i)))));
                }
            }
            var offer = Kit.Card(body, 0, 0, offerW, h, 6, FrameStyle.Glass).rectTransform;
            Kit.Brackets(offer, 0, 0, offerW, h, 10 * z, Palette.A(Palette.Holo, .7f), z);
            float y = 12 * zf, x = 14 * zf;
            Kit.Text(offer, "Trade desk / " + (Dock.At(sim.World, sim.World.Bodies.Get(view.Player).Pos, out var dock) ? dock.Name : "station"), x, y, Palette.Label, .9f * zf); y += 16 * zf;
            var said = items.Count == 0 ? "\"Your hold is empty. Come back with something I can weigh.\"" : "\"I can take all of it. I will say it is worth more than it is. You will say thank you.\"";
            foreach (var line in UiWords.Wrap(said, offerW - 2 * x, zf)) { Kit.Text(offer, line, x, y, Palette.Text, zf); y += 12 * zf; }
            if (items.Count == 0) { Kit.Text(body, "The hold is empty.", listX, 0, Palette.Dim, zf); Spares(sim, body, listX, Mathf.RoundToInt(22 * zf), listW); return; }   // the spares below the line, never over it
            var total = 0; var what = "";
            foreach (var it in items) { total += it.worth; what += (what.Length > 0 ? ", " : "For ") + it.amount + " " + it.name; }
            var bh = big ? view.Hud.TapMin : 30;
            y = Mathf.Max(y + 6 * zf, (h - bh) / 2f - 30 * zf);   // the offer in the middle of the card, the quote above it, Sell all at the bottom
            foreach (var line in UiWords.Wrap(what, offerW - 2 * x, .85f * zf)) { Kit.Text(offer, line, x, y, Palette.Dim, .85f * zf); y += 11 * zf; }
            y += 6 * zf;
            Kit.Text(offer, "+" + UiWords.Spaced(total) + " LD", x, y, Palette.LodeText, 3 * zf, 0, TextLook.Glow);
            var all = Kit.Button(offer, x, h - bh - 12 * zf, Mathf.RoundToInt(offerW - 2 * x), bh, "Sell all", () => Send(TradeCommands.Sell), 1.3f * zf);
            all.SetOn(true);
            Kit.Text(body, "Let me pick", listX, 0, Palette.Label, .9f * zf);
            int ly = Mathf.RoundToInt(14 * zf);
            foreach (var it in items)
            {
                var card = Row(body, ly, listW, it.name, Palette.White).transform as RectTransform;
                card.anchoredPosition = new Vector2(listX, -ly);
                Key(card, listW, "Sell", TradeCommands.SellOf(it.id));
                var rx = Right(card, listW - bw - 12 * zf, "+" + it.worth, Palette.LodeText);
                Right(card, rx, it.amount + " pcs", Palette.Dim);
                ly += row;
            }
            Spares(sim, body, listX, ly + 6 * z, listW);
        }

        /// <summary>The modules owned and not fitted, which sell back for a share of their price.</summary>
        void Spares(Simulation sim, RectTransform body, int x, int y, int w)
        {
            var spare = sim.World.Spares.Has(view.Player) ? sim.World.Spares.Get(view.Player) : default;
            if (spare.Free == null || spare.Free.Entries == 0) return;
            var head = false;
            for (var i = 0; i < spare.Free.Entries; i++)
            {
                var item = spare.Free.At(i);
                var module = ModuleKind.Find(view.Data, item.Module);
                if (module.Price == 0) continue;   // it came with a skill: nobody buys it
                if (!head) { Kit.Text(body, "Spare modules", x, y, Palette.Label, .9f * zf); y += Mathf.RoundToInt(14 * zf); head = true; }
                var pay = Tuning.ResellPrice(module, Mark.Find(view.Data, item.Mark));
                var card = Row(body, y, w, module.Name + " M" + item.Mark, Palette.White);
                card.anchoredPosition = new Vector2(x, -y);
                Key(card, w, "Sell", TradeCommands.ResellOf(item.Module, item.Mark));
                var rx = Right(card, w - bw - 12 * zf, "+" + pay, Palette.LodeText);
                Right(card, rx, "x" + item.Count, Palette.Dim);
                y += row;
            }
        }

        // ---- Cells: fuel cells and module parts

        /// <summary>The fuel cell row, only when Core's <see cref="Cells"/> store exists (the lab makes it; without the lab the station sells no cells), and the module parts held.</summary>
        void Cells(Simulation sim, in Purse purse, RectTransform body)
        {
            int w = (int)body.sizeDelta.x, y = 0;
            var cells = sim.World.Find<Cells>();
            if (cells == null || !cells.Has(view.Player)) return;
            var store = cells.Get(view.Player);
            var price = Tuning.CellPrice;
            var card = Row(body, y, w, "Fuel cell", Palette.White);
            Kit.Icon(card, "Cell", w * .3f, (row - 3) / 2f, .6f * zf);
            Key(card, w, "Buy", TradeCommands.Cell, purse.Lode >= price && store.HasRoom);
            var left = Right(card, w - bw - 12 * zf, UiWords.Spaced(price) + " LD", purse.Lode >= price ? Palette.LodeText : Palette.Bad);
            Right(card, left, "Cells " + store.Count + "/" + store.Max, store.HasRoom ? Palette.Dim : Palette.Bad);
            y += row;
            var parts = sim.World.Find<ModuleParts>();
            if (parts != null && parts.Has(view.Player))
            {
                var p = parts.Get(view.Player);
                var info = Row(body, y, w, "Module parts", Palette.Normal);
                Right(info, w - 12 * zf, p.Count + "/" + p.Max + "  made in the lab", Palette.Dim);
                y += row;
            }
            Kit.Text(body, "A jump to another system burns cells. The lab makes them too, slower.", 4, y + 8 * zf, Palette.Dim, .9f * zf);
        }

        /// <summary>The shop of the dock the ship is over (the Trade key is only shown there): its eight items; null when the station sells nothing.</summary>
        Shop ShopHere(Simulation sim) =>
            Dock.At(sim.World, sim.World.Bodies.Get(view.Player).Pos, out var dock) ? TradeCommands.ShopAt(view.Data, dock.Name) : null;
    }
}
