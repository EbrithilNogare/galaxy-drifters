using System;
using GD.Features.Lab.Sim;
using GD.UI;
using UnityEngine;
using UnityEngine.UI;

namespace GD.Features.Lab.View
{
    /// <summary>The rows the tabs share: a card that can be pressed, and the upgrade card of a part (a collector, or the crafter, the desk, the rack, the store): the next level, what it brings, what it costs, the level it needs, the time, and Upgrade.</summary>
    public sealed partial class LabScreen
    {
        static void Clickable(Image card, Action press)
        {
            card.raycastTarget = true;
            card.gameObject.AddComponent<LabClick>().Do = press;
        }

        /// <summary>The upgrade card of a part at <paramref name="y"/> in <paramref name="parent"/>; returns its height. The Sim refuses what cannot be done (another upgrade runs, not enough gas or coins, the level) and the strip says why.</summary>
        int UpgradeCard(LabRoom room, Transform parent, int y, int part)
        {
            var plan = room.Plan;
            var level = room.Level[part];
            var id = plan.PartId(part);
            var top = level >= plan.MaxLevel;
            int lines = top ? 1 : part < plan.Gases ? 4 : 3, bw = big ? 130 : 76;
            var height = Mathf.Max(lines * Line + 10, btn + 8);
            var card = Card(parent, y, height, chosen == id);
            Clickable(card, () => Pick(id));
            Txt(card.transform, plan.PartName(part) + " " + level + (top ? ", the top level" : " to " + (level + 1)), 8, 5, Palette.White);
            if (top) return height;
            var to = level + 1;
            var step = to - 2;
            var ly = 5 + Line;
            if (part < plan.Gases)
            {
                Txt(card.transform, "+" + LabText.PerHour(room, part, to) + " an hour, tank " + plan.Tank[part][to - 1], 8, ly, Palette.Dim);
                ly += Line;
            }
            Txt(card.transform, LabText.Cost(room, part), 8, ly, Palette.CoinText);
            ly += Line;
            var low = PlayerLevel() < plan.UpLevel[step];
            Txt(card.transform, "Needs level " + plan.UpLevel[step] + "   " + LabText.Time(room.UpgradeTicks(to)), 8, ly, low ? Palette.Bad : Palette.Dim);
            Kit.Button(card.transform, rw - bw - 6, (height - btn) / 2, bw, btn, "Upgrade", () => Send(LabFeature.UpgradeOf(id)), z);
            return height;
        }
    }
}
