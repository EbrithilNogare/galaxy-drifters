using GD.Features.Daily.Sim;
using GD.UI;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace GD.Features.Daily.View
{
    /// <summary>What <see cref="DailyPanel.Build"/> made: the card and the Take key (null once the reward is taken).</summary>
    public readonly struct DailyCard
    {
        public readonly Image Card;
        public readonly UiButton Take;

        public DailyCard(Image card, UiButton take) { Card = card; Take = take; }
    }

    /// <summary>The daily reward's panel (docs/design-system.md): a glass card with corner brackets, the title in gold (the colour of a reward) and the row of seven days as hexagons standing on a point, the shape of the HUD's keys.
    /// A day taken is dim with a check where the Antimatter was; the day to take is bigger, lit and glowing, its amount white; the days to come are plain keys; the last day, where the row stops climbing, has a gold edge. The Take key stands
    /// at the end of the row. Once taken, the row shows the day done and the key gives way to what it paid. Built for desktop and phone (the phone gets larger parts and size-2 text, the key a finger high).</summary>
    public static class DailyPanel
    {
        const string Coin = "Antimatter";

        /// <summary>The panel for the reward at <paramref name="place"/> in the row (1 = day 1; past 7 the last slot goes on) in <paramref name="root"/>'s art area, bottom centre. <paramref name="taken"/>: show it as done, with what it paid.
        /// <paramref name="tapMin"/> is how high a phone's key is at least (the HUD's data).</summary>
        public static DailyCard Build(UiRoot root, DailyTuning tuning, int place, bool taken, int tapMin, UnityAction take)
        {
            bool big = root.Big;
            float k = big ? 1.5f : 1f;
            int ts = big ? 2 : 1, pad = R(14 * k), gap = R(2 * k), hexH = R(40 * k), nowH = R(48 * k), reach = R(6 * k);
            int slot = Mathf.CeilToInt(Frames.HexWidth(nowH)), stripW = DailyFeature.Days * slot + (DailyFeature.Days - 1) * gap;
            int keyW = Kit.KeyWidth("Take", ts, big ? 92 : 56), keyH = big ? Mathf.Max(tapMin, 40) : 26, stripTop = pad + UiFont.Cap * ts + R(8 * k);
            int w = pad + stripW + R(12 * k) + keyW + pad, h = stripTop + nowH + pad;
            int current = Mathf.Clamp(place, 1, DailyFeature.Days);
            var card = Kit.Card(root.Art, (root.Width - w) / 2, root.Height - h - R(12 * k), w, h, 6, FrameStyle.Glass);
            card.raycastTarget = true;   // a press on the panel is the panel's, not a flight order
            Kit.Brackets(card.transform, 0, 0, w, h, R(8 * k), Palette.A(Palette.Holo, .8f));
            Kit.Text(card.transform, "Daily reward", pad, pad, Palette.Gold, ts);
            Kit.Text(card.transform, "Day " + place, pad + stripW, pad, Palette.Label, ts, 1f);
            for (int i = 1; i <= DailyFeature.Days; i++)
            {
                bool done = i < current || (taken && i == current), now = !done && i == current;
                Day(card.transform, pad + (i - 1) * (slot + gap) + slot / 2f, stripTop + nowH / 2f, now ? nowH : hexH, reach, tuning.AmountOf(i), done, now, i == DailyFeature.Days, ts);
            }
            float colX = pad + stripW + R(12 * k) + keyW / 2f, midY = stripTop + nowH / 2f;
            if (!taken)
            {
                var key = Kit.Button(card.transform, colX - keyW / 2f, midY - keyH / 2f, keyW, keyH, "Take", take, ts);
                key.SetOn(true);
                return new DailyCard(card, key);
            }
            Kit.Icon(card.transform, Coin, colX, midY - R(10 * k), R(20 * k) / 24f);
            Kit.Text(card.transform, "+" + UiWords.Spaced(tuning.AmountOf(place)), colX, midY + R(6 * k), Palette.AntimatterText, ts, .5f);
            return new DailyCard(card, null);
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
