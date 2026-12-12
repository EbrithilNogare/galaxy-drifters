using System.Collections.Generic;
using GD.Core.Sim;
using GD.Core.View;
using GD.UI;
using UnityEngine;

namespace GD.Features.Hud.View
{
    /// <summary>The top left (design/hud.js status): the level in its purple hexagon, the four bars HP, shield, cargo and XP, the lode under them and the features' small lines (salvage).
    /// Every number is read from <see cref="HudSlots"/>; a bar nobody provides is not drawn (its feature is not in the game). Level, XP and lode show 1, 0 and 0 until their
    /// features put a number there. Taps on it do nothing and never fly the ship.</summary>
    sealed class StatusPanel
    {
        public const int X = 8, Y = 8;

        readonly string[] ids = { HudSlots.Hp, HudSlots.Shield, HudSlots.Cargo, HudSlots.Xp };
        readonly UiBar[] bars = new UiBar[4];
        readonly List<PixelText> lines = new List<PixelText>();
        PixelText level;
        RectTransform lodePlate;
        PixelText lodeText;
        string shownLode;
        RectTransform amPlate;
        PixelText amText;
        string shownAm;
        readonly StatusJuice juice = new StatusJuice(5);
        const int LodeStat = 4;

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
                int bx = X + W - Shapes.Tip(c, H) - Pixel.Round(h / 3f);
                self.bars[i] = Kit.Bar(root.Art, bx, Y + i * h, bw, h, kinds[i], labels[i], z);
                self.juice.Add(i, Rules[i], (RectTransform)self.bars[i].transform, root.Art, bx + bw + 4 * z, Y + i * h + (h - 7 * z) / 2f, z);
            }
            Kit.Plate(root.Art, X, Y, W, H, new FrameStyle("#cfa6ff", "#6b3fa8", "#171028f4"));
            Kit.Text(root.Art, "Level", X + W / 2f, Y + H * .2f, Palette.Hex("#cfa6ff"), z, .5f);
            self.level = Kit.Text(root.Art, "1", X + W / 2f, Y + H * .42f, Palette.White, z * 2, .5f);

            int cx = X + H / 4, cy = Y + H + 1;
            var plate = Kit.Plate(root.Art, cx, cy, 40, h);
            self.lodePlate = plate.rectTransform;
            self.juice.Add(LodeStat, Rules[LodeStat], null, root.Art, cx + 60 * z, cy + (h - 7 * z) / 2f, z);
            int iw = (int)(h * .5f), ih = (int)(h * .7f);
            Kit.Crystal(plate.transform, h / 2 - iw / 2, (h - ih) / 2, iw, ih, Palette.LodeRim, Palette.Lode, Palette.Hex("#8a3fd0"), Palette.LodeText);   // Lode: a purple crystal
            self.lodeText = Kit.Text(plate.transform, "0", 0, (h - 7 * z) / 2f, Palette.LodeText, z, 1);
            var amY = cy + h + 2 * z;   // Antimatter: its own plate under Lode's, a cyan ring with a bright core
            var amPlate = Kit.Plate(root.Art, cx, amY, 40, h);
            self.amPlate = amPlate.rectTransform;
            Kit.Orbit(amPlate.transform, h / 2 - ih / 2, (h - ih) / 2, ih, Palette.AntimatterRim, Palette.Antimatter, Palette.White);
            self.amText = Kit.Text(amPlate.transform, "0", 0, (h - 7 * z) / 2f, Palette.AntimatterText, z, 1);
            for (var i = 0; i < slots.LineCount; i++)
                self.lines.Add(Kit.Text(root.Art, "", X + 2, amY + h + 5 + i * (9 * z), Palette.Text, z, 0, true));   // bright with a rim: it sits over pale stations too
            self.shownLode = null;
            self.shownAm = null;
            return self;
        }

        /// <summary>What news each stat gives and in which colour: HP both ways, the shield only when it is hit (it recharges all the time), cargo and lode both ways, XP only when it grows.</summary>
        static readonly StatusJuice.Rule[] Rules =
        {
            new StatusJuice.Rule(true, true, Palette.Good, Palette.Bad),
            new StatusJuice.Rule(false, true, Palette.Good, Palette.Hex("#8cd2ff")),
            new StatusJuice.Rule(true, true, Palette.Hex("#ffd07a"), Palette.Menu),
            new StatusJuice.Rule(true, false, Palette.Hex("#cfa6ff"), Palette.Dim),
            new StatusJuice.Rule(true, true, Palette.LodeText, Palette.Bad),
        };

        public bool Flashing(int stat) => juice.Flashing(stat);
        public string Floater(int stat) => juice.FloaterText(stat);

        /// <param name="now">The clock of the animations, in seconds (the HUD's real time; a picture gives its own).</param>
        public void Draw(HudSlots slots, Simulation sim, int player, bool big, float now)
        {
            for (var i = 0; i < 4; i++)
            {
                var stat = slots.ReadStat(ids[i], sim, player);
                bars[i].gameObject.SetActive(stat.HasValue || i == 3);
                if (stat.HasValue) { bars[i].Set(stat.Value.value, stat.Value.max); juice.Set(i, stat.Value.value, stat.Value.max, now); }
                else if (i == 3) bars[i].Set(0, 1, "0");   // XP: the levels feature is not in the game yet
            }
            var lv = slots.ReadStat(HudSlots.Level, sim, player);
            level.Text = lv.HasValue ? ((int)lv.Value.value).ToString() : "1";
            var lode = slots.ReadStat(HudSlots.Lode, sim, player);
            var text = Parts.Spaced(lode.HasValue ? juice.Lode((long)lode.Value.value, now, LodeStat) : 0);   // no lode yet (the purse is made in the first tick): nothing to judge a change by
            if (text != shownLode)
            {
                shownLode = text;
                int z = big ? 2 : 1, h = big ? 26 : 16, w = PixelFont.Width(PixelFont.Normalize(text), z) + (int)(h * 1.9f);
                lodePlate.sizeDelta = new Vector2(w, h);
                juice.SetStart(LodeStat, lodePlate.anchoredPosition.x + w + 4 * z);
                lodeText.MoveTo(w - h / 2 - 1, (h - 7 * z) / 2f);
                lodeText.Text = text;
            }
            lodeText.Color = juice.Tint(LodeStat, now, Palette.LodeText);
            var am = slots.ReadStat(HudSlots.Antimatter, sim, player);
            var amNow = Parts.Spaced(am.HasValue ? (long)am.Value.value : 0);
            if (amNow != shownAm)
            {
                shownAm = amNow;
                int z = big ? 2 : 1, h = big ? 26 : 16, w = PixelFont.Width(PixelFont.Normalize(amNow), z) + (int)(h * 1.9f);
                amPlate.sizeDelta = new Vector2(w, h);
                amText.MoveTo(w - h / 2 - 1, (h - 7 * z) / 2f);
                amText.Text = amNow;
            }
            for (var i = 0; i < lines.Count; i++) lines[i].Text = slots.ReadLine(i, sim, player) ?? "";
            juice.Update(now);
        }
    }
}
