using System.Collections.Generic;
using GD.Core.Sim;
using GD.Core.View;
using GD.Features.Trade.Sim;
using GD.UI;
using UnityEngine;
using TradeCommands = GD.Features.Trade.Sim.TradeFeature;

namespace GD.Features.Trade.View
{
    /// <summary>The inside of the Trade screen (decision 2026-12-12 "Settings layout": counter offer + sell, buy, cells tabs): the lode top right and three tabs. Sell is the clerk's counter offer, one price
    /// for the whole hold with Sell all, and beside it every resource on its own and the spare modules; Buy is the station's shop; Cells is the fuel cells (when the lab makes them) and the
    /// module parts you hold. Rebuilt whenever the lode, the cargo, the modules owned or the last refusal change, so a press shows at once.</summary>
    sealed class TradeScreen : MonoBehaviour, IScreenRefresh, IScreenPose
    {
        public static readonly string[] TabNames = { "Sell", "Buy", "Cells" };
        static int tab;   // kept for the run

        ViewContext view;
        bool big;
        long shown = -1;
        RectTransform root;
        float zf;
        int z, row, bw;

        public int Tab => tab;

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

        public void Pose(float seconds, string tabName)
        {
            var i = System.Array.IndexOf(TabNames, tabName);
            if (i >= 0) Show(i);
        }

        public void Show(int index) { tab = index; Build(); }

        long Key()
        {
            var sim = view.Driver.Sim;
            var purses = sim?.World.Find<Purse>();
            if (purses == null || !purses.Has(view.Player)) return 0;
            ref var p = ref purses.Get(view.Player);
            var holds = sim.World.Find<Hold>();
            var hold = holds != null && holds.Has(view.Player) ? (long)Hold.Hash(0, holds.Get(view.Player)) : 0;
            return (long)p.Lode * 1000003L ^ hold * 31 ^ (sim.World.Lockers.Has(view.Player) ? (long)Locker.Hash(7, sim.World.Lockers.Get(view.Player)) : 0) ^ p.Version * 7919L ^ (long)p.Refused << 40 ^ (sim.World.Spares.Has(view.Player) ? (long)Spare.Hash(11, sim.World.Spares.Get(view.Player)) : 0) ^ Held(sim);
        }

        /// <summary>What the lab keeps for Trade (Core's cells and module parts) and the player's level, folded into the key, so a press on Buy shows at once.</summary>
        long Held(Simulation sim)
        {
            var cells = sim.World.Find<Cells>();
            var parts = sim.World.Find<ModuleParts>();
            var salvage = sim.World.Find<Salvage>();
            long k = 0;
            if (cells != null && cells.Has(view.Player)) { var c = cells.Get(view.Player); k = c.Count * 31L + c.Max * 7L + c.Queued; }
            if (parts != null && parts.Has(view.Player)) k = k * 131 + parts.Get(view.Player).Count;
            var spent = salvage != null && salvage.Has(view.Player) ? (long)Salvage.Hash(3, salvage.Get(view.Player)) : 0;   // spending salvage on a module changes the rows too
            return ((k * 1009 + Level(sim)) << 20) ^ spent;
        }

