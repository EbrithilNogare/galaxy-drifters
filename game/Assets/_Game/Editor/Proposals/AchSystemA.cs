using System.Collections.Generic;
using GD.UI;
using UnityEngine;

namespace GD.Proposals
{
    /// <summary>Achievements 01-05: inside today's design system (Console glass, cyan light, hexagons standing on a point, gold = earned).</summary>
    public static partial class AchR4
    {
        /// <summary>01: the three closest to done are the largest thing; every achievement as a small medal under them.</summary>
        static void NextUp(RectTransform c, float W, float H)
        {
            Kit.Text(c, "Next up", 4, 6, Palette.Label, 1);
            var near = Near();
            float cw = (W - 16) / 3f;
            for (var i = 0; i < near.Count; i++)
            {
                var a = near[i]; float x = i * (cw + 8);
                var card = Kit.Card(c, x, 22, cw, 150, 6, i == 0 ? FrameStyle.Lit : FrameStyle.Glass).transform;
                Medal(card, a, 56, 75, 92);
                Kit.Text(card, a.name, 112, 30, Palette.Ink, 1.5f);
                Kit.Text(card, a.text, 112, 56, Palette.Dim, 1);
                Bar(card, 112, 82, cw - 128, 12, a.Share, KindColour(a.kind));
                Kit.Text(card, Progress(a), cw - 16, 104, Palette.Text, 1, 1);
                Kit.Text(card, KindName(a.kind), 112, 104, KindColour(a.kind), 1);
            }
            var got = 0; foreach (var a in All) if (a.Got) got++;
            Kit.Text(c, "All achievements", 4, 192, Palette.Label, 1);
            Kit.Text(c, got + "/" + All.Length, W - 4, 192, Palette.GoldText, 1, 1);
            Kit.Rule(c, 4, 206, W - 8, .2f);
            float step = W / 10f;
            for (var i = 0; i < All.Length; i++)
            {
                var a = All[i]; float cx = step * (i % 10 + .5f), cy = 262 + (i / 10) * 112;
                Medal(c, a, cx, cy, 64, false, near.Contains(a));
                Kit.Text(c, a.Got ? "Done" : Progress(a), cx, cy + 40, a.Got ? Palette.GoldText : Palette.Dim, 1, .5f);
            }
        }

        /// <summary>02: six columns, one per kind, each a short stack of rows: you read a kind top to bottom.</summary>
        static void KindColumns(RectTransform c, float W, float H)
        {
            float cw = (W - 5 * 8) / 6f;
            for (var k = 0; k < Kinds.Length; k++)
            {
                var kind = Kinds[k]; var col = Palette.Hex(kind.color); float x = k * (cw + 8);
                var list = Of(kind.id); var got = 0; foreach (var a in list) if (a.Got) got++;
                Kit.Card(c, x, 0, cw, 4, 1, new FrameStyle(col, col));
                Kit.Text(c, kind.name, x + 4, 14, col, 2);
                Kit.Text(c, got + "/" + list.Count, x + cw - 4, 18, got == list.Count ? Palette.GoldText : Palette.Dim, 1, 1);
                for (var i = 0; i < list.Count; i++)
                {
                    var a = list[i]; float y = 46 + i * 84;
                    var card = Kit.Card(c, x, y, cw, 76, 4, a.Got ? FrameStyle.Tint(Palette.Gold, .7f, .12f) : FrameStyle.Row).transform;
                    Medal(card, a, 26, 30, 40);
                    Kit.Text(card, a.name, 52, 14, a.Got ? Palette.GoldText : Palette.Ink, 1);
                    Kit.Text(card, a.Got ? "Done" : Progress(a), 52, 30, Palette.Dim, 1);
                    if (!a.Got) Bar(card, 8, 58, cw - 16, 6, a.Share, col);
                    else Kit.Text(card, a.text, 8, 56, Palette.A(Palette.GoldText, .7f), 1);
                }
            }
        }

        /// <summary>03: medals in rows by kind, two columns of kinds; the hexagon fills along its edge like the level badge's XP.</summary>
        static void HexMedals(RectTransform c, float W, float H)
        {
            float colW = W / 2f;
            for (var k = 0; k < Kinds.Length; k++)
            {
                var kind = Kinds[k]; var col = Palette.Hex(kind.color);
                float x = (k % 2) * colW + 10, y = (k / 2) * 150 + 4;
                var list = Of(kind.id); var got = 0; foreach (var a in list) if (a.Got) got++;
                Kit.Text(c, kind.name, x, y, col, 1.4f);
                Kit.Text(c, got + "/" + list.Count, x + colW - 30, y, got > 0 ? Palette.GoldText : Palette.Dim, 1, 1);
                Kit.Rule(c, x, y + 16, colW - 30, .15f);
                for (var i = 0; i < list.Count; i++) { Medal(c, list[i], x + 44 + i * 88, y + 64, 66); Kit.Text(c, list[i].name, x + 44 + i * 88, y + 104 + (i % 2) * 14, list[i].Got ? Palette.GoldText : Palette.Normal, 1, .5f); }
            }
        }

