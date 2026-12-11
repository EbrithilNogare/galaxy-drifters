using System;
using System.Collections.Generic;
using GD.Features.Lab.Sim;
using GD.UI;
using UnityEngine;
using UnityEngine.UI;

namespace GD.Features.Lab.View
{
    /// <summary>The rows the tabs share: a card that can be pressed, text measured with the font and wrapped, and the upgrade card of a part (a collector, or the crafter, the desk, the rack, the store): the next level, what it brings,
    /// what it costs, the level it needs, the time, and Upgrade. Every line is measured with <see cref="PixelFont.Width"/> and wrapped to the room left of the button, so on a phone (text size 2) nothing runs under it.</summary>
    public sealed partial class LabScreen
    {
        static void Clickable(Image card, Action press)
        {
            card.raycastTarget = true;
            card.gameObject.AddComponent<LabClick>().Do = press;
        }

        /// <summary>The words of a text in lines no wider than <paramref name="width"/> art pixels at text size <paramref name="size"/> (a word wider than that has a line of its own).</summary>
        List<string> Wrap(string text, int width, int size)
        {
            var lines = new List<string>();
            var line = "";
            foreach (var word in text.Split(' '))
            {
                if (word.Length == 0) continue;
                var next = line.Length == 0 ? word : line + " " + word;
                if (line.Length > 0 && PixelFont.Width(PixelFont.Normalize(next), size) > width) { lines.Add(line); next = word; }
                line = next;
            }
            if (line.Length > 0) lines.Add(line);
            return lines;
        }

        /// <summary>A text shortened with a full stop until it is at most <paramref name="width"/> wide at the screen's text size.</summary>
        string Short(string text, int width, int size)
        {
            while (text.Length > 3 && PixelFont.Width(PixelFont.Normalize(text), size) > width) text = text.Substring(0, text.Length - 2) + ".";
            return text;
        }

        /// <summary>The lines of a card's text at one text size, each with its colour: gathered first, so the card's height is known before it is drawn.</summary>
        sealed class Lines
        {
            public readonly int Size;
            public readonly List<(string text, Color32 colour)> Items = new List<(string, Color32)>();
            public Lines(int size) { Size = size; }
            public void Add(string text, Color32 colour) => Items.Add((text, colour));
        }

        /// <summary>Draws the lines wrapped to <paramref name="width"/> from (x, y); returns the y under the last one.</summary>
        int Draw(Transform parent, Lines lines, int x, int y, int width)
        {
            foreach (var (text, colour) in lines.Items)
                foreach (var line in Wrap(text, width, lines.Size))
                {
                    Kit.Text(parent, line, x, y, colour, lines.Size);
                    y += 11 * lines.Size;
                }
            return y;
        }

        /// <summary>How many art pixels the lines take once wrapped to <paramref name="width"/>.</summary>
        int Height(Lines lines, int width)
        {
            var n = 0;
            foreach (var (text, _) in lines.Items) n += Wrap(text, width, lines.Size).Count;
            return n * 11 * lines.Size;
        }

        // ---- the upgrade card of a part

        int UpgradeButtonWidth => big ? 130 : 76;

        Lines UpgradeText(LabRoom room, int part, int size)
        {
            var plan = room.Plan;
            var level = room.Level[part];
            var top = level >= plan.MaxLevel;
            var lines = new Lines(size);
            lines.Add(plan.PartName(part) + " " + level + (top ? ", the top level" : " to " + (level + 1)), Palette.White);
            if (top) return lines;
            var to = level + 1;
            var step = to - 2;
            if (part < plan.Gases) lines.Add("+" + LabText.PerHour(room, part, to) + " an hour, tank " + plan.Tank[part][to - 1], Palette.Dim);
            lines.Add(LabText.Cost(room, part), Palette.CoinText);
            lines.Add("Needs level " + plan.UpLevel[step] + ", takes " + LabText.Time(room.UpgradeTicks(to)), PlayerLevel() < plan.UpLevel[step] ? Palette.Bad : Palette.Dim);
            return lines;
        }

        /// <summary>The room a card's text has: the width of the card less the Upgrade button (a top level part has no button).</summary>
        int UpgradeWidth(LabRoom room, int part) => room.Level[part] >= room.Plan.MaxLevel ? rw - 16 : rw - UpgradeButtonWidth - 20;

        /// <summary>The height of the upgrade card of a part at text size <paramref name="size"/> (0: the screen's): the Collect tab keeps the chosen collector's card under its list, so it needs the height first.</summary>
        int UpgradeHeight(LabRoom room, int part, int size = 0)
        {
            var top = room.Level[part] >= room.Plan.MaxLevel;
            return Mathf.Max(Height(UpgradeText(room, part, size == 0 ? z : size), UpgradeWidth(room, part)) + 10, top ? 0 : btn + 8);
        }

        /// <summary>The upgrade card of a part at <paramref name="y"/> in <paramref name="parent"/>; returns its height. The Sim refuses what cannot be done (another upgrade runs, not enough gas or coins, the level) and the strip says why.</summary>
        int UpgradeCard(LabRoom room, Transform parent, int y, int part, int size = 0)
        {
            var id = room.Plan.PartId(part);
            var top = room.Level[part] >= room.Plan.MaxLevel;
            var height = UpgradeHeight(room, part, size);
            var card = Card(parent, y, height, chosen == id);
            Clickable(card, () => Pick(id));
            Draw(card.transform, UpgradeText(room, part, size == 0 ? z : size), 8, 5, UpgradeWidth(room, part));
            if (!top) Kit.Button(card.transform, rw - UpgradeButtonWidth - 6, (height - btn) / 2, UpgradeButtonWidth, btn, "Upgrade", () => Send(LabFeature.UpgradeOf(id)), z);
            return height;
        }
    }
}
