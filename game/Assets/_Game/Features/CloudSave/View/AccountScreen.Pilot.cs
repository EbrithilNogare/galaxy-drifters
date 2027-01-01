using System;
using System.Collections.Generic;
using GD.Core.View;
using GD.UI;
using UnityEngine;
using UnityEngine.UI;

namespace GD.Features.CloudSave.View
{
    /// <summary>The pilot's card on the Account screen's home page (the user's pick "Three groups", card #488): the rank star, who this is and whether the game is safe in the cloud (green: a copy, amber: none), the level with
    /// the way to the next one, and under them the numbers the features put on <see cref="HudSlots.Facts"/> in three groups, each with its icon. The numbers follow the game while the page is open.</summary>
    public sealed partial class AccountScreen
    {
        ViewContext view;
        readonly List<(UiText text, PilotFact fact)> facts = new List<(UiText, PilotFact)>();
        static readonly PilotGroup[] Groups = (PilotGroup[])Enum.GetValues(typeof(PilotGroup));

        int HeadHigh => big ? 52 : 46;
        int HeadUnder => big ? 5 : 10;
        int RowHigh => big ? 32 : 25;
        int GroupTop => big ? 27 : 19;     // the group's name over its rows
        int GroupFoot => big ? 2 : 6;
        int MessageGap => big ? 5 : 8;

        int GroupRows
        {
            get
            {
                var most = 0;
                foreach (var g in Groups) { var n = 0; foreach (var f in view.Hud.Facts) if (f.Group == g) n++; most = Mathf.Max(most, n); }
                return most;
            }
        }

        int PilotHeight => HeadHigh + HeadUnder + GroupTop + GroupRows * RowHigh + GroupFoot;

        void PilotCard(string who, int y)
        {
            Head(who, y);
            var gap = 5 * z;
            var wide = (w - (Groups.Length - 1) * gap) / Groups.Length;
            for (var i = 0; i < Groups.Length; i++) Group(Groups[i], i * (wide + gap), y + HeadHigh + HeadUnder, wide, PilotHeight - HeadHigh - HeadUnder);
        }

        void Head(string who, int y)
        {
            var level = view.Driver.Sim == null ? null : view.Hud.ReadStat(HudSlots.Level, view.Driver.Sim, view.Player);
            var xp = view.Driver.Sim == null ? null : view.Hud.ReadStat(HudSlots.Xp, view.Driver.Sim, view.Player);
            var now = level.HasValue ? Mathf.RoundToInt(level.Value.value) : 1;
            var rank = view.Hud.Rank?.Invoke(now);
            if (rank.HasValue)
            {
                var badge = Kit.Rect("Rank", root, 0, y, HeadHigh, HeadHigh);
                rank.Value.Draw(RankStar.Build(badge, HeadHigh / 2f, HeadHigh / 2f, HeadHigh * 1.8f, big ? 12 : 9));
            }
            // the level at the right
            float levelSize = big ? 2.4f : 1.7f, nameSize = big ? 2f : 1.1f, side = big ? 290 : 190;
            var words = "Level " + now;
            var name = rank?.Name ?? "";
            var nameWide = UiFont.Width(name, nameSize);
            float barHigh = 3 * z, block = UiFont.Cap * levelSize + 5 * z + barHigh, top = y + (HeadHigh - block) / 2f;
            Kit.Text(root, words, w - nameWide - 4 * z, top, Palette.White, levelSize, 1f);
            if (rank.HasValue) Kit.Text(root, name, w, top + UiFont.Cap * (levelSize - nameSize), rank.Value.Color, nameSize, 1f);
            float barTop = top + UiFont.Cap * levelSize + 5 * z;
            Fill("Way", w - side, barTop, side, barHigh, Palette.A(Palette.Holo, .22f));
            var way = xp.HasValue && xp.Value.max > 0f ? Mathf.Clamp01(xp.Value.value / xp.Value.max) : 0f;
            if (way > 0f) Fill("Done", w - side, barTop, side * way, barHigh, Palette.Holo);
            var door = Door(y, w - side - 8 * z);
            // who, and the save
            float x = HeadHigh + 6 * z, room = door - x - 8 * z, lineSize = big ? 2f : 1.1f;
            var size = Mathf.Min(big ? 3f : 2.2f, room / Mathf.Max(1f, UiFont.Width(who, 1f)));
            top = y + (HeadHigh - UiFont.Cap * (size + lineSize) - 5 * z) / 2f;
            var whoText = Kit.Text(root, "", x, top, Palette.White, size);
            whoText.Written = shownSignedIn;   // the nickname as its owner wrote it
            whoText.Text = who;
            time = Kit.Text(root, "", x, top + UiFont.Cap * size + 5 * z, Palette.Amber, lineSize);
            ShowTime(TimeLine());
        }

