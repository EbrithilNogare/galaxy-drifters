using System.Collections.Generic;
using GD.Core.Sim;
using GD.Features.Trade.Sim;
using GD.UI;
using UnityEngine;
using UnityEngine.UI;
using TradeCommands = GD.Features.Trade.Sim.TradeFeature;

namespace GD.Features.Trade.View
{
    /// <summary>The Buy tab of the Trade screen: the hall itself. The station's shop (data/shops.json: seven or eight different modules, each at the mark the station sells it) stands on the crane's platforms as the modules' real models,
    /// each freight plate with its name, mark and price (the price red when the lode is short, the name dim when it cannot be bought or is of no use on the ship now; a mark above the pilot's level is dim with "LEVEL n" in the price's place). A press on a module,
    /// its platform or its plate opens a pop-up: name, what it does, size, price, what is owned or missing, Buy (the same command the old Buy row sent; the Sim refuses and the refusal shows under the screen) and Close; a press beside it closes it. A bought module's platform goes up with it and comes back as the shop has it.</summary>
    public sealed partial class TradeScreen
    {
        int picked = -1;
        (int slot, string module, int mark, int had, int until) buying = (-1, null, 0, 0, 0);   // what Buy was pressed for: its platform goes up once the locker has one more
        Shop stocked;
        RectTransform popup;
        UiButton popupBuy;
        UiScroll popupText;

        /// <summary>The platform whose pop-up is open (-1: none).</summary>
        public int Picked => picked;
        /// <summary>The pop-up's rect in the screen's units (x, y from the top left), or a zero rect; its Buy key (null without a pop-up). The tests read them.</summary>
        public Rect PopupRect => popup ? new Rect(popup.anchoredPosition.x, -popup.anchoredPosition.y, popup.sizeDelta.x, popup.sizeDelta.y) : Rect.zero;
        public UiButton PopupBuy => popup ? popupBuy : null;
        /// <summary>The part of the pop-up that scrolls when its words are more than the screen holds (null: they all fit).</summary>
        public UiScroll PopupText => popup ? popupText : null;

        /// <summary>The shop whose goods hang in the hall (null: none). A test or a picture may empty one of its places.</summary>
        public Shop Sells => stocked;
        /// <summary>The module on a platform now (null: no shop) and the mark it stands at (0: none).</summary>
        public string ModuleAt(int slot) => stocked != null && slot >= 0 && slot < stocked.Items.Length && slot < TradeHall.BuySlots ? stocked.Items[slot].Module : null;
        public int MarkAt(int slot) => ModuleAt(slot) != null ? stocked.Items[slot].Mark : 0;

        /// <summary>Opens the pop-up of a platform with a module on it (-1 or an empty platform: closes it).</summary>
        public void Pick(int slot)
        {
            picked = ModuleAt(slot) != null ? slot : -1;
            Build();
        }

        /// <summary>Which platform a press at (x, y) of the hall's picture (0..1 from the top left) opens (-1: none); every target is at least <see cref="TapMinUnits"/> high and wide.</summary>
        public int HitAt(float x, float y) => hall == null ? -1 : hall.Hit(x, y, TapMinUnits / Mathf.Max(1f, w), TapMinUnits / Mathf.Max(1f, h), Stands);

        /// <summary>Whether something to press hangs on a platform of the open side.</summary>
        bool Stands(int slot) => tab == 1 ? ModuleAt(slot) != null : WareAt(slot, out _);

        /// <summary>The area a press opens platform <paramref name="slot"/> in, in the screen's units (x, y from the top left), or a zero rect.</summary>
        public Rect SlotRect(int slot)
        {
            if (hall == null || !Stands(slot)) return Rect.zero;
            var r = TradeHall.Grown(hall.Box(slot), TapMinUnits / Mathf.Max(1f, w), TapMinUnits / Mathf.Max(1f, h));
            return new Rect(r.x * w, r.y * h, r.width * w, r.height * h);
        }

