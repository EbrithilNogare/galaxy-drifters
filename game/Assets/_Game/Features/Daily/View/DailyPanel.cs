using GD.Features.Daily.Sim;
using GD.UI;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace GD.Features.Daily.View
{
    /// <summary>What <see cref="DailyPanel.Build"/> made: the card, the Take key (null once the reward is taken) and the cross that closes the card.</summary>
    public readonly struct DailyCard
    {
        public readonly Image Card;
        public readonly UiButton Take, Cross;

        public DailyCard(Image card, UiButton take, UiButton cross) { Card = card; Take = take; Cross = cross; }
    }

    /// <summary>The daily reward's panel (docs/design-system.md): a glass card with corner brackets, the title in gold (the colour of a reward) and the row of seven days as hexagons standing on a point, the shape of the HUD's keys.
    /// A day taken is dim with a check where the Antimatter was; the day to take is bigger, lit and glowing, its amount white; the days to come are plain keys; the last day, where the row stops climbing, has a gold edge. The Take key stands
    /// at the end of the row, under the cross that closes the card. Once taken, the row shows the day done and the key gives way to what it paid. Built for desktop and phone (the phone gets larger parts and size-2 text, the key a finger high).</summary>
    public static class DailyPanel
    {
        const string Coin = "Antimatter";

        /// <summary>The panel for the reward at <paramref name="place"/> in the row (1 = day 1; past 7 the last slot goes on) in <paramref name="root"/>'s art area, bottom centre. <paramref name="taken"/>: show it as done, with what it paid.
        /// <paramref name="tapMin"/> is how high a phone's key is at least (the HUD's data).</summary>
        public static DailyCard Build(UiRoot root, DailyTuning tuning, int place, bool taken, int tapMin, UnityAction take, UnityAction close)
        {
            bool big = root.Big;
            float k = big ? 1.5f : 1f;
            int ts = big ? 2 : 1, pad = R(14 * k), gap = R(2 * k), hexH = R(40 * k), nowH = R(48 * k), reach = R(6 * k);
            int slot = Mathf.CeilToInt(Frames.HexWidth(nowH)), stripW = DailyFeature.Days * slot + (DailyFeature.Days - 1) * gap;
            int keyW = Kit.KeyWidth("Take", ts, big ? 92 : 56), keyH = big ? Mathf.Max(tapMin, 40) : 26, stripTop = pad + UiFont.Cap * ts + R(8 * k);
            int cross = big ? tapMin : 20, edge = R(4 * k);
            float midY = stripTop + nowH / 2f, keyMid = Mathf.Max(midY, edge + cross + edge + keyH / 2f);   // under the cross
            int w = pad + stripW + R(12 * k) + keyW + pad, h = Mathf.Max(stripTop + nowH + pad, Mathf.CeilToInt(keyMid + keyH / 2f) + pad);
            int current = Mathf.Clamp(place, 1, DailyFeature.Days);
            var card = Kit.Card(root.Art, (root.Width - w) / 2, root.Height - h - R(12 * k), w, h, 5, FrameStyle.Glass);
            card.raycastTarget = true;   // a press on the panel is the panel's, not a flight order
            Kit.CardBrackets(card.transform, w, h, R(8 * k), Palette.A(Palette.Holo, .8f));
            Kit.Text(card.transform, "Daily reward", pad, pad, Palette.Gold, ts);
            Kit.Text(card.transform, "Day " + place, pad + stripW, pad, Palette.Label, ts, 1f);
            for (int i = 1; i <= DailyFeature.Days; i++)
            {
                bool done = i < current || (taken && i == current), now = !done && i == current;
                Day(card.transform, pad + (i - 1) * (slot + gap) + slot / 2f, stripTop + nowH / 2f, now ? nowH : hexH, reach, tuning.AmountOf(i), done, now, i == DailyFeature.Days, ts);
            }
            var x = Kit.Button(card.transform, w - edge - cross, edge, cross, cross, null, close, cross > 30 ? 2 : 1, "Close", cross / 30f);
            var colX = pad + stripW + R(12 * k) + keyW / 2f;
            if (!taken)
            {
                var key = Kit.Button(card.transform, colX - keyW / 2f, keyMid - keyH / 2f, keyW, keyH, "Take", take, ts);
                key.SetOn(true);
                return new DailyCard(card, key, x);
            }
            Kit.Icon(card.transform, Coin, colX, keyMid - R(10 * k), R(20 * k) / 24f);
            Kit.Text(card.transform, "+" + UiWords.Spaced(tuning.AmountOf(place)), colX, keyMid + R(6 * k), Palette.AntimatterText, ts, .5f);
            return new DailyCard(card, null, x);
        }

        /// <summary>What is left of a closed card while its reward waits: a key of the HUD's menu shape where the card stood, with the reward's coin and the news dot; on a phone at least <paramref name="tapMin"/> high.</summary>
        public static UiButton Closed(UiRoot root, int tapMin, UnityAction open)
        {
            bool big = root.Big, named = MenuRow.Named(big, root.Scale);
            int h = big ? Mathf.Max(tapMin, MenuRow.KeyHeight(true)) : MenuRow.KeyHeight(false), w = Mathf.CeilToInt(Frames.HexWidth(h));
            var key = Kit.HexButton(root.Art, (root.Width - w) / 2, root.Height - h - (big ? 12 : 8), h, named ? "Daily" : null, open, .72f, Coin, named ? .72f : big ? 1.35f : 1.05f);
            int s = big ? 12 : 7;   // the menu keys' dot, in the same place on the hexagon
            var glow = Kit.Glow(key.transform, w * .72f - s / 2f, w * .16f, s, s, s / 2 - 1, Palette.A(Palette.Chosen, .6f), 3);
            var dot = Kit.Rect("Dot", glow.transform, 3, 3, s, s).gameObject.AddComponent<Image>();
            dot.sprite = Frames.Disc(); dot.color = Palette.Chosen; dot.raycastTarget = false;
            return key;
        }

        static void Day(Transform parent, float cx, float cy, int h, int reach, int amount, bool done, bool now, bool last, int ts)
        {
            int w = Mathf.CeilToInt(Frames.HexWidth(h));
            var gold = last && !done;
            if (now)
            {
                var glow = Kit.Rect("Glow", parent, cx - Frames.HexWidth(h) / 2f - reach, cy - h / 2f - reach, Frames.HexWidth(h) + 2 * reach, h + 2 * reach).gameObject.AddComponent<Image>();
                glow.sprite = Frames.HexGlow(h, reach, gold ? Palette.Gold : Palette.Holo); glow.raycastTarget = false;
            }
            var style = done ? FrameStyle.Row : now ? (gold ? new FrameStyle(Palette.Gold, Palette.Hex("#5a4412e0"), Palette.GoldText) : FrameStyle.Lit) : (gold ? new FrameStyle(Palette.A(Palette.Gold, .6f), Palette.Hex("#2a210ae6")) : FrameStyle.Key);
            var hex = Kit.Rect("Day", parent, Pixel.Round(cx - w / 2f), Pixel.Round(cy - h / 2f), w, h).gameObject.AddComponent<Image>();
            hex.sprite = Frames.Hex(h, style); hex.raycastTarget = false;
            int ic = Mathf.RoundToInt(h * .32f), between = Mathf.RoundToInt(h * .08f), cap = UiFont.Cap * ts, top = (h - (ic + between + cap)) / 2;
            if (done)
            {
                Kit.Icon(hex.transform, "Check", w / 2f, top + ic / 2f, ic / 24f).color = Palette.A(Palette.Holo, .75f);
            }
            else
            {
                var icon = Kit.Icon(hex.transform, Coin, w / 2f, top + ic / 2f, ic / 24f);
                if (!now) icon.color = new Color(1f, 1f, 1f, .8f);
            }
            Kit.Text(hex.transform, UiWords.Spaced(amount), w / 2f, top + ic + between, done ? Palette.Dim : now ? Palette.White : Palette.Menu, ts, .5f, now ? TextLook.Glow : TextLook.Plain);
        }

        static int R(float v) => Mathf.RoundToInt(v);
    }
}
