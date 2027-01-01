using System.Collections.Generic;
using GD.Core.Sim;
using GD.Core.View;
using GD.UI;
using UnityEngine;
using UnityEngine.UI;

namespace GD.Features.Hud.View
{
    /// <summary>The top left (docs/design-system.md → The look): a glass panel with the level's hexagon on the left (its rank, and the XP along its edge) and a row for each of HP, shield, energy and cargo:
    /// the stat's icon and a slanted bar with "value/max" inside, the slashes in one column (<see cref="UiStatRow"/>; the user's round 3 picks). A hit flashes the bar's edge and leaves a pale lag that drains,
    /// HP growing back runs chevrons and a soft light through it, a full hold turns the cargo row amber with hazard stripes; no number ever jumps. Lode and Antimatter under the panel, each with its picture;
    /// then the features' small lines (the mission tracked). Every number is read from <see cref="HudSlots"/>; a row nobody provides is left out and the others close up (its feature is not in the game).
    /// Level and Lode show 1 and 0 until their features put a number there. The badge and the cargo row are keys (<see cref="HudSlots.LevelPress"/>, <see cref="HudSlots.CargoPress"/>); other taps on it do nothing and never fly the ship.</summary>
    sealed class StatusPanel
    {
        /// <summary>How far it stands from the top and from the left edge of the glass, the same on both sides; on a phone its corner is cut so far that the screen's round corner takes nothing.</summary>
        public static int Edge(bool big) => big ? 10 : 8;
        public const int Rows = 4;

        readonly string[] ids = { HudSlots.Hp, HudSlots.Shield, HudSlots.Energy, HudSlots.Cargo };
        readonly UiStatRow[] rows = new UiStatRow[Rows];
        readonly List<UiText> lines = new List<UiText>();
        LevelBadge level;
        UiText lodeText, amText;
        Image cargoGlow;
        float lodeX, rowsTop, rowStep, lineSize;
        string[] measured;
        float[] wide, tops;
        int shownMask = -1;
        string shownLode, shownAm;
        readonly StatusJuice juice = new StatusJuice(6);
        const int LodeStat = 4, AmStat = 5;
        float amX;

        /// <summary>The size of the part that catches presses.</summary>
        public static (int w, int h) Area(bool big) => big ? (Width(big) + 2 * Edge(big), 170) : (Width(big) + 2 * Edge(big), 124);

        static int RowW(bool big) => big ? 175 : 158;
        static int Pad(bool big) => big ? 10 : 7;
        static int Width(bool big) => Pad(big) * 2 + LevelBadge.Width(big) + (big ? 12 : 8) + RowW(big);
        static int Height(bool big) => LevelBadge.Height(big) + 2 * (big ? 8 : 6);

        public bool BarShown(int i) => rows[i].gameObject.activeSelf;
        public UiStatRow Row(int i) => rows[i];
        public LevelBadge Badge => level;

        /// <summary>Its left edge in the safe area: as far from the glass's left edge as from its top one, past the safe area's own distance (a cut-out is mostly in the middle of the short side, far below), unless the cut-out is in this very corner.</summary>
        public static int Left(UiRoot root)
        {
            var edge = Edge(root.Big);
            if (root.InsetLeft <= 0 || root.CornerCut) return edge;
            return Mathf.Min(edge, edge + root.InsetTop - root.InsetLeft);
        }

