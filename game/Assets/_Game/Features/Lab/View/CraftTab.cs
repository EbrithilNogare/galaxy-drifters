using GD.Features.Lab.Sim;
using GD.UI;
using UnityEngine;

namespace GD.Features.Lab.View
{
    /// <summary>The Craft tab: the recipes with their gas costs and time, an amount (- and +) and Add to queue (it sends <see cref="LabFeature.Craft"/> once for every item; the Sim refuses what does not fit and says why), the queue with
    /// the progress of the job that crafts and an X on every job (<see cref="LabFeature.Unqueue"/>: its gas comes back), then the upgrades of the crafter, the queue rack and the cell store.</summary>
    public sealed partial class LabScreen
    {
        int[] amounts;

        void Again() { ui++; Build(); }

        int CraftTab(LabRoom room, Transform parent)
        {
            var plan = room.Plan;
            if (amounts == null || amounts.Length != plan.Recipes) { amounts = new int[plan.Recipes]; for (var i = 0; i < amounts.Length; i++) amounts[i] = 1; }
            var y = 0;
            for (var r = 0; r < plan.Recipes; r++) y += RecipeCard(room, parent, y, r) + 4;
            y += Header(parent, y, "Queue " + room.QueueCount + "/" + room.Slots);
            if (room.QueueCount == 0) { Txt(parent, "Nothing is queued.", 8, y, Palette.Dim); y += Line + 4; }
            for (var i = 0; i < room.QueueCount; i++) y += Job(room, parent, y, i) + 4;
            y += Header(parent, y, "Upgrades, paid in " + LabPlan.MachineGas);
            foreach (var machine in new[] { "crafter", "rack", "store" }) y += UpgradeCard(room, parent, y, plan.PartOf(machine)) + 4;
            return y;
        }

        /// <summary>A line of small text above a group of cards; returns the height it takes.</summary>
        int Header(Transform parent, int y, string text)
        {
            Txt(parent, text, 2, y + 2, Palette.Dim);
            return Line + 6;
        }

        int RecipeCard(LabRoom room, Transform parent, int y, int r)
        {
            var plan = room.Plan;
            var height = 2 * Line + 8 + btn + 6;
            var card = Card(parent, y, height, false);
            var locked = PlayerLevel() < plan.RecipeLevel[r];
            Txt(card.transform, plan.RecipeName[r], 8, 4, Palette.White);
            if (locked) Txt(card.transform, "Needs level " + plan.RecipeLevel[r], rw - 8, 4, Palette.Bad, 1f);
            else Txt(card.transform, LabText.Time(room.CraftTicks(r)), rw - 8, 4, Palette.Dim, 1f);
            Txt(card.transform, LabText.Cost(plan, r), 8, 4 + Line, Palette.CoinText);
            int cy = 8 + 2 * Line, amountW = big ? 40 : 26, x = 8;
            Kit.Button(card.transform, x, cy, btn, btn, "-", () => { amounts[r] = Mathf.Max(1, amounts[r] - 1); Again(); }, z);
            x += btn + 4;
            Txt(card.transform, LabText.Num(amounts[r]), x + amountW / 2, cy + (btn - 7 * z) / 2, Palette.White, .5f);
            x += amountW + 4;
            Kit.Button(card.transform, x, cy, btn, btn, "+", () => { amounts[r] = Mathf.Min(plan.MaxSlots, amounts[r] + 1); Again(); }, z);
            x += btn + 8;
            var add = Kit.Button(card.transform, x, cy, rw - x - 8, btn, "Add to queue", () =>
            {
                for (var i = 0; i < amounts[r]; i++) Send(LabFeature.CraftOf(plan.RecipeId[r]));
                amounts[r] = 1;
            }, z);
            add.Interactable = !locked;
            return height;
        }

        int Job(LabRoom room, Transform parent, int y, int index)
        {
            var height = Mathf.Max(Line + 16, big ? btn : 0);
            var card = Card(parent, y, height, false);
            Txt(card.transform, (index + 1) + "  " + LabText.Job(room, index), 8, 4, Palette.White);
            var time = Txt(card.transform, index == 0 ? "" : "Waiting", rw - btn - 12, 4, Palette.Dim, 1f);
            if (index == 0)
            {
                var bar = Bar(card.transform, 8, 4 + Line + 1, rw - btn - 24, 6, Palette.Chosen);
                var last = long.MinValue;
                live.Add(r =>
                {
                    if (r.QueueCount == 0) return;
                    var seconds = Seconds(r.CraftLeft);
                    if (seconds != last) { last = seconds; time.Text = LabText.Time(r.CraftLeft); }
                    bar(1f - (float)r.CraftLeft / r.CraftTicks(r.Queue[0]));
                });
            }
            var at = index;
            Kit.Button(card.transform, rw - btn - 4, (height - btn) / 2, btn, btn, "X", () => Send(LabFeature.UnqueueOf(at)), z);
            return height;
        }
    }
}
