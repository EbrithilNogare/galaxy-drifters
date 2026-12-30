using System.Collections.Generic;
using GD.Core.Sim;
using GD.Core.View;
using GD.Features.Trade.Sim;
using GD.UI;
using UnityEngine;
using TradeCommands = GD.Features.Trade.Sim.TradeFeature;

namespace GD.Features.Trade.View
{
    /// <summary>The Sell tab (the user's pick "Platforms like in Buy", card #481): every ore of the hold lies on a platform of the hall's Sell side as a heap of hexagons, one for each cell it has in the cargo window, with a
    /// plate: name, pieces, value. A press on a platform chooses it, and the keys at the foot sell 1, 10, 100, 1000 or all of it, each with its lode;
    /// beside them everything at once. A platform keeps its goods while the screen is open, sold out too, so a second press never sells another ore.</summary>
    public sealed partial class TradeScreen
    {
        static readonly int[] Lots = { 1, 10, 100, 1000 };

        readonly List<string> wares = new List<string>();   // ores, in the order of the platforms: the ore there was most of first
        string chosen;

        /// <summary>The ore the keys sell (null: nothing).</summary>
        public string Ore => chosen;

        public void Choose(string id) { chosen = id; Build(); }

        /// <summary>The platform an ore hangs on now (-1: none).</summary>
        public int PlatformOf(string id)
        {
            for (var slot = TradeHall.BuySlots; slot < TradeHall.Slots; slot++) if (WareAt(slot, out var ware) && ware == id) return slot;
            return -1;
        }

        bool WareAt(int slot, out string ware)
        {
            var i = slot - TradeHall.BuySlots;
            var there = slot >= TradeHall.BuySlots && slot < TradeHall.Slots && i < wares.Count;
            ware = there ? wares[i] : null;
            return there;
        }

        static Hold HoldOf(Simulation sim, int player) => sim.World.Find<Hold>() is { } holds && holds.Has(player) ? holds.Get(player) : new Hold { Items = new Stock(new string[0]) };

        int Left(Simulation sim, string ore) => ore == null ? 0 : HoldOf(sim, view.Player).Items.Of(ore);

        /// <summary>The goods in their order: new ones come after those that hang there already.</summary>
        void Gather(Simulation sim)
        {
            var items = HoldOf(sim, view.Player).Items;
            var order = new List<int>();
            for (var i = 0; i < items.Count; i++) if (items.AmountAt(i) > 0) order.Add(i);
            order.Sort((a, b) => items.AmountAt(a) != items.AmountAt(b) ? items.AmountAt(b).CompareTo(items.AmountAt(a)) : a.CompareTo(b));
            foreach (var i in order) if (!wares.Contains(items.IdAt(i))) wares.Add(items.IdAt(i));
            if (chosen == null && wares.Count > 0) chosen = wares[0];
        }

        /// <summary>The goods and plates of the Sell platforms.</summary>
        void StockSell(Simulation sim)
        {
            Gather(sim);
            if (hall == null) return;
            var hold = HoldOf(sim, view.Player);
            var cells = new Dictionary<string, int>();
            foreach (var i in HoldGrid.Fill(hold.Items, hold.Capacity)) if (i >= 0) cells[hold.Items.IdAt(i)] = cells.TryGetValue(hold.Items.IdAt(i), out var n) ? n + 1 : 1;
            for (var slot = TradeHall.BuySlots; slot < TradeHall.Slots; slot++)
            {
                var at = slot;
                if (!WareAt(slot, out var ware)) { hall.Restock(slot, true, () => { hall.Stock(at, null); hall.Plate(at, null, null, default, default); }); continue; }
                var left = Left(sim, ware);
                var picked = ware == chosen;
                var name = NameOf(ware);
                var price = left > 0 ? "+" + UiWords.Spaced(Worth(sim, ware, left)) + UiWords.LD : "Sold";
                var count = left > 0 ? UiWords.Spaced(left) + " pcs" : null;
                hall.Restock(slot, true, () =>
                {
                    if (left <= 0) hall.Stock(at, null);
                    else hall.Heap(at, ware, Palette.Hex(Resource.Find(view.Data, ware).Color), cells.TryGetValue(ware, out var hexagons) ? hexagons : 1);
                    hall.Plate(at, name, price, left > 0 ? PlateInk.Text : PlateInk.Dim, left > 0 ? PlateInk.Text : PlateInk.Dim, left <= 0, picked, count);
                });
            }
        }

        string NameOf(string ore) => Resource.Find(view.Data, ore).Name;

        /// <summary>What <paramref name="pieces"/> of an ore bring now.</summary>
        int Worth(Simulation sim, string ore, int pieces) => TradeCommands.Pays(Tuning, sim.World, view.Player, Resource.Find(view.Data, ore).Tier, HoldOf(sim, view.Player).Items.Of(ore), pieces);

        /// <summary>The keys' height at the foot of the Sell side, and all the foot takes from the picture.</summary>
        int SellKeys => big ? view.Hud.TapMin : 36;
        float SellFoot => SellKeys + 6 * z + 16 * zf + (big ? 22f : 14f);