        /// <summary>Where the plate of platform <paramref name="slot"/> hangs, in the screen's units (x, y from the top left), or a zero rect.</summary>
        public Rect CardRect(int slot)
        {
            var r = hall == null ? Rect.zero : hall.CardBox(slot);
            return new Rect(r.x * w, r.y * h, r.width * w, r.height * h);
        }

        float TapMinUnits => big ? view.Hud.TapMin : 24f;

        /// <summary>The room over and under the platforms, in the GUI's units: over them the planet's edge and the crane's hooks, under them what a plate is longer than the model's.</summary>
        const float DeskHead = 34f, DeskFoot = 16f, PhoneHead = 12f, PhoneFoot = 38f;

        /// <summary>The model, plate and words of every platform (the room shows the shop behind every tab).</summary>
        void StockHall(Simulation sim, in Purse purse, Shop shop)
        {
            stocked = shop;
            if (hall == null) return;
            Bought(sim);
            for (var slot = 0; slot < TradeHall.BuySlots; slot++)
            {
                var id = ModuleAt(slot);
                var at = slot;
                if (id == null) { hall.Restock(slot, hall.Has(slot, null, 0), () => { hall.Stock(at, null); hall.Plate(at, null, null, default, default); }); continue; }
                var module = ModuleKind.Find(view.Data, id);
                var m = GD.Core.Sim.Mark.Find(view.Data, MarkAt(slot));
                var (sw, sh) = m.SizeFor(module);
                var model = module.ModelOf(sw, sh, m.Number);
                var terms = ModuleCosts.Terms(view.Data, sim.World, view.Player, module, m.Number);
                var open = terms.Reached && terms.Known;
                var useful = open && Useful(sim, id, m.Number);
                var can = useful && terms.Refusal(purse.Lode) == null;
                var price = !terms.Reached ? "LEVEL " + m.Level : !terms.Known ? "LOCKED" : UiWords.Spaced(terms.Price) + UiWords.LD;
                var priceInk = !open ? PlateInk.Dim : purse.Lode >= terms.Price ? PlateInk.Text : PlateInk.Bad;
                var lamps = module.Level(m.Number);
                hall.Restock(slot, hall.Has(slot, model, lamps), () => { hall.Stock(at, model, lamps); hall.Plate(at, module.NameAt(m.Number), price, can || at == picked ? PlateInk.Text : PlateInk.Dim, priceInk, !useful, at == picked); });
            }
        }

        int Owned(Simulation sim, string id, int mark) => sim.World.Lockers.Has(view.Player) && sim.World.Lockers.Get(view.Player).Items is { } items ? items.Count(id, mark) : 0;

        /// <summary>Buy was pressed: remembers it and sends the command.</summary>
        void Buy(Simulation sim, int slot, string id, int mark)
        {
            buying = (slot, id, mark, Owned(sim, id, mark), sim.Tick + 2 * Simulation.TickRate);
            Send(TradeCommands.BuyOf(id, mark));
        }

        /// <summary>The Sim sold it: the crane takes its platform away for the next one.</summary>
        void Bought(Simulation sim)
        {
            if (buying.slot < 0) return;
            if (Owned(sim, buying.module, buying.mark) > buying.had && sim.Tick <= buying.until) hall.Fetch(buying.slot);
            else if (sim.Tick <= buying.until) return;
            buying.slot = -1;
        }

        /// <summary>Whether a module at a mark goes in a free place or improves on a fitted one (Core's <see cref="Spare"/>; without the fitting feature every one is of use). One of no use is still sold, its name dim.</summary>
        bool Useful(Simulation sim, string id, int number)
        {
            var spare = sim.World.Spares.Has(view.Player) ? sim.World.Spares.Get(view.Player) : default;
            return spare.Useful == null || spare.Useful.Count(id, number) >= 1;
        }

