using System.Collections.Generic;
using GD.Core.Sim;
using GD.Core.View;
using GD.Features.Trade.Sim;
using GD.UI;
using UnityEngine;
using TradeCommands = GD.Features.Trade.Sim.TradeFeature;

namespace GD.Features.Trade.View
{
    /// <summary>The Sell tab (the user's idea, card trade-redo): the hold as the honeycomb of the cargo window; a press on an ore puts it on the desk at the right: what it is, how much there is, what a piece brings, and keys
    /// that sell 1, 10, 100, 1000 or all of it, each with its lode. Below it the spare modules, at the bottom everything at once.</summary>
    public sealed partial class TradeScreen
    {
        static readonly int[] Lots = { 1, 10, 100, 1000 };
        string ore;   // on the desk; none when the screen opens: the ore there is most of
        float listAt;   // how far the spare modules are scrolled: the screen is built anew with every sale

        /// <summary>The ore on the desk; one that is sold out stays named, so that a second tap on All never sells another ore.</summary>
        public string Ore => ore;

        public void Choose(string id) { ore = id; Build(); }

        void Sell(Simulation sim, RectTransform body)
        {
            int w = (int)body.sizeDelta.x, h = (int)body.sizeDelta.y, pad = Mathf.RoundToInt(10 * zf), head = Mathf.RoundToInt(26 * zf), bh = big ? view.Hud.TapMin : 30;
            var holds = sim.World.Find<Hold>();
            var has = holds != null && holds.Has(view.Player);
            var hold = has ? holds.Get(view.Player) : new Hold { Items = new Stock(new string[0]) };
            var items = hold.Items;
            int most = -1, at = -1, total = 0;
            for (var i = 0; i < items.Count; i++)
            {
                var n = items.AmountAt(i);
                if (n <= 0) continue;
                total += Pays(sim, items, i, n);
                if (most < 0 || n > items.AmountAt(most)) most = i;
                if (items.IdAt(i) == ore) at = i;
            }
            if (ore == null && most >= 0) { at = most; ore = items.IdAt(at); }

            // the hold, as big as the left side allows
            int leftW = Mathf.RoundToInt(w * .48f), cell = Mathf.FloorToInt((h - head - 2 * pad) / 7f);
            while (cell > 8 && HoldGrid.Size(cell).x > leftW - 2 * pad) cell--;
            var size = HoldGrid.Size(cell);
            leftW = Mathf.Min(leftW, Mathf.CeilToInt(size.x) + 4 * pad);
            var left = Kit.Card(body, 0, 0, leftW, h, 5, FrameStyle.Glass).rectTransform;
            Kit.Icon(left, "Cargo", pad + 8 * zf, pad + 6 * zf, .7f * zf);
            Kit.Text(left, "Cargo", pad + 20 * zf, pad + 2 * zf, Palette.Ink, 1.2f * zf);
            Kit.Text(left, UiWords.Spaced(items.Total) + " / " + UiWords.Spaced(hold.Capacity), leftW - pad, pad + 2 * zf, has && items.Total >= hold.Capacity ? Palette.Amber : Palette.White, 1.2f * zf, 1f);
            HoldGrid.Draw(left, view.Data, hold, (leftW - size.x) / 2f, head + pad + (h - head - 2 * pad - size.y) / 2f, cell, at < 0 ? null : ore, Choose, .55f, true);   // brighter than in the cargo window: the next ore is picked here

            // the desk
            int x = leftW + 12 * z, rw = w - x, y = 0;
            y = at < 0 ? Said(body, x, rw, most < 0 ? "\"Your hold is empty. Come back with something I can weigh.\"" : "\"Sold. Press the next ore in your cargo and I will weigh it.\"") : Desk(sim, body, items, at, x, rw, pad, bh);
            var bottom = h - bh - 6 * z;
            var list = UiScroll.Make(body, x, y + 8 * z, rw, bottom - y - 14 * z);
            var tall = Spares(sim, list.Content, 0, 0, rw);
            list.SetContentHeight(tall);
            var content = list.Content;
            listAt = Mathf.Clamp(listAt, 0f, Mathf.Max(0f, tall - (bottom - y - 14 * z)));
            content.anchoredPosition = new Vector2(0f, listAt);
            list.GetComponent<UnityEngine.UI.ScrollRect>().onValueChanged.AddListener(_ => { if (content) listAt = content.anchoredPosition.y; });

            // everything at once
            var keyW = Mathf.RoundToInt(rw * .5f);
            Kit.Text(body, "For everything", x, h - bh, Palette.Label, .85f * zf);
            Kit.Text(body, "+" + UiWords.Spaced(total) + UiWords.LD, x, h - bh + 12 * zf, Palette.LodeText, 1.9f * zf);
            var all = Kit.Button(body, x + rw - keyW, h - bh, keyW, bh, "Sell all", () => Send(TradeCommands.Sell), 1.3f * zf);
            all.Interactable = most >= 0;
            all.SetOn(most >= 0);
        }