        void Sell(Simulation sim)
        {
            if (hall == null) { Kit.Text(root, "The hall is dark. Its room did not load.", w / 2f, h / 2f, Palette.Dim, zf, .5f); }
            var items = HoldOf(sim, view.Player).Items;
            var total = 0;
            for (var i = 0; i < items.Count; i++) if (items.AmountAt(i) > 0) total += Worth(sim, items.IdAt(i), items.AmountAt(i));
            int bh = SellKeys, y = h - bh - 4 * z, side = Mathf.RoundToInt(w * .19f), gap = 4 * z;

            // everything at once
            var sum = Kit.Card(root, 4 * z, y, side, bh, 4, FrameStyle.Screen).transform;
            Kit.Text(sum, "For everything", 6 * zf, bh / 2f - 12 * zf, Palette.Label, .85f * zf);
            var money = "+" + UiWords.Spaced(total) + UiWords.LD;
            Kit.Text(sum, money, 6 * zf, bh / 2f, Palette.LodeText, Mathf.Min(1.6f * zf, (side - 12 * zf) / Mathf.Max(1f, UiFont.Width(money, 1f))));
            var all = Kit.Button(root, w - side - 4 * z, y, side, bh, "Sell all", () => Send(TradeCommands.Sell), 1.3f * zf);
            all.Interactable = items.Total > 0;
            all.SetOn(items.Total > 0);

            // the chosen one
            int x = side + 4 * z + 3 * gap, mid = w - 2 * x;
            var left = Left(sim, chosen);
            var says = wares.Count == 0 ? "\"Your hold is empty. Come back with something I can weigh.\"" : left <= 0 ? "\"Sold. Press the next one and I will weigh it.\"" : NameOf(chosen) + ", " + Each(sim) + UiWords.LD + " a piece";
            var size = Mathf.Min(zf, mid / Mathf.Max(1f, UiFont.Width(says, 1f)));
            var wide = UiFont.Width(says, size) + 12 * zf;
            Kit.Card(root, Mathf.Floor((w - wide) / 2f), y - 15 * zf, Mathf.Ceil(wide), 13 * zf, 3, FrameStyle.Screen);
            Kit.Text(root, says, w / 2f, y - 15 * zf + (13 * zf - UiFont.Cap * size) / 2f, left > 0 ? Palette.White : Palette.Text, size, .5f);
            if (left <= 0 || hall == null) return;   // without the hall no ware can be chosen
            var ware = chosen;
            int n = Lots.Length + 1, kw = (mid - gap * (n - 1)) / n;
            for (var i = 0; i < n; i++)
            {
                var pieces = i < Lots.Length ? Lots[i] : left;
                SellKey(sim, ware, pieces, i < Lots.Length ? UiWords.Spaced(pieces) : "All", x + i * (kw + gap), y, kw, bh, pieces <= left);
            }
        }

        string Each(Simulation sim) =>
            (Tuning.ResourceValue[Resource.Find(view.Data, chosen).Tier] * (100 + Perks.PercentOf(sim.World, view.Player, Perk.Sell)) / 100f).ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);

        void SellKey(Simulation sim, string ware, int pieces, string label, int x, int y, int kw, int kh, bool can)
        {
            var key = Kit.Button(root, x, y, kw, kh, "", () => Send(TradeCommands.SellOf(ware, pieces)), zf);
            key.name = "Sell " + label;
            key.Interactable = can;
            Kit.Text(key.transform, label, kw / 2f, kh / 2f - 12 * zf, can ? Palette.White : Palette.Dim, 1.3f * zf, .5f);
            var pays = can ? "+" + UiWords.Spaced(Worth(sim, ware, pieces)) + UiWords.LD : "-";
            Kit.Text(key.transform, pays, kw / 2f, kh / 2f + 3 * zf, can ? Palette.LodeText : Palette.Dim, Mathf.Min(.95f * zf, (kw - 6) / Mathf.Max(1f, UiFont.Width(pays, 1f))), .5f);
        }

        /// <summary>Beside the tabs: how full the hold is.</summary>
        void CargoBar(Simulation sim, UiButton lastTab)
        {
            var hold = HoldOf(sim, view.Player);
            var tabRect = (RectTransform)lastTab.transform;
            var x = tabRect.anchoredPosition.x + tabRect.sizeDelta.x + 10 * z;
            var words = "Cargo " + UiWords.Spaced(hold.Items.Total) + " / " + UiWords.Spaced(hold.Capacity);
            var wide = Mathf.CeilToInt(UiFont.Width(words, zf)) + 8 * z;
            Kit.Card(root, x, 0, wide, th, 3, FrameStyle.Screen);
            Kit.Text(root, words, x + 4 * z, (th - UiFont.Cap * zf) / 2f, hold.Capacity > 0 && hold.Items.Total >= hold.Capacity ? Palette.Amber : Palette.White, zf);
        }
    }
}