        /// <summary>The Buy tab: what is said when nothing is sold here, and the pop-up of the platform picked.</summary>
        void Shop(Simulation sim, in Purse purse, Shop shop, int message)
        {
            popup = null; popupBuy = null; popupText = null;
            if (shop == null) { Kit.Text(root, "Nobody here sells anything.", w / 2f, top + 8 * z, Palette.Dim, zf, .5f); return; }
            if (hall == null) { Kit.Text(root, "The hall is dark. Its room did not load.", w / 2f, h / 2f, Palette.Dim, zf, .5f); return; }
            if (picked >= 0 && ModuleAt(picked) != null) Popup(sim, purse, picked, message);
            else picked = -1;
        }

        /// <summary>The shape of a module that is no rectangle, in a word: its longer side holds all its cells ("a row"), three of them with the fourth beside the middle ("a T") or an end ("an L"), or two and two ("a Z"); of five cells, a middle with one on each side ("a plus"), a row with two more behind its middle ("a long T"), a row with one at each end ("a U") or a block with one more ("a P").</summary>
        public static string ShapeOf(ModuleKind m)
        {
            if (m.BoxW == 1 || m.BoxH == 1) return "a row";
            if (m.Cells.Count == 5)
            {
                bool Has(int x, int y) { foreach (var c in m.Cells) if (c.Item1 == x && c.Item2 == y) return true; return false; }
                if (m.BoxW == m.BoxH) return Has(0, 0) && Has(1, 1) && Has(2, 2) ? "a stair" : Has(0, 0) && Has(0, 2) && Has(2, 2) ? "a corner" : Has(0, 1) && Has(2, 1) && Has(1, 0) && Has(1, 2) ? "a plus" : "a long T";
                return m.BoxW > m.BoxH ? (Has(1, 0) && Has(1, 1) ? "a P" : "a U") : Has(0, 1) && Has(1, 1) ? "a P" : "a U";
            }
            if (m.BoxW == m.BoxH) return "an L";
            int longest = 0, alone = -1;
            for (int line = 0; line < 2; line++)
            {
                int n = 0, last = -1;
                foreach (var (x, y) in m.Cells) if ((m.BoxW > m.BoxH ? y : x) == line) { n++; last = m.BoxW > m.BoxH ? x : y; }
                longest = System.Math.Max(longest, n);
                if (n == 1) alone = last;
            }
            return longest == 2 ? "a Z" : alone == 1 ? "a T" : "an L";
        }

