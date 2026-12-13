using System.Collections.Generic;
using GD.Core.Sim;
using GD.Core.View;
using GD.UI;
using UnityEngine;

namespace GD.Features.Hud.View
{
    /// <summary>The top left (docs/design-system.md → The look): a glass panel with the level's ring on the left and four thin bars, hull, shield, cargo and XP, each with its name and
    /// "value/max"; Lode and Antimatter under the panel, each with its picture; then the features' small lines (the mission tracked). Every number is read from <see cref="HudSlots"/>;
    /// a bar nobody provides is not drawn (its feature is not in the game). Level, XP and Lode show 1, 0 and 0 until their features put a number there. Taps on it do nothing and never fly the ship.</summary>
    sealed class StatusPanel
    {
        public const int X = 8, Y = 8;

        readonly string[] ids = { HudSlots.Hp, HudSlots.Shield, HudSlots.Cargo, HudSlots.Xp };
        readonly UiBar[] bars = new UiBar[4];
        readonly List<UiText> lines = new List<UiText>();
        LevelBadge level;
        UiText lodeText, amText;
        float lodeX;
        string shownLode, shownAm;
        readonly StatusJuice juice = new StatusJuice(5);
        const int LodeStat = 4;

        /// <summary>The size of the part that catches presses.</summary>
        public static (int w, int h) Area(bool big) => big ? (Width(big) + 2 * X, 160) : (Width(big) + 2 * X, 110);

        static int Width(bool big) => big ? 380 : 250;
        static int Height(bool big) => big ? 100 : 66;

        public bool BarShown(int i) => bars[i].gameObject.activeSelf;

        public static StatusPanel Build(UiRoot root, HudSlots slots)
        {
            var self = new StatusPanel();
            bool big = root.Big;
            float zf = big ? 1.6f : 1f;
            int w = Width(big), h = Height(big), pad = big ? 9 : 6, bd = LevelBadge.Width(big);
            var a = Area(big);
            Parts.Catcher(root.Art, 0, 0, a.w, a.h);
            Kit.Card(root.Art, X, Y, w, h, 6, FrameStyle.Glass);
            Kit.Rule(root.Art, X + 10, Y, w - 20, .9f);   // the light strip on the glass's top edge
            self.level = LevelBadge.Build(root.Art, X + pad, Y + (h - bd) / 2f, big);
            var labels = new[] { "HP", "Shield", "Cargo", "XP" };
            var kinds = new[] { BarKind.Hp, BarKind.Shield, BarKind.Cargo, BarKind.Xp };
            int bx = X + pad + bd + pad, bw = X + w - pad - bx, row = (h - 2 * pad) / 4, rh = Mathf.RoundToInt(UiFont.Cap * zf) + 2;
            for (var i = 0; i < 4; i++)
            {
                int by = Y + pad + i * row + (row - rh) / 2;
                self.bars[i] = Kit.Bar(root.Art, bx, by, bw, rh, kinds[i], labels[i], zf, Mathf.RoundToInt(44 * zf), Mathf.RoundToInt(64 * zf));
                if (i < 2) self.juice.AddCalm(i, self.bars[i], i == 0);   // HP and the shield: only the bar moves (the shield's own recharge is no news)
                else self.juice.Add(i, Rules[i], self.bars[i].Track, root.Art, X + w + 4 * zf, by, zf);
            }
            float my = Y + h + 8 * zf, ic = 16 * zf;
            Kit.Card(root.Art, X, my - 4 * zf, 180 * zf, ic + 8 * zf, 4, FrameStyle.Glass);   // the currencies on their own strip of glass: readable over the Sun and the station
            Kit.Icon(root.Art, "Lode", X + 4 + ic / 2f, my + ic / 2f, ic / 24f);
            self.lodeX = X + 6 + ic;
            self.lodeText = Kit.Text(root.Art, "0", self.lodeX, my + (ic - UiFont.Cap * zf) / 2f, Palette.LodeText, zf, 0, TextLook.Rim);
            self.juice.Add(LodeStat, Rules[LodeStat], null, root.Art, X + 6 + ic + 70 * zf, my, zf);
            float ax = X + 100 * zf;
            Kit.Icon(root.Art, "Antimatter", ax + ic / 2f, my + ic / 2f, ic / 24f);
            self.amText = Kit.Text(root.Art, "0", ax + ic + 2, my + (ic - UiFont.Cap * zf) / 2f, Palette.AntimatterText, zf, 0, TextLook.Rim);
            for (var i = 0; i < slots.LineCount; i++)
                self.lines.Add(Kit.Text(root.Art, "", X + 4, my + ic + 12 * zf + i * 12 * zf, Palette.Text, zf, 0, TextLook.Rim));   // with a rim: it sits over pale stations too
            self.shownLode = null;
            self.shownAm = null;
            return self;
        }

