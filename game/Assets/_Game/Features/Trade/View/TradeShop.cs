using System.Collections.Generic;
using GD.Core.Sim;
using GD.Features.Trade.Sim;
using GD.UI;
using UnityEngine;
using UnityEngine.UI;
using TradeCommands = GD.Features.Trade.Sim.TradeFeature;

namespace GD.Features.Trade.View
{
    /// <summary>The Buy tab of the Trade screen: the hall itself. The station's shop of the mark chosen (data/shops.json, one list per mark, eight modules for eight pedestals) stands on the pedestals as the modules' real models,
    /// each plate with its name, mark and price (the price red when the lode is short, the name dim when it cannot be bought or is of no use on the ship now); a mark key for each list the station sells. A press on a module, its pedestal or its plate opens
    /// a pop-up: name, what it does, size, price, what is owned or missing, Buy (the same command the old Buy row sent; the Sim refuses and the refusal shows under the screen) and Close; a press beside it closes it.</summary>
    public sealed partial class TradeScreen
    {
        int mark, picked = -1;
        Shop stocked;
        RectTransform popup;
        UiButton popupBuy;

        /// <summary>The mark on the pedestals (0 before the screen is drawn at a station), the pedestal whose pop-up is open (-1: none).</summary>
        public int ShownMark => mark;
        public int Picked => picked;
        /// <summary>The pop-up's rect in the screen's units (x, y from the top left), or a zero rect; its Buy key (null without a pop-up). The tests read them.</summary>
        public Rect PopupRect => popup ? new Rect(popup.anchoredPosition.x, -popup.anchoredPosition.y, popup.sizeDelta.x, popup.sizeDelta.y) : Rect.zero;
        public UiButton PopupBuy => popup ? popupBuy : null;

        /// <summary>The module on a pedestal now (null: an empty pedestal or no shop).</summary>
        public string ModuleAt(int slot) => stocked != null && slot >= 0 && slot < stocked.Modules.Length && slot < TradeHall.Slots ? stocked.Modules[slot] : null;

        /// <summary>Opens the pop-up of a pedestal with a module on it (-1 or an empty pedestal: closes it).</summary>
        public void Pick(int slot)
        {
            picked = ModuleAt(slot) != null ? slot : -1;
            Build();
        }

        /// <summary>Puts the list of another mark on the pedestals (a mark this station does not sell changes nothing); closes the pop-up.</summary>
        public void ChooseMark(int number)
        {
            var sim = view.Driver.Sim;
            if (sim == null || !ShopsHere(sim).Exists(s => s.Mark == number)) return;
            mark = number; picked = -1;
            Build();
        }

        /// <summary>Which pedestal a press at (x, y) of the hall's picture (0..1 from the top left) opens (-1: none); every target is at least <see cref="TapMinUnits"/> high and wide.</summary>
        public int HitAt(float x, float y) => hall == null ? -1 : hall.Hit(x, y, TapMinUnits / Mathf.Max(1f, w), TapMinUnits / Mathf.Max(1f, h), s => ModuleAt(s) != null);

        /// <summary>The area a press opens pedestal <paramref name="slot"/> in, in the screen's units (x, y from the top left), or a zero rect.</summary>
        public Rect SlotRect(int slot)
        {
            if (hall == null || ModuleAt(slot) == null) return Rect.zero;
            var r = TradeHall.Grown(hall.Box(slot), TapMinUnits / Mathf.Max(1f, w), TapMinUnits / Mathf.Max(1f, h));
            return new Rect(r.x * w, r.y * h, r.width * w, r.height * h);
        }

        float TapMinUnits => big ? view.Hud.TapMin : 24f;