        int Pays(Simulation sim, Stock items, int i, int pieces) =>
            TradeCommands.Pays(Tuning, sim.World, view.Player, Resource.Find(view.Data, items.IdAt(i)).Tier, items.AmountAt(i), pieces);

        /// <summary>The clerk's words where the desk would be.</summary>
        int Said(RectTransform body, int x, int w, string words)
        {
            float y = 0;
            foreach (var line in UiWords.Wrap(words, w, zf)) { Kit.Text(body, line, x, y, Palette.Text, zf); y += 12 * zf; }
            return Mathf.RoundToInt(y + 6 * zf);
        }

        /// <summary>The ore on the desk and its keys. Returns the desk's height.</summary>
        int Desk(Simulation sim, RectTransform body, Stock items, int at, int x, int w, int pad, int keyH)
        {
            var res = Resource.Find(view.Data, items.IdAt(at));
            int held = items.AmountAt(at), mark = Mathf.RoundToInt(20 * zf), keysY = pad + Mathf.RoundToInt(36 * zf), h = keysY + keyH + Mathf.RoundToInt(16 * zf) + pad;
            var desk = Kit.Card(body, x, 0, w, h, 5, FrameStyle.Glass).rectTransform;
            Kit.CardBrackets(desk, w, h, 10 * z, Palette.A(Palette.Holo, .7f), z);
            Kit.Hex(desk, pad, pad, Frames.HexWidth(mark), mark, Palette.Hex(res.Color));
            var tx = pad + mark + 6 * zf;
            Kit.Text(desk, res.Name, tx, pad, Palette.White, 1.6f * zf);
            Kit.Text(desk, UiWords.Spaced(held) + " pcs", w - pad, pad, Palette.White, 1.6f * zf, 1f);
            var each = Tuning.ResourceValue[res.Tier] * (100 + Perks.PercentOf(sim.World, view.Player, Perk.Sell)) / 100f;
            Kit.Text(desk, each.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture) + UiWords.LD + " a piece", tx, pad + 18 * zf, Palette.LodeText, zf);
            int gap = 4 * z, n = Lots.Length + 1, kw = (w - 2 * pad - gap * (n - 1)) / n;
            for (var i = 0; i < n; i++)
            {
                var pieces = i < Lots.Length ? Lots[i] : held;
                var can = pieces <= held;
                var kx = pad + i * (kw + gap);
                var key = Kit.Button(desk, kx, keysY, kw, keyH, i < Lots.Length ? UiWords.Spaced(pieces) : "All", () => Send(TradeCommands.SellOf(res.Id, pieces)), 1.2f * zf);
                key.Interactable = can;
                Kit.Text(desk, can ? "+" + UiWords.Spaced(Pays(sim, items, at, pieces)) : "-", kx + kw / 2f, keysY + keyH + 5 * zf, can ? Palette.LodeText : Palette.Dim, .9f * zf, .5f);
            }
            return h;
        }
    }
}
