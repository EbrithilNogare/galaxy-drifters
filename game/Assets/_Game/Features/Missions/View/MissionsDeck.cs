using System.Collections.Generic;
using GD.Core.Sim;
using GD.Features.Missions.Sim;
using GD.UI;
using UnityEngine;
using UnityEngine.UI;

namespace GD.Features.Missions.View
{
    /// <summary>The Missions screen on a phone, the thumb deck (design 18, docs/design/07-ui-controls.md → Missions on phones): the three tabs are a rail of finger-high keys on the left; Active shows ONE order as a card
    /// (its title and chip fixed on top, the five blocks of MissionsDetail.cs at size 2 scrolling under them) with the next card peeking in at the right edge (on the last card the one before peeks in at the left),
    /// small dots under it for the place among the orders, and the keys Hand in, Set course, Track and Drop in one row across the bottom. A swipe sideways (UiSwipe), a tap on the peek or on a dot moves to another card.
    /// Contracts and Done are drawn beside the rail by their own code.</summary>
    public sealed partial class MissionsScreen
    {
        const int Peek = 40, Gap = 8;

        readonly List<string> deck = new List<string>();   // the orders of the cards, in order: "m" (when there is one), then "c0", "c1" ...
        UiScroll card;     // the open card's scroll: its place is kept while the screen is made again for the same order
        float cardAt;
        string cardKey;

        /// <summary>How many cards the deck has (a phone's Active tab), and which one is open; the tests and pictures read them.</summary>
        public int DeckCount => deck.Count;
        public int DeckIndex => deck.IndexOf(chosen);
        /// <summary>The order the Active tab shows: "m", "c0", "c1" ....</summary>
        public string Chosen => chosen;

        /// <summary>Moves the deck one card: 1 to the next, -1 to the one before (what a swipe, a tap on the peek or a tap on a dot call); nothing past either end.</summary>
        public void Swipe(int way)
        {
            if (!big || tab != TabActive) return;
            var to = DeckIndex + way;
            if (to >= 0 && to < deck.Count) Show(TabActive, deck[to]);
        }

        /// <summary>Opens the card that holds this order (the dots call it).</summary>
        void GoTo(int index)
        {
            if (index >= 0 && index < deck.Count) Show(TabActive, deck[index]);
        }

        void Empty(int x, int top, int w)
        {
            Kit.Text(root, "No orders.", x + w / 2f, top + 40 * z, Palette.Dim, 2 * z, .5f);
            Kit.Text(root, "Earth says that is normal. Take a contract.", x + w / 2f, top + 64 * z, Palette.Dim, z, .5f);
            Kit.Button(root, x + w / 2 - 70 * z, top + 84 * z, 140 * z, rh, "Contracts", () => Show(TabContracts), z);
        }

        /// <summary>Scrolls the open card to its end (the pictures use it); true when it scrolls.</summary>
        public bool ScrollCardToEnd()
        {
            if (card == null || !card.Scrolls) return false;
            cardAt = card.Content.sizeDelta.y - card.Viewport.rect.height;
            card.Content.anchoredPosition = new Vector2(0, cardAt);
            return true;
        }

        void SaveCard()
        {
            if (card != null) cardAt = card.Content.anchoredPosition.y;   // cardKey is the order that card was made for
            card = null;
        }

        /// <summary>The whole screen on a phone: the rail, then the tab beside it.</summary>
        void Phone(in Orders o, int w, int h)
        {
            string[] names = { "Active", "Contracts", "Done " + (o.MainDone.Count + o.ContractsDone) };
            int rw = 0, gap = 6 * z;
            foreach (var n in names) rw = Mathf.Max(rw, Kit.KeyWidth(n, z));
            for (int i = 0; i < names.Length; i++)
            {
                int index = i;
                Kit.Button(root, 0, i * (rh + gap), rw, rh, names[i], () => Show(index), z).SetOn(tab == i);
            }
            int x = rw + 12 * z, pw = w - x, under = names.Length * (rh + gap);
            if (o.Message != null && tab != TabActive)   // under the rail: a refusal of the other tabs is rare, the Active tab says it over its keys
            {
                var lines = UiWords.WrapChars(o.Message, Mathf.Max(4, rw / (UiFont.Advance * z)));
                for (int i = 0; i < lines.Count; i++) Kit.Text(root, lines[i], 0, under + i * 11 * z, Palette.Bad, z);
            }
            var host = root;
            root = Kit.Rect("Pane", host, x, 0, pw, h);
            try
            {
                if (tab == TabContracts) Contracts(o, 4, pw, h - 4);
                else if (tab == TabDone) Done(o, 0, pw, h);
                else Deck(o, pw, h);
            }
            finally { root = host; }
        }

        List<string> DeckOrders(in Orders o)
        {
            var list = new List<string>();
            if (MissionsFeature.Current(view.Data, o) != null) list.Add(MissionsFeature.Main);
            for (int i = 0; i < o.Active.Count; i++) list.Add(MissionsFeature.Contract(i));
            return list;
        }