        /// <summary>The model, plate and words of every pedestal for the mark chosen (the room shows the shop behind every tab).</summary>
        void StockHall(Simulation sim, in Purse purse, List<Shop> shops)
        {
            stocked = null;
            if (shops.Count > 0)
            {
                if (!shops.Exists(s => s.Mark == mark)) mark = DefaultMark(sim, shops);
                stocked = shops.Find(s => s.Mark == mark);
            }
            if (hall == null) return;
            for (var slot = 0; slot < TradeHall.Slots; slot++)
            {
                var id = ModuleAt(slot);
                if (id == null) { hall.Stock(slot, null); hall.Plate(slot, null, null, default, default); continue; }
                var module = ModuleKind.Find(view.Data, id);
                var m = GD.Core.Sim.Mark.Find(view.Data, mark);
                var (sw, sh) = m.SizeFor(module);
                hall.Stock(slot, module.ModelOf(sw, sh, m.Number));
                var terms = ModuleCosts.Terms(view.Data, sim.World, view.Player, module, m.Number);
                var can = terms.Refusal(purse.Lode) == null && Useful(sim, id, m.Number);
                hall.Plate(slot, module.Name + " M" + m.Number, UiWords.Spaced(terms.Price) + " LD", slot == picked ? Palette.ChosenText : can ? Palette.White : Palette.Dim,
                    purse.Lode >= terms.Price ? Palette.LodeText : Palette.Bad);
            }
        }

        /// <summary>Whether a module at a mark goes in a free place or improves on a fitted one (Core's <see cref="Spare"/>; without the fitting feature every one is of use). One of no use is still sold, its name dim.</summary>
        bool Useful(Simulation sim, string id, int number)
        {
            var spare = sim.World.Spares.Has(view.Player) ? sim.World.Spares.Get(view.Player) : default;
            return spare.Useful == null || spare.Useful.Count(id, number) >= 1;
        }

        /// <summary>The highest mark the pilot's level reaches among the station's lists (the lowest list when none is reached).</summary>
        int DefaultMark(Simulation sim, List<Shop> shops)
        {
            var level = Rank.LevelOf(sim.World, view.Player);
            int best = -1, lowest = int.MaxValue;
            foreach (var s in shops)
            {
                lowest = Mathf.Min(lowest, s.Mark);
                var m = GD.Core.Sim.Mark.Find(view.Data, s.Mark);
                if (m != null && m.Level <= level) best = Mathf.Max(best, s.Mark);
            }
            return best > 0 ? best : lowest;
        }

        /// <summary>One key a mark when the station sells more than one list, right of the tabs; the chosen one lit.</summary>
        void MarkKeys(List<Shop> shops, float x)
        {
            if (shops.Count < 2) return;
            foreach (var s in shops)
            {
                var number = s.Mark;
                var label = "M" + number;
                var kw = Kit.KeyWidth(label, zf, th);
                var key = Kit.Button(root, x, 0, kw, th, label, () => ChooseMark(number), zf);
                key.SetOn(number == mark);
                x += kw + 4 * z;
            }
        }

        /// <summary>The Buy tab: what is said when nothing is sold here, and the pop-up of the pedestal picked.</summary>
        void Shop(Simulation sim, in Purse purse, List<Shop> shops, int message)
        {
            popup = null; popupBuy = null;
            if (shops.Count == 0) { Kit.Text(root, "Nobody here sells anything.", w / 2f, top + 8 * z, Palette.Dim, zf, .5f); return; }
            if (hall == null) { Kit.Text(root, "The hall is dark. Its room did not load.", w / 2f, h / 2f, Palette.Dim, zf, .5f); return; }
            if (picked >= 0 && ModuleAt(picked) != null) Popup(sim, purse, picked, message);
            else picked = -1;
        }

