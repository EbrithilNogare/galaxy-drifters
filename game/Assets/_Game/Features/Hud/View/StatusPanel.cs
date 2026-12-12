using System.Collections.Generic;
using GD.Core.Sim;
using GD.Core.View;
using GD.UI;
using UnityEngine;

namespace GD.Features.Hud.View
{
    /// <summary>The top left (design/hud.js status): the level in its purple hexagon, the four bars HP, shield, cargo and XP, the coins under them and the features' small lines (salvage).
    /// Every number is read from <see cref="HudSlots"/>; a bar nobody provides is not drawn (its feature is not in the game). Level, XP and coins show 1, 0 and 0 until their
    /// features put a number there. Taps on it do nothing and never fly the ship.</summary>
    sealed class StatusPanel
    {
        public const int X = 8, Y = 8;

        readonly string[] ids = { HudSlots.Hp, HudSlots.Shield, HudSlots.Cargo, HudSlots.Xp };
        readonly UiBar[] bars = new UiBar[4];
        readonly List<PixelText> lines = new List<PixelText>();
        PixelText level;
        RectTransform coinPlate;
        PixelText coinText;
        string shownCoins;

        /// <summary>The size of the part that catches presses (design/hud.js screen).</summary>
        public static (int w, int h) Area(bool big) => big ? (370, 140) : (226, 90);

        public bool BarShown(int i) => bars[i].gameObject.activeSelf;

        public static StatusPanel Build(UiRoot root, HudSlots slots)
        {
            var self = new StatusPanel();
            bool big = root.Big;
            int z = big ? 2 : 1, h = big ? 26 : 16, H = 4 * h, W = Pixel.Round(H * 1.14f), bw = big ? 250 : 150;
            var a = Area(big);
            Parts.Catcher(root.Art, 0, 0, a.w, a.h);
            var labels = new[] { "HP", "SHIELD", "CARGO", "XP" };
            var kinds = new[] { BarKind.Hp, BarKind.Shield, BarKind.Cargo, BarKind.Xp };
            for (var i = 0; i < 4; i++)
            {
                int c = (int)((i + .5f) * h);
                self.bars[i] = Kit.Bar(root.Art, X + W - Shapes.Tip(c, H) - Pixel.Round(h / 3f), Y + i * h, bw, h, kinds[i], labels[i], z);
            }
            Kit.Plate(root.Art, X, Y, W, H, new FrameStyle("#cfa6ff", "#6b3fa8", "#171028f4"));
            Kit.Text(root.Art, "Level", X + W / 2f, Y + H * .2f, Palette.Hex("#cfa6ff"), z, .5f);
            self.level = Kit.Text(root.Art, "1", X + W / 2f, Y + H * .42f, Palette.White, z * 2, .5f);

            int cx = X + H / 4, cy = Y + H + 1;
            var plate = Kit.Plate(root.Art, cx, cy, 40, h);
            self.coinPlate = plate.rectTransform;
            Kit.Hex(plate.transform, h / 2 - 2, h / 4, (int)(h * .6f), h / 2, Palette.Hex("#8a5a14"));
            Kit.Hex(plate.transform, h / 2 - 2 + 1, h / 4 + 1, (int)(h * .6f) - 2, h / 2 - 2, Palette.Coins);
            self.coinText = Kit.Text(plate.transform, "0", 0, (h - 7 * z) / 2f, Palette.CoinText, z, 1);
            for (var i = 0; i < slots.LineCount; i++)
                self.lines.Add(Kit.Text(root.Art, "", X + 2, cy + h + 5 + i * (9 * z), Palette.Text, z, 0, true));   // bright with a rim: it sits over pale stations too
            self.shownCoins = null;
            return self;
        }

        public void Draw(HudSlots slots, Simulation sim, int player, bool big)
        {
            for (var i = 0; i < 4; i++)
            {
                var stat = slots.ReadStat(ids[i], sim, player);
                bars[i].gameObject.SetActive(stat.HasValue || i == 3);
                if (stat.HasValue) bars[i].Set(stat.Value.value, stat.Value.max);
                else if (i == 3) bars[i].Set(0, 1, "0");   // XP: the levels feature is not in the game yet
            }
            var lv = slots.ReadStat(HudSlots.Level, sim, player);
            level.Text = lv.HasValue ? ((int)lv.Value.value).ToString() : "1";
            var coins = slots.ReadStat(HudSlots.Coins, sim, player);
            var text = Parts.Spaced(coins.HasValue ? (long)coins.Value.value : 0);
            if (text != shownCoins)
            {
                shownCoins = text;
                int z = big ? 2 : 1, h = big ? 26 : 16, w = PixelFont.Width(PixelFont.Normalize(text), z) + (int)(h * 1.9f);
                coinPlate.sizeDelta = new Vector2(w, h);
                coinText.MoveTo(w - h / 2 - 1, (h - 7 * z) / 2f);
                coinText.Text = text;
            }
            for (var i = 0; i < lines.Count; i++) lines[i].Text = slots.ReadLine(i, sim, player) ?? "";
        }
    }
}
