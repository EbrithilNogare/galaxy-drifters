using GD.Core.Sim;
using GD.Features.Trade.Sim;
using GD.UI;
using UnityEngine;
using TradeCommands = GD.Features.Trade.Sim.TradeFeature;

namespace GD.Features.Trade.View
{
    /// <summary>The fuel cell key of the Buy tab, and the shop of the station the ship is over.</summary>
    public sealed partial class TradeScreen
    {
        TradeTuning Tuning => TradeTuning.Of(view.Data);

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