        public static StatusPanel Build(UiRoot root, HudSlots slots)
        {
            var self = new StatusPanel();
            bool big = root.Big;
            float zf = big ? 1.6f : 1f;
            int w = Width(big), h = Height(big), pad = Pad(big), bd = LevelBadge.Width(big);
            int Y = Edge(big), X = Left(root);
            slots.StatusLeft = X; slots.StatusRight = X + w;
            var a = Area(big);
            Parts.Catcher(root.Art, X - Edge(big), 0, a.w, a.h);
            Kit.Notch(root.Art, X, Y, w, h, Frames.NotchSmall, FrameStyle.Glass);   // the notched outline (decisions 2026-12-20); its top edge is the light strip
            self.level = LevelBadge.Build(root.Art, X + pad, Y + (h - LevelBadge.Height(big)) / 2f, big);
            if (slots.LevelPress != null) self.level.Press(() => slots.LevelPress());
            var icons = new[] { "Hp", "Shield", "Energy", "Cargo" };
            var kinds = new[] { BarKind.Hp, BarKind.Shield, BarKind.Energy, BarKind.Cargo };
            int rx = X + pad + bd + (big ? 12 : 8), rh = Mathf.RoundToInt(14 * zf), barH = Mathf.RoundToInt(9 * zf);
            self.rowStep = (h - 2 * pad) / (float)Rows;
            self.rowsTop = Y + pad + (self.rowStep - rh) / 2f;
            var numbers = UiFont.WidthUnits("/00000", .8f * zf) + Mathf.RoundToInt(2 * zf);
            for (var i = 0; i < Rows; i++)
                self.rows[i] = Kit.StatRow(root.Art, rx, self.rowsTop + i * self.rowStep, RowW(big), rh, barH, icons[i], Palette.Of(kinds[i]), .8f * zf, numbers,
                    hits: i < 2, repairs: i == 0 || i == 3, fills: i == 3);   // HP and the shield show hits; HP a repair and the hold a pickup (the shield's own recharge is no news); the hold its fullness
            if (slots.CargoPress != null) self.cargoGlow = CargoKey(self.rows[3].transform, RowW(big), rh, Mathf.Max(rh + 6, big ? slots.TapMin : 0), () => slots.CargoPress());
            float my = Y + h + (big ? 6 : 8) * zf, ic = (big ? 14 : 16) * zf;
            Kit.Cut(root.Art, X, my - 4 * zf, big ? w : 180, ic + 8 * zf, 4, FrameStyle.Glass);   // the currencies on their own strip of glass: readable over the Sun and the station
            slots.StatusBottom = my + ic + 4 * zf;
            Kit.Icon(root.Art, "Lode", X + 4 + ic / 2f, my + ic / 2f, ic / 24f);
            self.lodeX = X + 6 + ic;
            self.lodeText = Kit.Text(root.Art, "0", self.lodeX, my + (ic - UiFont.Cap * zf) / 2f, Palette.LodeText, zf, 0, TextLook.Rim);
            self.juice.Add(LodeStat, new StatusJuice.Rule(true, true, Palette.LodeText, Palette.Bad), null, root.Art, X + 6 + ic + 70 * zf, my, zf);
            float ax = X + 100 * zf;
            Kit.Icon(root.Art, "Antimatter", ax + ic / 2f, my + ic / 2f, ic / 24f);
            self.amX = ax + ic + 2;
            self.juice.Add(AmStat, new StatusJuice.Rule(true, true, Palette.AntimatterText, Palette.Bad), null, root.Art, self.amX + 20 * zf, my, zf);
            self.amText = Kit.Text(root.Art, "0", self.amX, my + (ic - UiFont.Cap * zf) / 2f, Palette.AntimatterText, zf, 0, TextLook.Rim);
            var ly = my + ic + (big ? 9 : 12) * zf;
            self.lineSize = zf;
            self.measured = new string[slots.LineCount];
            self.wide = new float[slots.LineCount];
            self.tops = new float[slots.LineCount];
            for (var i = 0; i < slots.LineCount; i++)
            {
                var detail = slots.IsDetail(i);
                if (i > 0) ly += (detail ? 10 : 12) * zf;
                self.tops[i] = ly;
                self.lines.Add(Kit.Text(root.Art, "", X + 4, ly, detail ? Palette.Menu : Palette.Text, zf, 0, TextLook.Rim));   // with a rim: it sits over pale stations too
            }
            slots.LinesBottom = slots.LineCount > 0 ? ly + UiFont.Cap * zf : my + ic + 4 * zf;   // for a feature's card under the lines (Missions' Earth Control)
            self.shownLode = null;
            self.shownAm = null;
            return self;
        }

        /// <summary>The cargo row as a key, a finger high on a phone (the rows round it are no keys), with a soft light while its window is open.</summary>
        static Image CargoKey(Transform row, int w, int rowH, int h, UnityEngine.Events.UnityAction click)
        {
            var glow = Kit.Cut(row, -3, -1, w + 6, rowH + 2, 4, new FrameStyle(Palette.A(Palette.Chosen, .8f), Palette.A(Palette.Chosen, .14f)));
            glow.raycastTarget = false; glow.enabled = false;
            glow.transform.SetAsFirstSibling();
            var area = Parts.Catcher(row, 0, (rowH - h) / 2, w, h);
            area.name = "Cargo key";
            var key = area.gameObject.AddComponent<Button>();
            key.transition = Selectable.Transition.None;
            key.navigation = new Navigation { mode = Navigation.Mode.None };
            key.onClick.AddListener(click);
            return glow;
        }