        /// <summary>What news each stat gives and in which colour: cargo and lode both ways, XP only when it grows (HP and the shield are calm: their bar alone shows it).</summary>
        static readonly StatusJuice.Rule[] Rules =
        {
            new StatusJuice.Rule(true, true, Palette.Good, Palette.Bad),
            new StatusJuice.Rule(false, true, Palette.Good, Palette.Hex("#8cd2ff")),
            new StatusJuice.Rule(true, true, Palette.Hex("#ffd07a"), Palette.Menu),
            new StatusJuice.Rule(true, false, Palette.Hex("#cfb6ff"), Palette.Dim),
            new StatusJuice.Rule(true, true, Palette.LodeText, Palette.Bad),
        };

        public bool Flashing(int stat) => juice.Flashing(stat);
        public string Floater(int stat) => juice.FloaterText(stat);

        /// <param name="now">The clock of the animations, in seconds (the HUD's real time; a picture gives its own).</param>
        public void Draw(HudSlots slots, Simulation sim, int player, bool big, float now)
        {
            (float value, float max)? xp = null;
            for (var i = 0; i < 4; i++)
            {
                var stat = slots.ReadStat(ids[i], sim, player);
                bars[i].gameObject.SetActive(stat.HasValue || i == 3);
                if (stat.HasValue)
                {
                    var full = i == 2 && stat.Value.max > 0 && stat.Value.value >= stat.Value.max;   // a full hold says so: the next rock would be refused
                    bars[i].Set(stat.Value.value, stat.Value.max, full ? "FULL" : null);
                    if (i == 2) bars[i].ValueColor = full ? Palette.Bad : Palette.Text;
                    juice.Set(i, stat.Value.value, stat.Value.max, now);
                }
                else if (i == 3) bars[i].Set(0, 1, "0");   // XP: the levels feature is not in the game yet
                if (i == 3) xp = stat;
            }
            var lv = slots.ReadStat(HudSlots.Level, sim, player);
            level.Set(lv.HasValue ? (int)lv.Value.value : 1, xp?.value ?? 0, xp?.max ?? 1);
            var lode = slots.ReadStat(HudSlots.Lode, sim, player);
            var text = Parts.Spaced(lode.HasValue ? juice.Lode((long)lode.Value.value, now, LodeStat) : 0);   // no lode yet (the purse is made in the first tick): nothing to judge a change by
            if (text != shownLode)
            {
                shownLode = text;
                lodeText.Text = text;
                juice.SetStart(LodeStat, lodeX + lodeText.Width + 6);
            }
            lodeText.Color = juice.Tint(LodeStat, now, Palette.LodeText);
            var am = slots.ReadStat(HudSlots.Antimatter, sim, player);
            var amNow = Parts.Spaced(am.HasValue ? (long)am.Value.value : 0);
            if (amNow != shownAm) { shownAm = amNow; amText.Text = amNow; }
            for (var i = 0; i < lines.Count; i++) lines[i].Text = slots.ReadLine(i, sim, player) ?? "";
            juice.Update(now);
        }
    }
}