        /// <summary>The player's level (Levels writes Core's Rank); 1 when nothing does.</summary>
        int Level(Simulation sim)
        {
            var ranks = sim.World.Find<Rank>();
            return ranks != null && ranks.Has(view.Player) ? System.Math.Max(1, ranks.Get(view.Player).Level) : 1;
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
            z = big ? 2 : 1; zf = big ? 1.6f : 1f; row = big ? view.Hud.TapMin + 8 : 26; bw = big ? 110 : 60;   // a row's key is row - 7 high: on a phone at least the tap height
            int w = (int)root.sizeDelta.x, h = (int)root.sizeDelta.y, th = big ? view.Hud.TapMin : 22, top = th + 8 * z;
            var cellsHere = sim.World.Find<Cells>() is { } cs && cs.Has(view.Player);
            var names = cellsHere ? TabNames : new[] { TabNames[0], TabNames[1] };
            tab = Mathf.Clamp(tab, 0, names.Length - 1);
            Kit.Tabs(root, 0, 0, th, names, tab, Show, zf, 4 * z);
            var money = Spaced(purse.Lode);
            Kit.Text(root, money + " LD", w, (th - UiFont.Cap * 1.4f * zf) / 2f, Palette.LodeText, 1.4f * zf, 1f);
            Kit.Icon(root, "Lode", w - UiFont.Width(money + " LD", 1.4f * zf) - 12 * zf, th / 2f, .7f * zf);
            var body = Kit.Rect("Tab", root, 0, top, w, h - top - (purse.Message != null ? 16 * z : 0));
            if (tab == 0) Sell(sim, body);
            else if (tab == 1) Shop(sim, purse, body);
            else Cells(sim, purse, body);
            if (purse.Message != null) Kit.Text(root, purse.Message, w / 2f, h - 10 * z, Palette.Bad, z, .5f);
        }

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
                    items.Add((stock.IdAt(i), res.Name, stock.AmountAt(i), (int)(stock.AmountAt(i) * Tuning.ResourceValue[res.Tier])));
                }
            }
            var offer = Kit.Card(body, 0, 0, offerW, h, 6, FrameStyle.Glass).rectTransform;
            Kit.Brackets(offer, 0, 0, offerW, h, 10 * z, Palette.A(Palette.Holo, .7f), z);
            float y = 12 * zf, x = 14 * zf;
            Kit.Text(offer, "Trade desk / " + (Dock.At(sim.World, sim.World.Bodies.Get(view.Player).Pos, out var dock) ? dock.Name : "station"), x, y, Palette.Label, .9f * zf); y += 16 * zf;
            var said = items.Count == 0 ? "\"Your hold is empty. Come back with something I can weigh.\"" : "\"I can take all of it. I will say it is worth more than it is. You will say thank you.\"";
            foreach (var line in Wrap(said, offerW - 2 * x, zf)) { Kit.Text(offer, line, x, y, Palette.Text, zf); y += 12 * zf; }
            if (items.Count == 0) { Kit.Text(body, "The hold is empty.", listX, 0, Palette.Dim, zf); Spares(sim, body, listX, Mathf.RoundToInt(22 * zf), listW); return; }   // the spares below the line, never over it
            var total = 0; var what = "";
            foreach (var it in items) { total += it.worth; what += (what.Length > 0 ? ", " : "For ") + it.amount + " " + it.name; }
            var bh = big ? view.Hud.TapMin : 30;
            y = Mathf.Max(y + 6 * zf, (h - bh) / 2f - 30 * zf);   // the offer in the middle of the card, the quote above it, Sell all at the bottom
            foreach (var line in Wrap(what, offerW - 2 * x, .85f * zf)) { Kit.Text(offer, line, x, y, Palette.Dim, .85f * zf); y += 11 * zf; }
            y += 6 * zf;
            Kit.Text(offer, "+" + Spaced(total) + " LD", x, y, Palette.LodeText, 3 * zf, 0, TextLook.Glow);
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
            Kit.Text(body, "Spare modules", x, y, Palette.Label, .9f * zf);
            y += Mathf.RoundToInt(14 * zf);
            for (var i = 0; i < spare.Free.Entries; i++)
            {
                var item = spare.Free.At(i);
                var module = ModuleKind.Find(view.Data, item.Module);
                var pay = (int)(module.Price * Mark.Find(view.Data, item.Mark).Price * Tuning.SellShare);
                var card = Row(body, y, w, module.Name + " M" + item.Mark, Palette.White);
                card.anchoredPosition = new Vector2(x, -y);
                Key(card, w, "Sell", TradeCommands.ResellOf(item.Module, item.Mark));
                var rx = Right(card, w - bw - 12 * zf, "+" + pay, Palette.LodeText);
                Right(card, rx, "x" + item.Count, Palette.Dim);
                y += row;
            }
        }

        // ---- Buy: the station's shop

        /// <summary>The shop's modules that are of use (Core's <see cref="Spare"/> says which go in a free place or improve on a fitted one; without the fitting feature every one is listed).
        /// Every part of a row is placed by its measured width, from the right: key, price, then what you own or what is missing.</summary>
        void Shop(Simulation sim, in Purse purse, RectTransform body)
        {
            int w = (int)body.sizeDelta.x, y = 0;
            var shops = ShopsHere(sim);
            if (shops.Count == 0) { Kit.Text(body, "Nobody here sells anything.", 4, 8, Palette.Dim, zf); return; }
            var locker = sim.World.Lockers.Has(view.Player) ? sim.World.Lockers.Get(view.Player).Items : new ModuleStock();
            var spare = sim.World.Spares.Has(view.Player) ? sim.World.Spares.Get(view.Player) : default;
            var parts = sim.World.Find<ModuleParts>();
            var have = parts != null && parts.Has(view.Player) ? parts.Get(view.Player).Count : -1;   // -1: no lab, no module parts
            var level = Level(sim);
            var listed = 0;
            var scroll = UiScroll.Make(body, 0, 0, w, (int)body.sizeDelta.y);
            foreach (var shop in shops)
            {
                var mark = Mark.Find(view.Data, shop.Mark);
                var markNumber = shop.Mark;
                foreach (var id in shop.Modules)
                {
                    if (spare.Useful != null && spare.Useful.Count(id, markNumber) < 1) continue;
                    var module = ModuleKind.Find(view.Data, id);
                    var price = module.Price * mark.Price;
                    var enough = mark.Parts == 0 || have >= mark.Parts;
                    var reached = level >= mark.Level;
                    var missing = ModuleCosts.Missing(view.Data, sim.World, view.Player, module, markNumber);
                    var can = purse.Lode >= price && enough && reached && missing.Count == 0;
                    var card = Row(scroll.Content, y, w, module.Name + (markNumber > 1 ? " M" + markNumber : ""), can ? Palette.White : Palette.Normal);
                    Key(card, w, "Buy", TradeCommands.BuyOf(id, markNumber), can);
                    var left = Right(card, w - bw - 12 * zf, Spaced(price) + " LD", purse.Lode >= price ? Palette.LodeText : Palette.Bad);
                    if (mark.Parts > 0) left = Right(card, left, "Parts " + mark.Parts, enough ? Palette.Dim : Palette.Bad);
                    if (missing.Count > 0) left = Right(card, left, ModuleCosts.Words(missing), Palette.Bad);   // the ore and salvage it still needs, with how many
                    Right(card, left, reached ? "Own " + locker.Count(id, markNumber) : "Level " + mark.Level, reached ? Palette.Dim : Palette.Bad);
                    y += row; listed++;
                }
            }
            if (listed == 0) Kit.Text(scroll.Content, "Nothing here fits your ship.", 4, 8, Palette.Dim, zf);
            scroll.FitContent();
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
            var left = Right(card, w - bw - 12 * zf, Spaced(price) + " LD", purse.Lode >= price ? Palette.LodeText : Palette.Bad);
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

        /// <summary>The shops of the dock the ship is over (the Trade key is only shown there): one for each mark the station sells.</summary>
        List<Shop> ShopsHere(Simulation sim) =>
            Dock.At(sim.World, sim.World.Bodies.Get(view.Player).Pos, out var dock) ? TradeCommands.ShopsAt(view.Data, dock.Name) : new List<Shop>();

        /// <summary>Thousands apart by a space.</summary>
        static string Spaced(long n)
        {
            var s = n.ToString(System.Globalization.CultureInfo.InvariantCulture);
            for (var i = s.Length - 3; i > 0 && s[0] != '-'; i -= 3) s = s.Insert(i, " ");
            return s;
        }

        static List<string> Wrap(string text, float width, float size)
        {
            var lines = new List<string>();
            var line = "";
            foreach (var word in text.Split(' '))
            {
                var next = line.Length == 0 ? word : line + " " + word;
                if (line.Length > 0 && UiFont.Width(next, size) > width) { lines.Add(line); line = word; }
                else line = next;
            }
            if (line.Length > 0) lines.Add(line);
            return lines;
        }
    }
}
