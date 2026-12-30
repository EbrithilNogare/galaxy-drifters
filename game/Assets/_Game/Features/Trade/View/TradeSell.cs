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
    /// plate: name, pieces, value; after the ores the spare modules stand as in Buy. A press on a platform chooses it, and the keys at the foot sell 1, 10, 100, 1000 or all of it (a spare module: one), each with its lode;
    /// beside them everything at once. A platform keeps its goods while the screen is open, sold out too, so a second press never sells another ore. With more goods than platforms a key brings the next ones.</summary>
    public sealed partial class TradeScreen
    {
        static readonly int[] Lots = { 1, 10, 100, 1000 };

        /// <summary>What lies on a Sell platform: an ore (<see cref="Mark"/> 0) or a spare module of a mark.</summary>
        readonly struct Ware
        {
            public readonly string Id;
            public readonly int Mark;
            public Ware(string id, int mark) { Id = id; Mark = mark; }
            public bool Is(Ware o) => Id == o.Id && Mark == o.Mark;
        }

        readonly List<Ware> wares = new List<Ware>();   // in the order of the platforms: the ore there was most of first
        Ware chosen;
        int page;
        bool paging;   // the crane is bringing the next goods

        /// <summary>The ore the keys sell (null: a spare module, or nothing).</summary>
        public string Ore => chosen.Mark == 0 ? chosen.Id : null;

        public void Choose(string id) { chosen = new Ware(id, 0); Build(); }

        /// <summary>The platform an ore or a spare module hangs on now (-1: none).</summary>
        public int PlatformOf(string id)
        {
            foreach (var ware in wares) if (ware.Id == id) return PlatformOf(ware);
            return -1;
        }

        int PlatformOf(Ware sought)
        {
            for (var slot = TradeHall.BuySlots; slot < TradeHall.Slots; slot++) if (WareAt(slot, out var ware) && ware.Is(sought)) return slot;
            return -1;
        }

        int Pages => Mathf.Max(1, (wares.Count + TradeHall.SellSlots - 1) / TradeHall.SellSlots);

        bool WareAt(int slot, out Ware ware)
        {
            var i = page * TradeHall.SellSlots + slot - TradeHall.BuySlots;
            var there = slot >= TradeHall.BuySlots && slot < TradeHall.Slots && i < wares.Count;
            ware = there ? wares[i] : default;
            return there;
        }

        static Hold HoldOf(Simulation sim, int player) => sim.World.Find<Hold>() is { } holds && holds.Has(player) ? holds.Get(player) : new Hold { Items = new Stock(new string[0]) };

        int Left(Simulation sim, in Ware ware)
        {
            if (ware.Mark == 0) return ware.Id == null ? 0 : HoldOf(sim, view.Player).Items.Of(ware.Id);
            return sim.World.Spares.Has(view.Player) && sim.World.Spares.Get(view.Player).Free is { } free ? free.Count(ware.Id, ware.Mark) : 0;
        }

        /// <summary>The goods in their order: new ones come after those that hang there already.</summary>
        void Gather(Simulation sim)
        {
            void Add(Ware ware) { foreach (var w in wares) if (w.Is(ware)) return; wares.Add(ware); }
            var items = HoldOf(sim, view.Player).Items;
            var order = new List<int>();
            for (var i = 0; i < items.Count; i++) if (items.AmountAt(i) > 0) order.Add(i);
            order.Sort((a, b) => items.AmountAt(a) != items.AmountAt(b) ? items.AmountAt(b).CompareTo(items.AmountAt(a)) : a.CompareTo(b));
            foreach (var i in order) Add(new Ware(items.IdAt(i), 0));
            if (sim.World.Spares.Has(view.Player) && sim.World.Spares.Get(view.Player).Free is { } free)
                for (var i = 0; i < free.Entries; i++)
                    if (ModuleKind.Find(view.Data, free.At(i).Module).Price > 0) Add(new Ware(free.At(i).Module, free.At(i).Mark));   // one without a price came with a skill: nobody buys it
            if (chosen.Id == null && wares.Count > 0) chosen = wares[0];
            page = Mathf.Clamp(page, 0, Pages - 1);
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
                if (paging) hall.Fetch(slot);
                var still = !hall.Moving(slot);   // on its way up it keeps what it holds until it is out of sight
                if (!WareAt(slot, out var ware)) { hall.Restock(slot, still, () => { hall.Stock(at, null); hall.Plate(at, null, null, default, default); }); continue; }
                var left = Left(sim, ware);
                var picked = ware.Is(chosen);
                var name = NameOf(ware);
                var price = left > 0 ? "+" + UiWords.Spaced(Worth(sim, ware, left)) + UiWords.LD : "Sold";
                var count = left > 0 ? ware.Mark == 0 ? UiWords.Spaced(left) + " pcs" : "x" + left : null;
                hall.Restock(slot, still, () =>
                {
                    if (left <= 0) hall.Stock(at, null);
                    else if (ware.Mark > 0) { var kind = ModuleKind.Find(view.Data, ware.Id); var m = GD.Core.Sim.Mark.Find(view.Data, ware.Mark); var (sw, sh) = m.SizeFor(kind); hall.Stock(at, kind.ModelOf(sw, sh, m.Number), m.Number); }
                    else hall.Heap(at, ware.Id, Palette.Hex(Resource.Find(view.Data, ware.Id).Color), cells.TryGetValue(ware.Id, out var hexagons) ? hexagons : 1);
                    hall.Plate(at, name, price, left > 0 ? PlateInk.Text : PlateInk.Dim, left > 0 ? PlateInk.Text : PlateInk.Dim, left <= 0, picked, count);
                });
            }
            paging = false;
        }

        string NameOf(in Ware ware) => ware.Mark == 0 ? Resource.Find(view.Data, ware.Id).Name : ModuleKind.Find(view.Data, ware.Id).Name + " M" + ware.Mark;

        /// <summary>What <paramref name="pieces"/> of a ware bring now.</summary>
        int Worth(Simulation sim, in Ware ware, int pieces) => ware.Mark == 0
            ? TradeCommands.Pays(Tuning, sim.World, view.Player, Resource.Find(view.Data, ware.Id).Tier, HoldOf(sim, view.Player).Items.Of(ware.Id), pieces)
            : pieces * Tuning.ResellPrice(ModuleKind.Find(view.Data, ware.Id), GD.Core.Sim.Mark.Find(view.Data, ware.Mark));

        /// <summary>The keys' height at the foot of the Sell side, and all the foot takes from the picture.</summary>
        int SellKeys => big ? view.Hud.TapMin : 36;
        float SellFoot => SellKeys + 6 * z + 16 * zf + (big ? 22f : 14f);

        void Sell(Simulation sim)
        {
            if (hall == null) { Kit.Text(root, "The hall is dark. Its room did not load.", w / 2f, h / 2f, Palette.Dim, zf, .5f); }
            var items = HoldOf(sim, view.Player).Items;
            var total = 0;
            for (var i = 0; i < items.Count; i++) if (items.AmountAt(i) > 0) total += Worth(sim, new Ware(items.IdAt(i), 0), items.AmountAt(i));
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
            var says = wares.Count == 0 ? "\"Your hold is empty. Come back with something I can weigh.\"" : left <= 0 ? "\"Sold. Press the next one and I will weigh it.\"" : NameOf(chosen) + ", " + Each(sim) + UiWords.LD + (chosen.Mark == 0 ? " a piece" : " each");
            var size = Mathf.Min(zf, mid / Mathf.Max(1f, UiFont.Width(says, 1f)));
            var wide = UiFont.Width(says, size) + 12 * zf;
            Kit.Card(root, Mathf.Floor((w - wide) / 2f), y - 15 * zf, Mathf.Ceil(wide), 13 * zf, 3, FrameStyle.Screen);
            Kit.Text(root, says, w / 2f, y - 15 * zf + (13 * zf - UiFont.Cap * size) / 2f, left > 0 ? Palette.White : Palette.Text, size, .5f);
            if (left <= 0 || hall == null) return;   // without the hall no ware can be chosen
            var ware = chosen;
            if (ware.Mark > 0) { SellKey(sim, ware, 1, "Sell one", x + mid / 4, y, mid / 2, bh, true); return; }
            int n = Lots.Length + 1, kw = (mid - gap * (n - 1)) / n;
            for (var i = 0; i < n; i++)
            {
                var pieces = i < Lots.Length ? Lots[i] : left;
                SellKey(sim, ware, pieces, i < Lots.Length ? UiWords.Spaced(pieces) : "All", x + i * (kw + gap), y, kw, bh, pieces <= left);
            }
        }

        string Each(Simulation sim) => chosen.Mark > 0 ? UiWords.Spaced(Worth(sim, chosen, 1))
            : (Tuning.ResourceValue[Resource.Find(view.Data, chosen.Id).Tier] * (100 + Perks.PercentOf(sim.World, view.Player, Perk.Sell)) / 100f).ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);

        void SellKey(Simulation sim, Ware ware, int pieces, string label, int x, int y, int kw, int kh, bool can)
        {
            var key = Kit.Button(root, x, y, kw, kh, "", () => Send(ware.Mark == 0 ? TradeCommands.SellOf(ware.Id, pieces) : TradeCommands.ResellOf(ware.Id, ware.Mark)), zf);
            key.name = "Sell " + label;
            key.Interactable = can;
            Kit.Text(key.transform, label, kw / 2f, kh / 2f - 12 * zf, can ? Palette.White : Palette.Dim, 1.3f * zf, .5f);
            var pays = can ? "+" + UiWords.Spaced(Worth(sim, ware, pieces)) + UiWords.LD : "-";
            Kit.Text(key.transform, pays, kw / 2f, kh / 2f + 3 * zf, can ? Palette.LodeText : Palette.Dim, Mathf.Min(.95f * zf, (kw - 6) / Mathf.Max(1f, UiFont.Width(pays, 1f))), .5f);
        }

        /// <summary>Beside the tabs: how full the hold is, and the key to the next goods when there are more than platforms.</summary>
        void CargoBar(Simulation sim, UiButton lastTab)
        {
            var hold = HoldOf(sim, view.Player);
            var tabRect = (RectTransform)lastTab.transform;
            var x = tabRect.anchoredPosition.x + tabRect.sizeDelta.x + 10 * z;
            var words = "Cargo " + UiWords.Spaced(hold.Items.Total) + " / " + UiWords.Spaced(hold.Capacity);
            var wide = Mathf.CeilToInt(UiFont.Width(words, zf)) + 8 * z;
            Kit.Card(root, x, 0, wide, th, 3, FrameStyle.Screen);
            Kit.Text(root, words, x + 4 * z, (th - UiFont.Cap * zf) / 2f, hold.Capacity > 0 && hold.Items.Total >= hold.Capacity ? Palette.Amber : Palette.White, zf);
            if (Pages < 2) return;
            var label = "More " + (page + 1) + "/" + Pages;
            Kit.Button(root, x + wide + 4 * z, 0, Kit.KeyWidth(label, zf), th, label, NextGoods, zf);
        }

        /// <summary>The crane takes the platforms away and brings the next goods.</summary>
        public void NextGoods()
        {
            page = (page + 1) % Pages;
            chosen = wares[page * TradeHall.SellSlots];   // the keys never sell what is out of sight
            paging = true;
            Build();
        }
    }
}