        /// <summary>The key to the screen a feature put on <see cref="HudSlots.Door"/> (the achievements), its right edge at <paramref name="right"/>: its name and a few words of its own. Returns its left edge.</summary>
        float Door(int y, float right)
        {
            if (!(view.Hud.Door is { } to) || view.Hud.ScreenOf(to.Screen) == null) return right;
            float label = big ? 2f : 1f, number = big ? 2.2f : 1.4f, icon = big ? 34f : 22f;
            var said = view.Driver.Sim == null ? "" : to.Read(view.Driver.Sim, view.Player);
            int wide = Mathf.CeilToInt(icon + 3 * 5 * z + Mathf.Max(UiFont.Width(to.Label, label), UiFont.Width(said, number))), high = big ? Mathf.Max(HeadHigh, tapMin) : HeadHigh - 6;   // on a phone a finger high, a little more than the head
            var left = Mathf.Floor(right - wide);
            var key = Kit.Button(root, left, Mathf.Max(0, y + (HeadHigh - high) / 2), wide, high, "", () => ScreenRemote.Open?.Invoke(to.Screen, -1f, null), z);
            key.name = "Door " + to.Screen;
            Kit.Icon(key.transform, to.Icon, 5 * z + icon / 2f, high / 2f, icon / Icons.Size);
            float x = icon + 10 * z, block = UiFont.Cap * (label + number) + 5 * z, top = (high - block) / 2f;
            Kit.Text(key.transform, to.Label, x, top, Palette.Menu, label);
            Kit.Text(key.transform, said, x, top + UiFont.Cap * label + 5 * z, Palette.White, number);
            return left;
        }

        /// <summary>The line about the cloud copy: green when there is one, else amber.</summary>
        void ShowTime(string line)
        {
            time.Text = shownTime = line;
            time.Color = line.StartsWith(CopyLine, StringComparison.Ordinal) ? Palette.Good : Palette.Amber;
        }

        void Group(PilotGroup group, int x, int y, int wide, int high)
        {
            Fill("Group", x, y, wide, high, Palette.Hex("#0a1c27"));
            float pad = 7 * z, small = big ? 2f : 1.1f, value = big ? 2.2f : 1.5f, icon = RowHigh * .82f;
            Kit.Text(root, group.ToString(), x + pad, y + (GroupTop - UiFont.Cap * small) / 2f + 1, Palette.Label, small);
            var row = 0;
            foreach (var fact in view.Hud.Facts)
            {
                if (fact.Group != group) continue;
                float top = y + GroupTop + row++ * RowHigh, middle = top + RowHigh / 2f;
                Kit.Rule(root, x + pad, top, wide - 2 * pad, .25f);
                Kit.Icon(root, fact.Icon, x + pad + icon / 2f, middle, icon / Icons.Size);
                Kit.Text(root, fact.Label, x + pad + icon + 3 * z, middle - UiFont.Cap * small / 2f, Palette.Dim, small);
                facts.Add((Kit.Text(root, Read(fact), x + wide - pad, middle - UiFont.Cap * value / 2f, Palette.White, value, 1f), fact));
            }
        }

        void Fill(string name, float x, float y, float wide, float high, Color32 colour)
        {
            var image = Kit.Rect(name, root, x, y, wide, high).gameObject.AddComponent<Image>();
            image.color = colour;
            image.raycastTarget = false;
        }

        string Read(PilotFact fact) => view.Driver.Sim == null ? "" : fact.Read(view.Driver.Sim, view.Player);

        void RefreshFacts() { foreach (var (text, fact) in facts) if (text) text.Text = Read(fact); }
    }
}