        void Popup(Simulation sim, in Purse purse, int slot, int message)
        {
            var id = ModuleAt(slot);
            var module = ModuleKind.Find(view.Data, id);
            var m = GD.Core.Sim.Mark.Find(view.Data, MarkAt(slot));
            var terms = ModuleCosts.Terms(view.Data, sim.World, view.Player, module, m.Number);
            var can = terms.Refusal(purse.Lode) == null;
            var locker = sim.World.Lockers.Has(view.Player) ? sim.World.Lockers.Get(view.Player).Items : new ModuleStock();
            float pad = 10 * zf, line = 12 * zf;
            var (sw, sh) = m.SizeFor(module);
            var size = (module.Cells != null ? "Size " + module.Cells.Count + " cells in " + ShapeOf(module) + ", " : "Size " + sw + "x" + sh + ", ") + (module.Kind == SlotKind.Inner ? "grid" : module.Kind == SlotKind.Engine ? "engine slot" : "laser slot");
            var bh = big ? view.Hud.TapMin : 22;
            var high = h - top - message - 8 * z;   // the most the card can be
            var foot = Mathf.Ceil(6 * zf + UiFont.Cap * 2f * zf + 10 * zf + bh + pad);   // the price and the keys: always whole
            // the words, wrapped to the card's width; a card too high for the screen is made wider first, and what is still too long scrolls above the price and the keys
            int pw = Mathf.RoundToInt(Mathf.Min(w * (big ? .5f : .42f), big ? 420 : 240));
            float tw = 0, textH = 0;
            List<string> title = null, note = null;
            List<(string text, Color32 colour)> facts = null;
            void Wrap()
            {
                tw = pw - 2 * pad;
                title = UiWords.Wrap(module.NameAt(m.Number), tw, 1.4f * zf);
                note = UiWords.Wrap(module.Note ?? "", tw, zf);
                facts = new List<(string, Color32)>();
                facts.Add(terms.Reached ? ("Own " + locker.Count(id, m.Number), Palette.Dim) : ("Needs level " + m.Level, Palette.Bad));
                if (!terms.Known) foreach (var l in UiWords.Wrap(ModuleCosts.BuyTerms.NoTech, tw, .9f * zf)) facts.Add((l, Palette.Bad));
                if (!Useful(sim, id, m.Number)) facts.Add(("No use on your ship now", Palette.Dim));
                if (m.Parts > 0) facts.Add(("Parts " + m.Parts + " from the lab", terms.Enough ? Palette.Dim : Palette.Bad));
                if (terms.Missing.Count > 0) foreach (var l in UiWords.Wrap(ModuleCosts.Words(terms.Missing), tw, .9f * zf)) facts.Add((l, Palette.Bad));
                textH = title.Count * 14 * zf + 11 * zf + 8 * zf + note.Count * line + 6 * zf + facts.Count * line;
            }
            Wrap();
            if (pad + textH + foot > high) { pw = Mathf.RoundToInt(Mathf.Max(pw, w * .62f)); Wrap(); }
            var ph = Mathf.Min(Mathf.Ceil(pad + textH + foot), high);
            var at = hall.Box(slot).center.x;
            var x = at < .5f ? w - pw - 8 * z : 8 * z;   // beside the platform, never over it
            var y = top + Mathf.Max(0f, (high - ph) / 2f);
            var shade = Kit.Rect("Shade", root, 0, top, w, h - top);   // a press beside the pop-up closes it; the tabs stay free
            Kit.Dim(shade, .45f).gameObject.AddComponent<Button>().onClick.AddListener(() => Pick(-1));
            var card = Kit.Card(root, x, y, pw, ph, 5, FrameStyle.Screen);
            card.raycastTarget = true;
            popup = card.rectTransform;
            Kit.CardBrackets(popup, pw, ph, 10 * z, Palette.A(Palette.Holo, .7f), z);
            var body = popup;
            float left = pad, ty = pad;
            popupText = null;
            if (pad + textH + foot > ph)
            {
                popupText = UiScroll.Make(popup, (int)pad, (int)pad, (int)tw, Mathf.FloorToInt(ph - pad - foot));
                popupText.SetContentHeight(Mathf.CeilToInt(textH));
                body = popupText.Content; left = 0; ty = 0;
                Kit.Rect("More", popup, pad, ph - foot, tw, z).gameObject.AddComponent<Image>().color = Palette.A(Palette.Holo, .6f);   // the words go on under this line
            }
            void About()
            {
                Kit.Text(body, size, left, ty, Palette.Label, .9f * zf); ty += 11 * zf + 8 * zf;
                foreach (var l in note) { Kit.Text(body, l, left, ty, Palette.Normal, zf); ty += line; }
            }
            void Facts() { foreach (var (text, colour) in facts) { Kit.Text(body, text, left, ty, colour, .9f * zf); ty += line; } }
            foreach (var l in title) { Kit.Text(body, l, left, ty, Palette.Text, 1.4f * zf); ty += 14 * zf; }
            if (popupText) { Facts(); ty += 6 * zf; About(); }   // in a card that scrolls, why it cannot be bought comes first
            else { About(); ty += 6 * zf; Facts(); }
            Kit.Text(popup, UiWords.Spaced(terms.Price) + UiWords.LD, pad, ph - foot + 6 * zf, purse.Lode >= terms.Price ? Palette.LodeText : Palette.Bad, 2f * zf, 0, TextLook.Glow);
            var kw = Mathf.RoundToInt((tw - 8 * zf) / 2f);
            popupBuy = Kit.Button(popup, pad, ph - pad - bh, kw, bh, "Buy", () => Buy(sim, slot, id, m.Number), 1.2f * zf);
            popupBuy.Interactable = can;
            popupBuy.SetOn(can);
            Kit.Button(popup, pw - pad - kw, ph - pad - bh, kw, bh, "Close", () => Pick(-1), 1.2f * zf);
        }
    }
}