        void Popup(Simulation sim, in Purse purse, int slot, int message)
        {
            var id = ModuleAt(slot);
            var module = ModuleKind.Find(view.Data, id);
            var m = GD.Core.Sim.Mark.Find(view.Data, mark);
            var terms = ModuleCosts.Terms(view.Data, sim.World, view.Player, module, m.Number);
            var can = terms.Refusal(purse.Lode) == null;
            var locker = sim.World.Lockers.Has(view.Player) ? sim.World.Lockers.Get(view.Player).Items : new ModuleStock();
            float pad = 10 * zf, line = 12 * zf;
            var pw = Mathf.RoundToInt(Mathf.Min(w * (big ? .5f : .42f), big ? 420 : 240));
            var tw = pw - 2 * pad;
            var title = UiWords.Wrap(module.Name + " M" + m.Number, tw, 1.4f * zf);
            var (sw, sh) = m.SizeFor(module);
            var size = "Size " + sw + "x" + sh + ", " + (module.Kind == SlotKind.Inner ? "grid" : module.Kind == SlotKind.Engine ? "engine slot" : "laser slot");
            var note = UiWords.Wrap(module.Note ?? "", tw, zf);
            var facts = new List<(string text, Color32 colour)>();
            facts.Add(terms.Reached ? ("Own " + locker.Count(id, m.Number), Palette.Dim) : ("Needs level " + m.Level, Palette.Bad));
            if (!Useful(sim, id, m.Number)) facts.Add(("No use on your ship now", Palette.Dim));
            if (m.Parts > 0) facts.Add(("Parts " + m.Parts + " from the lab", terms.Enough ? Palette.Dim : Palette.Bad));
            if (terms.Missing.Count > 0) foreach (var l in UiWords.Wrap(ModuleCosts.Words(terms.Missing), tw, .9f * zf)) facts.Add((l, Palette.Bad));
            var bh = big ? view.Hud.TapMin : 22;
            var ph = Mathf.Ceil(pad + title.Count * 14 * zf + 11 * zf + 8 * zf + note.Count * line + 6 * zf + facts.Count * line + 6 * zf + UiFont.Cap * 2f * zf + 10 * zf + bh + pad);
            var room = h - top - message - 8 * z;
            ph = Mathf.Min(ph, room);
            var at = hall.Box(slot).center.x;
            var x = at < .5f ? w - pw - 8 * z : 8 * z;   // beside the pedestal, never over it
            var y = top + Mathf.Max(0f, (room - ph) / 2f);
            var shade = Kit.Rect("Shade", root, 0, top, w, h - top);   // a press beside the pop-up closes it; the tabs and mark keys stay free
            Kit.Dim(shade, .45f).gameObject.AddComponent<Button>().onClick.AddListener(() => Pick(-1));
            var card = Kit.Card(root, x, y, pw, ph, 6, FrameStyle.Screen);
            card.raycastTarget = true;
            popup = card.rectTransform;
            Kit.Brackets(popup, 0, 0, pw, (int)ph, 10 * z, Palette.A(Palette.Holo, .7f), z);
            float ty = pad;
            foreach (var l in title) { Kit.Text(popup, l, pad, ty, Palette.Text, 1.4f * zf); ty += 14 * zf; }
            Kit.Text(popup, size, pad, ty, Palette.Label, .9f * zf); ty += 11 * zf + 8 * zf;
            foreach (var l in note) { Kit.Text(popup, l, pad, ty, Palette.Normal, zf); ty += line; }
            ty += 6 * zf;
            foreach (var (text, colour) in facts) { Kit.Text(popup, text, pad, ty, colour, .9f * zf); ty += line; }
            ty += 6 * zf;
            Kit.Text(popup, UiWords.Spaced(terms.Price) + " LD", pad, ty, purse.Lode >= terms.Price ? Palette.LodeText : Palette.Bad, 2f * zf, 0, TextLook.Glow);
            var kw = Mathf.RoundToInt((tw - 8 * zf) / 2f);
            popupBuy = Kit.Button(popup, pad, ph - pad - bh, kw, bh, "Buy", () => Send(TradeCommands.BuyOf(id, m.Number)), 1.2f * zf);
            popupBuy.Interactable = can;
            popupBuy.SetOn(can);
            Kit.Button(popup, pw - pad - kw, ph - pad - bh, kw, bh, "Close", () => Pick(-1), 1.2f * zf);
        }
    }
}
