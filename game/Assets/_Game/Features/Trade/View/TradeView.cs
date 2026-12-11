using GD.Core.Sim;
using GD.Core.View;
using GD.Features.Trade.Sim;
using GD.UI;
using UnityEngine;
using TradeCommands = GD.Features.Trade.Sim.TradeFeature;

namespace GD.Features.Trade.View
{
    /// <summary>Trade's View: the coins of the HUD and the Trade screen (docs/design/07-ui-controls.md → GUI; design/gdd-data.js → ui.screens → trade): on the left the cargo, a kind at a time or
    /// all of it, on the right the modules of the station's shop with price and how many you own. It only turns presses into <see cref="TradeCommands.Sell"/> and <see cref="TradeCommands.Buy"/> commands
    /// and draws what the Sim says (<see cref="Purse"/>, <see cref="Hold"/>, <see cref="Locker"/>). The button that opens it is the HUD's, shown over a station.</summary>
    public static class TradeView
    {
        public const string Screen = "Trade";

        public static void Start(ViewContext view)
        {
            view.Hud.Stat(HudSlots.Coins, Coins);
            view.Hud.Screen(Screen, (content, big) => content.gameObject.AddComponent<TradeScreen>().Init(view, big));
        }

        static (float, float)? Coins(Simulation sim, int player)
        {
            var purses = sim.World.Find<Purse>();
            return purses != null && purses.Has(player) ? (purses.Get(player).Coins, 0f) : ((float, float)?)null;
        }
    }

    /// <summary>The inside of the Trade screen: rebuilt whenever the coins, the cargo, the modules owned or the last refusal change, so a press shows at once.</summary>
    sealed class TradeScreen : MonoBehaviour, IScreenRefresh
    {
        ViewContext view;
        bool big;
        long shown = -1;
        RectTransform root;

        public void Init(ViewContext view, bool big)
        {
            this.view = view; this.big = big;
            root = (RectTransform)transform;
            Build();
        }

        public void Refresh()
        {
            if (Key() != shown) Build();
        }

        long Key()
        {
            var sim = view.Driver.Sim;
            var purses = sim?.World.Find<Purse>();
            if (purses == null || !purses.Has(view.Player)) return 0;
            ref var p = ref purses.Get(view.Player);
            var holds = sim.World.Find<Hold>();
            var hold = holds != null && holds.Has(view.Player) ? (long)Hold.Hash(0, holds.Get(view.Player)) : 0;
            return (long)p.Coins * 1000003L ^ hold * 31 ^ (sim.World.Lockers.Has(view.Player) ? (long)Locker.Hash(7, sim.World.Lockers.Get(view.Player)) : 0) ^ p.Version * 7919L ^ (long)p.Refused << 40 ^ (sim.World.Spares.Has(view.Player) ? (long)Spare.Hash(11, sim.World.Spares.Get(view.Player)) : 0);
        }

        void Send(string type) => view.Driver.Sim.Send(new Command(type, view.Player));

        void Build()
        {
            for (var i = root.childCount - 1; i >= 0; i--) { var child = root.GetChild(i).gameObject; if (Application.isPlaying) Destroy(child); else DestroyImmediate(child); }
            shown = Key();
            var sim = view.Driver.Sim;
            var purses = sim?.World.Find<Purse>();
            if (purses == null || !purses.Has(view.Player)) return;
            var purse = purses.Get(view.Player);
            int z = big ? 2 : 1, row = big ? view.Hud.TapMin : 24, w = (int)root.sizeDelta.x, h = (int)root.sizeDelta.y, col = (w - 10) / 2, below = 20 * z;
            Column(0, col, h - below, "Cargo");
            Column(col + 10, col, h - below, "Modules");
            Cargo(sim, purse, 0, col, row, z, h - below);
            Modules(sim, purse, col + 10, col, row, z);
            Kit.Text(root, "Coins  " + purse.Coins, w - (big ? 120 : 64) - 14, big ? -43 : -27, Palette.CoinText, 2, 1);   // in the frame's title row, left of Close
            if (purse.Message != null) Kit.Text(root, purse.Message, w / 2f, h - 14 * z + 2, Palette.Bad, z, .5f);
        }

        void Column(int x, int w, int h, string title)
        {
            Kit.Card(root, x, 0, w, h, 6, new FrameStyle("#8793a8", "#465066", "#131a2c"));
            Kit.Text(root, title, x + 12, 9, Palette.Dim, big ? 2 : 1);
        }

