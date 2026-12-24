using GD.Core.Sim;
using GD.Features.Trade.Sim;
using GD.UI;
using UnityEngine;
using TradeCommands = GD.Features.Trade.Sim.TradeFeature;

namespace GD.Features.Trade.View
{
    /// <summary>What the Sell tab of the Trade screen and the fuel cell key of Buy show: the spare modules under the cargo (TradeSell.cs); the fuel cells and the module parts held.</summary>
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

        // ---- fuel cells, on the Buy page

        /// <summary>The key that buys a fuel cell, null on the Sell page or in a game without cells.</summary>
        public UiButton CellKey { get; private set; }

        /// <summary>Beside the tabs of the Buy page, only when Core's <see cref="Cells"/> store exists (the lab makes it; without the lab the station sells no cells): how many cells are stored and the key that buys one.</summary>
        void CellBar(Simulation sim, in Purse purse, UiButton lastTab)
        {
            if (!(sim.World.Find<Cells>() is { } cells && cells.Has(view.Player))) return;
            var store = cells.Get(view.Player);
            var can = purse.Lode >= Tuning.CellPrice;
            var tabRect = (RectTransform)lastTab.transform;
            var x = tabRect.anchoredPosition.x + tabRect.sizeDelta.x + 10 * z;
            var words = "Fuel cells " + store.Count + "/" + store.Max;
            var label = store.HasRoom ? "Buy " + UiWords.Spaced(Tuning.CellPrice) + UiWords.LD : "Full";
            var wide = Mathf.CeilToInt(UiFont.Width(words, zf)) + 8 * z;
            var key = Kit.KeyWidth(label, zf);
            Kit.Card(root, x, 0, wide + key + 4 * z, th, 3, FrameStyle.Screen);
            Kit.Text(root, words, x + 4 * z, (th - UiFont.Cap * zf) / 2f, can ? Palette.White : Palette.Dim, zf);
            CellKey = Kit.Button(root, x + wide, 0, key, th, label, () => Send(TradeCommands.Cell), zf);
            CellKey.Interactable = can && store.HasRoom;
            CellKey.SetOn(can && store.HasRoom);
        }

        /// <summary>The shop of the dock the ship is over (the Trade key is only shown there): its eight items; null when the station sells nothing.</summary>
        Shop ShopHere(Simulation sim) =>
            Dock.At(sim.World, sim.World.Bodies.Get(view.Player).Pos, out var dock) ? TradeCommands.ShopAt(view.Data, dock.Name) : null;
    }
}
