using GD.Core.Sim;
using GD.Features.Trade.Sim;
using GD.UI;
using UnityEngine;
using TradeCommands = GD.Features.Trade.Sim.TradeFeature;

namespace GD.Features.Trade.View
{
    /// <summary>What the Sell and Cells tabs of the Trade screen show: the spare modules under the cargo (TradeSell.cs); the fuel cells and the module parts held.</summary>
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

        /// <summary>The modules owned and not fitted, which sell back for a share of their price.</summary>
        int Spares(Simulation sim, RectTransform body, int x, int y, int w)
        {
            var spare = sim.World.Spares.Has(view.Player) ? sim.World.Spares.Get(view.Player) : default;
            if (spare.Free == null || spare.Free.Entries == 0) return y;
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
            return y;
        }

        // ---- Cells: fuel cells and module parts, on two pedestals of the hall (TradeHall.Cells.cs)

        /// <summary>The height of the key under the rack.</summary>
        float KeyH => big ? view.Hud.TapMin : 26f;

        /// <summary>The key that buys a cell, null on the other tabs.</summary>
        public UiButton CellKey { get; private set; }

        /// <summary>The Cells tab, only when Core's <see cref="Cells"/> store exists (the lab makes it; without the lab the station sells no cells): the rack and its card with what is stored and the price, the
        /// key that buys one under it, and beside it the module parts, which nobody sells.</summary>
        void Cells(Simulation sim, in Purse purse, int message)
        {
            CellKey = null;
            if (hall == null) { Kit.Text(root, "The hall is dark. Its room did not load.", w / 2f, h / 2f, Palette.Dim, zf, .5f); return; }
            var store = sim.World.Find<Cells>().Get(view.Player);
            var held = sim.World.Find<ModuleParts>();
            var parts = held != null && held.Has(view.Player) ? held.Get(view.Player) : default;
            var price = Tuning.CellPrice;
            var can = purse.Lode >= price;
            hall.Counted(store.Count, store.Max, parts.Count);
            hall.Plate(hall.CellSlot, "Fuel cells " + store.Count + "/" + store.Max, UiWords.Spaced(price) + UiWords.LD, Palette.White, can ? Palette.LodeText : Palette.Bad);
            hall.Plate(hall.PartSlot, "Module parts", parts.Count + "/" + parts.Max, Palette.White, Palette.AntimatterText);
            Rect left = hall.CardBox(hall.CellSlot), right = hall.CardBox(hall.PartSlot);
            int kw = Mathf.RoundToInt(Mathf.Clamp(left.width * w, 90 * z, 180 * z)), kh = Mathf.RoundToInt(KeyH);
            CellKey = Kit.Button(root, Mathf.Round(left.center.x * w - kw / 2f), Mathf.Round(left.yMax * h) + 4 * z, kw, kh, store.HasRoom ? "Buy" : "Full", () => Send(TradeCommands.Cell), 1.2f * zf);
            CellKey.Interactable = can && store.HasRoom;
            CellKey.SetOn(can && store.HasRoom);
            Kit.Text(root, "Made in the lab, for M3 and M4.", right.center.x * w, right.yMax * h + 4 * z + (kh - UiFont.Cap * zf) / 2f, Palette.Normal, zf, .5f);
            if (message == 0) Kit.Text(root, "A jump to another system burns cells. The lab makes them too, slower.", w / 2f, h - 12 * z, Palette.Dim, .9f * zf, .5f);
        }

        /// <summary>The shop of the dock the ship is over (the Trade key is only shown there): its eight items; null when the station sells nothing.</summary>
        Shop ShopHere(Simulation sim) =>
            Dock.At(sim.World, sim.World.Bodies.Get(view.Player).Pos, out var dock) ? TradeCommands.ShopAt(view.Data, dock.Name) : null;
    }
}