        void Cargo(Simulation sim, in Purse purse, int x, int w, int row, int z, int colHeight)
        {
            var holds = sim.World.Find<Hold>();
            var mid = TradeTuningOf();
            int y = 18 * z + 10, total = 0, n = 0, bw = big ? 100 : 56;
            if (holds != null && holds.Has(view.Player))
            {
                var items = holds.Get(view.Player).Items;
                for (var i = 0; i < items.Count; i++)
                {
                    var amount = items.AmountAt(i);
                    if (amount <= 0) continue;
                    var res = Resource.Find(view.Data, items.IdAt(i));
                    var worth = (int)(amount * mid.ResourceValue[res.Tier]);
                    total += worth; n++;
                    var id = items.IdAt(i);
                    Kit.Text(root, res.Name, x + 12, y + (row - 7 * z) / 2f, Palette.White, z);
                    Kit.Text(root, amount + " PCS", x + 12 + (big ? 230 : 120), y + (row - 7 * z) / 2f, Palette.Dim, z);
                    Kit.Text(root, "+" + worth, x + w - 16 - bw, y + (row - 7 * z) / 2f, Palette.CoinText, z, 1);
                    Kit.Button(root, x + w - 10 - bw, y, bw, row - 2, "Sell", () => Send(TradeCommands.SellOf(id)), z);
                    y += row;
                }
            }
            if (n == 0) { Kit.Text(root, "The hold is empty.", x + 12, y + 4, Palette.Dim, z); return; }
            Kit.Button(root, x + 10, colHeight - row - 8, w - 20, row - 2, "Sell all   +" + total, () => Send(TradeCommands.Sell), z);
        }

        /// <summary>The shop's modules that are of use (Core's <see cref="Spare"/> says which go in a free place or improve on a fitted one; without the fitting feature every one is listed), then the
        /// modules owned and not fitted, which sell back for a share of their price. Every part of a row is placed by its measured width, from the right: button, price, then "OWN n".</summary>
        void Modules(Simulation sim, in Purse purse, int x, int w, int row, int z)
        {
            var shop = ShopHere(sim);
            int y = 18 * z + 10, bw = big ? 100 : 56, right = x + w - 16 - bw;
            if (shop == null) { Kit.Text(root, "Nobody here sells anything.", x + 12, y + 4, Palette.Dim, z); return; }
            var locker = sim.World.Lockers.Has(view.Player) ? sim.World.Lockers.Get(view.Player).Items : new ModuleStock();
            var spare = sim.World.Spares.Has(view.Player) ? sim.World.Spares.Get(view.Player) : default;
            var mark = Mark.Find(view.Data, shop.Mark);
            var listed = 0;
            foreach (var id in shop.Modules)
            {
                if (spare.Useful != null && spare.Useful.Count(id, shop.Mark) < 1) continue;
                var module = ModuleKind.Find(view.Data, id);
                var price = module.Price * mark.Price;
                var can = purse.Coins >= price;
                float ty = y + (row - 7 * z) / 2f;
                var cost = price.ToString();
                Kit.Text(root, module.Name, x + 12, ty, Palette.White, z);
                Kit.Text(root, cost, right, ty, can ? Palette.CoinText : Palette.Bad, z, 1);
                Kit.Text(root, "OWN " + locker.Count(id, shop.Mark), right - PixelFont.Width(PixelFont.Normalize(cost), z) - 12 * z, ty, Palette.Dim, z, 1);
                var b = Kit.Button(root, x + w - 10 - bw, y, bw, row - 2, "Buy", () => Send(TradeCommands.BuyOf(id, shop.Mark)), z);
                b.Interactable = can;
                y += row; listed++;
            }
            if (listed == 0) { Kit.Text(root, "Nothing here fits your ship.", x + 12, y + 4, Palette.Dim, z); y += row; }
            if (spare.Free == null || spare.Free.Entries == 0) return;
            y += 8 * z;
            Kit.Text(root, "Spare modules", x + 12, y, Palette.Dim, z);
            y += 12 * z;
            var tuning = TradeTuningOf();
            for (var i = 0; i < spare.Free.Entries; i++)
            {
                var item = spare.Free.At(i);
                var module = ModuleKind.Find(view.Data, item.Module);
                var pay = (int)(module.Price * Mark.Find(view.Data, item.Mark).Price * tuning.SellShare);
                float ty = y + (row - 7 * z) / 2f;
                var plus = "+" + pay;
                Kit.Text(root, module.Name + " M" + item.Mark, x + 12, ty, Palette.White, z);
                Kit.Text(root, plus, right, ty, Palette.CoinText, z, 1);
                Kit.Text(root, "x" + item.Count, right - PixelFont.Width(PixelFont.Normalize(plus), z) - 12 * z, ty, Palette.Dim, z, 1);
                var module1 = item.Module; var mark1 = item.Mark;
                Kit.Button(root, x + w - 10 - bw, y, bw, row - 2, "Sell", () => Send(TradeCommands.ResellOf(module1, mark1)), z);
                y += row;
            }
        }

        TradeTuning TradeTuningOf() => TradeTuning.Of(view.Data);

        /// <summary>The shop of the dock the ship is over (the Trade button is only shown there).</summary>
        Shop ShopHere(Simulation sim) =>
            Dock.At(sim.World, sim.World.Bodies.Get(view.Player).Pos, out var dock) ? TradeCommands.ShopAt(view.Data, dock.Name) : null;
    }
}
