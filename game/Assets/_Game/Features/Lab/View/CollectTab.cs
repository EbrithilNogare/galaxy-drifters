using GD.Features.Lab.Sim;
using GD.UI;
using UnityEngine;

namespace GD.Features.Lab.View
{
    /// <summary>The Collect tab: the four collectors with level, rate an hour (the place and the research counted) and tank, a click chooses one; the chosen one shows its next level, what it costs, the level it needs, the time, and Upgrade, in a card under the list that is always whole (the list above it scrolls).</summary>
    public sealed partial class LabScreen
    {
        int CollectTab(LabRoom room, Transform parent)
        {
            var plan = room.Plan;
            int y = 0, rowH = Mathf.Max(2 * Line + 8, big ? btn : 0);
            for (var g = 0; g < plan.Gases; g++)
            {
                var gas = g;
                var id = plan.GasId[g];
                var card = Card(parent, y, rowH, chosen == id);
                Clickable(card, () => Pick(id));
                var colour = room.Level[g] == 0 ? Palette.Dim : GasColor(id);
                Txt(card.transform, plan.GasName[g] + (room.Level[g] == 0 ? "" : "  Level " + room.Level[g]), 8, 4, colour);
                if (room.Level[g] == 0) Txt(card.transform, "Opens at level " + plan.Opens[g], 8, 4 + Line, Palette.Dim);
                else
                {
                    var rate = Txt(card.transform, "", rw - 8, 4, Palette.White, 1f);
                    var tank = Txt(card.transform, "", 8, 4 + Line, Palette.White);
                    var bar = Bar(card.transform, rw / 2, 4 + Line + (7 * z - 6) / 2, rw / 2 - 8, 6, GasColor(id));
                    var last = long.MinValue;
                    live.Add(r =>
                    {
                        var units = r.Units(gas);
                        var perHour = LabText.PerHour(r, gas, r.Level[gas]);
                        var sig = Mix(units, perHour);
                        if (sig != last)   // the words are made only when a number in them changed
                        {
                            last = sig;
                            rate.Text = "+" + perHour + " an hour";
                            tank.Text = "Tank " + units + "/" + (int)(r.Capacity(gas) / LabPlan.Unit);
                        }
                        bar(r.Capacity(gas) == 0 ? 0f : (float)((double)r.Gas[gas] / r.Capacity(gas)));
                    });
                }
                y += rowH + 4;
            }
            return y;   // the chosen collector's upgrade card is not in the list: the screen keeps it whole under the list (BuildRight)
        }
    }
}
