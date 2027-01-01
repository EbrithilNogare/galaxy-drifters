using System.Collections.Generic;
using GD.Core.Sim;
using GD.Features.Missions.Sim;
using GD.UI;
using UnityEngine;
using UnityEngine.UI;

namespace GD.Features.Missions.View
{
    /// <summary>The Active tab (the user's pick "Orders on top", 2026-12-30): the orders as picture cards in one row (MissionsScreen.Cards.cs), under them the holo table, then the chosen order's name, its next step,
    /// what is missing, what it pays and Earth's words cut to one line (a press opens them), and at the foot one big key that is always the next thing to do, with the small keys beside it. On a phone the table stands left
    /// of the words. Nothing scrolls and the table never moves: the words have a fixed room.</summary>
    public sealed partial class MissionsScreen
    {
        float u = 1f;      // the size of the tab's parts: 1 is the smallest a menu is laid out for, 2 a full HD screen and every phone
        bool told;         // Earth's words are open
        RectTransform words;

        int S(float units) => Mathf.RoundToInt(units * u);

        /// <summary>The order the Active tab shows: "m", "c0", "c1" ....</summary>
        public string Chosen => chosen;
        /// <summary>The room of the words under (on a phone beside) the table; the tests read it.</summary>
        public RectTransform WordsRoom => words;

        /// <summary>Opens or shuts Earth's words (a press on the words does it).</summary>
        public void Tell(bool open) { told = open; Build(); }

        void Active(in Orders o, int top, int w, int h)
        {
            var orders = OrderKeys(o);
            if (chosen == null || !orders.Contains(chosen)) { chosen = orders.Count > 0 ? orders[0] : null; told = false; }
            u = big ? 2f : Mathf.Clamp(Mathf.Min(w / 468f, h / 480f), 1f, 2.2f);
            int gap = S(5), cardsHigh = Mathf.Max(rh, S(big ? 31 : 52)), keysHigh = big ? Mathf.Max(rh, S(28)) : rh;
            int y = top + cardsHigh + gap, foot = top + h - keysHigh, room = foot - gap - y;
            Cards(o, orders, top, w, cardsHigh, gap);

            var picture = big ? new RectInt(0, y, w * 46 / 100, room) : new RectInt(0, y, w, room - S(96));
            var shown = ShowTable(o, picture.x, picture.y, picture.width, picture.height);
            if (shown) BuildPlates();
            var at = !shown ? new RectInt(0, y, w, room) : big ? new RectInt(picture.width + 2 * gap, y, w - picture.width - 2 * gap, room) : new RectInt(S(3), picture.yMax + gap, w - 2 * S(3), room - picture.height - gap);
            words = Kit.Rect("Words", root, at.x, at.y, at.width, at.height);

            if (chosen == null)
            {
                Kit.Text(words, "No orders. Take a contract.", 0, S(4), Palette.White, 1.3f * u);
                Kit.Text(words, "Earth says that is normal.", 0, S(20), Palette.Dim, u);
                Kit.Button(root, 0, foot, w, keysHigh, "Contracts", () => Show(TabContracts), 1.3f * u).SetOn(true);
                return;
            }
            var b = Read(o, chosen);
            Words(o, b, at.width, at.height);
            Keys(o, b, foot, w, keysHigh, gap);
            if (told) Told(o, b, big ? new RectInt(0, y, w, room) : picture);
        }