        void Deck(in Orders o, int w, int h)
        {
            deck.Clear();
            deck.AddRange(DeckOrders(o));
            if (chosen == null || deck.IndexOf(chosen) < 0) chosen = deck.Count > 0 ? deck[0] : null;
            if (chosen == null) { Empty(0, 0, w); return; }
            int index = DeckIndex, many = deck.Count;
            var note = o.Message != null ? UiWords.WrapChars(o.Message, w / (UiFont.Advance * z)) : null;
            int strip = note != null ? Mathf.Min(note.Count, 3) * 11 * z + 4 : many > 1 ? 10 * z : 0;   // the dots, or what the last key press was refused with
            int keysY = h - rh, stripY = keysY - Gap - strip, ch = strip > 0 ? stripY - Gap / 2 : keysY - Gap;
            int cw = many > 1 ? w - Peek - Gap : w, cx = index == many - 1 && many > 1 ? Peek + Gap : 0;

            var table = Kit.Rect("Deck", root, 0, 0, w, ch);   // the cards sit in it; the ones beside the open card are cut by its edge: that is the peek
            table.gameObject.AddComponent<RectMask2D>();
            table.gameObject.AddComponent<Image>().color = Color.clear;
            UiSwipe.Add(table, Swipe);
            if (index < many - 1) Sliver(o, table, cx + cw + Gap, cw, ch, deck[index + 1], 1);
            if (index > 0 && index == many - 1) Sliver(o, table, cx - Gap - cw, cw, ch, deck[index - 1], -1);
            Card(o, table, cx, cw, ch);

            if (note != null) for (int i = 0; i < Mathf.Min(note.Count, 3); i++) Kit.Text(root, note[i], 4 * z, stripY + 2 + i * 11 * z, Palette.Bad, z);
            else if (many > 1) Dots(many, index, w, stripY, strip);

            var acts = Keys(o, Read(o, chosen));
            int bw = (w - (acts.Count - 1) * Gap) / acts.Count, bx = 0;
            foreach (var a in acts)
            {
                var key = Kit.Button(root, bx, keysY, bw, rh, a.Label, a.Click, z);
                if (!a.Enabled) key.Interactable = false;
                key.SetOn(a.On);
                bx += bw + Gap;
            }
        }

        /// <summary>The open card: title and chip fixed on top, the briefing scrolling under them.</summary>
        void Card(in Orders o, Transform parent, int x, int w, int h)
        {
            var b = Read(o, chosen);
            var rows = Check(o, chosen);
            var frame = Kit.Card(parent, x, 0, w, h, 6, FrameStyle.Tint(Palette.Holo, .9f, .2f));
            int chipW = UiFont.WidthUnits(Readiness.Chip(rows, out _), z) + 8 * z;
            int size = h >= 240 && UiFont.WidthUnits(b.Title, 4) + chipW + 36 <= w ? 4 : 2, line = size * UiFont.Cap, head = 10 + line + 8;
            Kit.Text(frame.transform, b.Title, 10, 10, Palette.White, size);
            Chip(frame.transform, rows, w - 10, 10 + (line - 9 * z) / 2f, 1);
            string fix = FixLine(rows), pay = PayLine(o, b);   // two fixed lines under the title; the payment goes first when the scroll would get under about four lines
            int step = 11 * z, room = h - 8 - 4;
            if (room - (head + (fix != null ? step : 0) + step) < 44 * z) pay = null;
            if (room - (head + (fix != null ? step : 0)) < 44 * z) fix = null;
            int lineY = head - 1;
            if (fix != null) { Kit.Text(frame.transform, Cut(fix, w - 20), 10, lineY, StateColour(Worst(rows)), z); lineY += step; }
            if (pay != null) { Kit.Text(frame.transform, Cut(pay, w - 20), 10, lineY, Palette.Dim, z); lineY += step; }
            head = fix != null || pay != null ? lineY + 3 : head;
            Kit.Rule(frame.transform, 8, head, w - 16, .25f);

            var scroll = UiScroll.Make(frame.transform, 0, head + 4, w, h - head - 8);
            into = scroll.Content; t = z;
            try { scroll.SetContentHeight(Briefing(o, b, 10, 4, w - 20) + 10); }
            finally { into = null; t = 1; }
            CardThumb.Add(scroll, w - 6);
            card = scroll;
            scroll.Content.anchoredPosition = new Vector2(0, cardKey == chosen ? Mathf.Clamp(cardAt, 0, Mathf.Max(0, scroll.Content.sizeDelta.y - scroll.Viewport.rect.height)) : 0);
            cardKey = chosen;
        }

        /// <summary>The edge of the card beside the open one: a band in the colour of its chip and an arrow, a tap moves to it.</summary>
        void Sliver(in Orders o, Transform parent, int x, int w, int h, string key, int way)
        {
            var off = Kit.Card(parent, x, 0, w, h, 6, FrameStyle.Row);
            off.raycastTarget = true;
            off.name = way > 0 ? "Peek next" : "Peek before";
            off.gameObject.AddComponent<Button>().onClick.AddListener(() => Swipe(way));
            Readiness.Chip(Check(o, key), out var worst);
            var c = StateColour(worst);
            int at = way > 0 ? 0 : w - 3 * z, mid = way > 0 ? Peek / 2 : w - Peek / 2;
            Box(off.transform, at, 0, 3 * z, h, Palette.A(c, .8f));
            Kit.Text(off.transform, way > 0 ? ">" : "<", mid + (way > 0 ? z : -z), (h - UiFont.Cap * z) / 2f, Palette.Ink, z, .5f);
        }

        /// <summary>One dot for each card, the open one long and amber; a tap near a dot opens that card.</summary>
        void Dots(int many, int open, int w, int y, int h)
        {
            int dot = 4 * z, wide = 10 * z, step = 8 * z, total = (many - 1) * (dot + step) + wide, x = (w - total) / 2;
            for (int i = 0; i < many; i++)
            {
                int to = i, dw = i == open ? wide : dot;
                var hit = Kit.Rect("Dot", root, x - step / 2, y, dw + step, h).gameObject.AddComponent<Image>();
                hit.color = Color.clear;
                hit.gameObject.AddComponent<Button>().onClick.AddListener(() => GoTo(to));
                Box(root, x, y + (h - dot) / 2, dw, dot, i == open ? Fill : Palette.A(Palette.Holo, .5f));
                x += dw + step;
            }
        }
    }
}