        /// <summary>What the block and the lines under it cover, in the HUD's units: the panel with its currencies, and each line that says something, as long as its words.</summary>
        public void Cover(HudSlots slots, List<Rect> into)
        {
            var top = Edge(true);
            into.Add(new Rect(slots.StatusLeft, top, slots.StatusRight - slots.StatusLeft, slots.StatusBottom - top));
            for (var i = 0; i < lines.Count; i++)
            {
                var words = lines[i].Text;
                if (string.IsNullOrEmpty(words)) continue;
                if (words != measured[i]) { measured[i] = words; wide[i] = UiFont.Width(words, lineSize); }   // measured once per text: this runs every frame
                into.Add(new Rect(slots.StatusLeft + 4, tops[i], wide[i], UiFont.Cap * lineSize));
            }
        }

        public bool Flashing(int stat) => stat < Rows ? rows[stat].Flashing : juice.Flashing(stat);
        public string Floater(int stat) => juice.FloaterText(stat);
        /// <summary>The Lode and the Antimatter as they stand there now.</summary>
        public (string lode, string antimatter) Money => (shownLode, shownAm);

        /// <param name="now">The clock of the animations, in seconds (the HUD's real time; a picture gives its own).</param>
        public void Draw(HudSlots slots, Simulation sim, int player, bool big, float now)
        {
            var mask = 0;
            for (var i = 0; i < Rows; i++)
            {
                var stat = slots.ReadStat(ids[i], sim, player);
                if (!stat.HasValue) continue;
                mask |= 1 << i;
                rows[i].Halted = slots.IsHalted(ids[i], sim, player);
                rows[i].Set(stat.Value.value, stat.Value.max, now);
            }
            if (mask != shownMask) Arrange(mask);
            var xp = slots.ReadStat(HudSlots.Xp, sim, player);
            var lv = slots.ReadStat(HudSlots.Level, sim, player);
            var n = lv.HasValue ? (int)lv.Value.value : 1;
            level.Set(n, xp?.value ?? 0, xp?.max ?? 1, slots.Rank?.Invoke(n));
            level.Light(slots.LevelOpen);
            if (cargoGlow && cargoGlow.enabled != slots.CargoOpen) cargoGlow.enabled = slots.CargoOpen;
            var lode = slots.ReadAmount(HudSlots.Lode, sim, player);
            var text = UiWords.Spaced(lode.HasValue ? juice.Lode(lode.Value, now, LodeStat) : 0);   // no lode yet (the purse is made in the first tick): nothing to judge a change by
            if (text != shownLode)
            {
                shownLode = text;
                lodeText.Text = text;
                juice.SetStart(LodeStat, lodeX + lodeText.Width + 6);
            }
            lodeText.Color = juice.Tint(LodeStat, now, Palette.LodeText);
            var am = slots.ReadAmount(HudSlots.Antimatter, sim, player);
            var amNow = UiWords.Spaced(am ?? 0);
            juice.Set(AmStat, am ?? 0, 0f, now);   // a gain floats beside it, as the Lode's does
            if (amNow != shownAm)
            {
                shownAm = amNow;
                amText.Text = amNow;
                juice.SetStart(AmStat, amX + amText.Width + 6);
            }
            amText.Color = juice.Tint(AmStat, now, Palette.AntimatterText);
            for (var i = 0; i < lines.Count; i++) lines[i].Text = slots.ReadLine(i, sim, player) ?? "";
            juice.Update(now);
        }

        /// <summary>The rows that have a number, top down with no gap, in the middle of the panel.</summary>
        void Arrange(int mask)
        {
            shownMask = mask;
            int count = 0;
            for (var i = 0; i < Rows; i++) if ((mask & 1 << i) != 0) count++;
            var k = 0;
            for (var i = 0; i < Rows; i++)
            {
                var on = (mask & 1 << i) != 0;
                rows[i].gameObject.SetActive(on);
                if (!on) continue;
                var rt = (RectTransform)rows[i].transform;
                rt.anchoredPosition = new Vector2(rt.anchoredPosition.x, -(rowsTop + (k++ + (Rows - count) / 2f) * rowStep));
            }
        }
    }
}