        /// <summary>04: a list you scroll on the left, the one picked large on the right, with what comes after it.</summary>
        static void ListDetail(RectTransform c, float W, float H)
        {
            float lw = W * .58f, rh = 22;
            var pick = Near()[0];
            var y = 0f;
            foreach (var kind in Kinds)
                foreach (var a in Of(kind.id))
                {
                    var on = a == pick;
                    var row = Kit.Card(c, 0, y, lw, rh - 2, 3, on ? FrameStyle.Lit : a.Got ? FrameStyle.Tint(Palette.Gold, .5f, .1f) : FrameStyle.Row).transform;
                    Ico(row, Icon(a), 14, 10, .6f, a.Got ? Palette.Gold : Tint(a));
                    Kit.Text(row, a.name, 30, 6, a.Got ? Palette.GoldText : Palette.Ink, 1);
                    Kit.Text(row, KindName(a.kind), 190, 6, Palette.A(KindColour(a.kind), .8f), 1);
                    Bar(row, 270, 7, lw - 400, 6, a.Share, a.Got ? Palette.Gold : KindColour(a.kind));
                    Kit.Text(row, Progress(a), lw - 10, 6, a.Got ? Palette.GoldText : Palette.Text, 1, 1);
                    y += rh;
                }
            float rx = lw + 14, rw = W - rx;
            var d = Kit.Card(c, rx, 0, rw, H, 6, FrameStyle.Glass).transform;
            Kit.Brackets(d, 4, 4, (int)rw - 8, (int)H - 8, 12, Palette.A(Palette.Holo, .6f));
            Medal(d, pick, rw / 2f, 100, 150);
            Kit.Text(d, pick.name, rw / 2f, 196, Palette.Ink, 3, .5f, TextLook.Glow);
            Kit.Text(d, pick.text, rw / 2f, 228, Palette.Dim, 1, .5f);
            Bar(d, 24, 254, rw - 48, 16, pick.Share, KindColour(pick.kind));
            Kit.Text(d, Progress(pick), rw / 2f, 280, Palette.Text, 1.4f, .5f);
            Kit.Text(d, Num(pick.goal - pick.count) + " to go", rw / 2f, 300, Palette.Chosen, 1, .5f);
            Kit.Rule(d, 24, 330, rw - 48, .2f);
            Kit.Text(d, "Next in this line", 24, 344, Palette.Label, 1);
            var next = All[System.Array.IndexOf(All, pick) + 1];
            Medal(d, next, 52, 400, 56);
            Kit.Text(d, next.name, 92, 388, Palette.Normal, 1);
            Kit.Text(d, next.text, 92, 404, Palette.Dim, 1);
        }

        /// <summary>05: tabs by kind (the Missions style) over a grid of cards: big picture, name, line, bar.</summary>
        static void TabsCards(RectTransform c, float W, float H)
        {
            var names = new List<string> { "All" }; foreach (var k in Kinds) names.Add(k.name);
            Kit.Tabs(c, 0, 0, 24, names.ToArray(), 0, null);
            float cw = (W - 4 * 8) / 5f, ch = 104;
            for (var i = 0; i < All.Length; i++)
            {
                var a = All[i]; float x = (i % 5) * (cw + 8), y = 34 + (i / 5) * (ch + 8);
                var col = KindColour(a.kind);
                var card = Kit.Card(c, x, y, cw, ch, 4, a.Got ? FrameStyle.Tint(Palette.Gold, .8f, .14f) : FrameStyle.Glass).transform;
                if (a.Got) Kit.Glow(c, x, y, cw, ch, 4, Palette.A(Palette.Gold, .3f), 4);
                Kit.Card(card, 0, 0, 3, ch, 1, new FrameStyle(col, col));
                Ico(card, Icon(a), 30, 30, 1.4f, a.Got ? Palette.Gold : Palette.A(Tint(a), a.count > 0 ? 1f : .4f));
                Kit.Text(card, a.name, 58, 16, a.Got ? Palette.GoldText : Palette.Ink, 1);
                if (UiFont.WidthUnits(a.text, 1) < cw - 66) Kit.Text(card, a.text, 58, 34, Palette.Dim, 1);
                if (a.Got) Kit.Text(card, "Earned", 12, ch - 22, Palette.Gold, 1);
                else { Bar(card, 12, ch - 26, cw - 90, 8, a.Share, col); Kit.Text(card, Progress(a), cw - 10, ch - 27, Palette.Text, 1, 1); }
            }
        }
    }
}