        void Words(in Orders o, Brief b, int w, int h)
        {
            var size = Mathf.Min((big ? 1.6f : 2.1f) * u, w / Mathf.Max(1f, UiFont.Width(b.Title, 1)));
            Kit.Text(words, b.Title, 0, 0, Palette.White, size);
            var y = Mathf.RoundToInt(UiFont.Cap * size) + S(big ? 5 : 7);
            if (b.Story && b.Main.Side)   // beside the title when it fits there, so Earth's words keep their line
            {
                var story = "Side story: the " + char.ToUpperInvariant(b.Main.Arc[0]) + b.Main.Arc.Substring(1);
                if (UiFont.Width(b.Title, 1) * size + UiFont.Width(story, 1) * u + S(16) <= w) Kit.Text(words, story, w, UiFont.Cap * (size - u), Palette.Label, u, 1);
                else y = Lines(story, y, w, u, Palette.Label, 1) + S(1);
            }
            y = Lines(NextStep(o, b), y, w, (big ? 1f : 1.25f) * u, Palette.ChosenText, 2) + S(1);
            var rows = Check(o, b.Key);
            if (Gone(b) is { } away) y = Lines(away, y, w, u, Palette.Amber, 2) + S(1);
            if (o.Message != null) y = Lines(o.Message, y, w, u, Palette.Bad, 2) + S(1);   // what the last press was refused with
            else if (FixLine(rows) is { } fix) y = Lines(fix, y, w, u, StateColour(Worst(rows)), big ? 3 : 2) + S(1);
            y = Lines(PayLine(o, b), y, w, (big ? 1f : 1.25f) * u, Palette.White, 2);
            if (y + S(9) <= h)
            {
                var small = big ? u : .9f * u;
                Kit.Icon(words, "Speech", S(5), y + S(4), .45f * u);
                Lines(Asked(o, b), y + S(1), w - S(13), small, Palette.Dim, Mathf.Max(1, Mathf.FloorToInt((h - y - S(1)) / (11 * small))), S(13));   // as much of Earth's words as there is room for
            }
            var press = words.gameObject.AddComponent<Image>();
            press.color = Color.clear;
            words.gameObject.AddComponent<Button>().onClick.AddListener(() => Tell(!told));
        }

        /// <summary>A text wrapped into at most <paramref name="most"/> lines from <paramref name="x"/>, the last cut with ".."; returns the y under it.</summary>
        int Lines(string text, int y, int w, float size, Color32 colour, int most, int x = 0)
        {
            var lines = UiWords.Wrap(text, w, size);
            for (var i = 0; i < Mathf.Min(lines.Count, most); i++)
            {
                Kit.Text(words, Cut(i == most - 1 && lines.Count > most ? lines[i] + " " + lines[i + 1] : lines[i], w, size), x, y, colour, size);
                y += Mathf.RoundToInt(11 * size);
            }
            return y;
        }

        /// <summary>The text cut with ".." when it is wider than <paramref name="w"/> units.</summary>
        static string Cut(string s, int w, float size)
        {
            if (UiFont.Width(s, 1) * size <= w) return s;
            while (s.Length > 1 && UiFont.Width(s + "..", 1) * size > w) s = s.Substring(0, s.Length - 1);
            return s.TrimEnd() + "..";
        }

        /// <summary>The next thing to do and the other keys beside it, all of one size, from <paramref name="y"/> down.</summary>
        void Keys(in Orders o, Brief b, int y, int w, int h, int gap)
        {
            var side = SideKeys(o, b);
            BigKey = null;
            var x = 0;
            void Key(Act act)
            {
                var kw = Mathf.Min(w - x, (int)Kit.KeyWidth(act.Label, u, h * 2));   // as wide as its words, like every other key of the GUI
                Kit.Button(root, x, y, kw, h, act.Label, act.Click, u).SetOn(act.On);
                x += kw + gap;
            }
            if (NextKey(o, b) is { } next) { BigKey = (next.Label, next.Click); Key(next); }
            foreach (var act in side) Key(act);
        }

        /// <summary>Earth's words in full, over the foot of the table's picture (on a phone over table and words); a press shuts them.</summary>
        void Told(in Orders o, Brief b, RectInt over)
        {
            var size = 1.1f * u;
            var lines = UiWords.WrapChars(Asked(o, b), Mathf.FloorToInt((over.width - S(20)) / (UiFont.Advance * size)));
            int step = Mathf.RoundToInt(12 * size), h = Mathf.Min(over.height, big ? over.height : S(26) + lines.Count * step);
            var card = Kit.Card(root, over.x, over.yMax - h, over.width, h, 5, FrameStyle.Screen);
            card.name = "Told";
            card.raycastTarget = true;
            card.gameObject.AddComponent<Button>().onClick.AddListener(() => Tell(false));
            Kit.Text(card.transform, b.Bounty != null ? Speech.NameOf(b.Bounty.Race) + " Wanted board" : "Earth Station Control", S(10), S(8), Palette.Label, u);
            for (var i = 0; i < lines.Count; i++) Kit.Text(card.transform, lines[i], S(10), S(20) + i * step, Palette.White, size);
        }
    }
}
