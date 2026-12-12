using System.Globalization;
using GD.Features.Lab.Sim;

namespace GD.Features.Lab.View
{
    /// <summary>The words and numbers of the Lab screen, worked out from the Sim's lab (<see cref="LabRoom"/>) and nothing else: one place, so the plates and the tabs say the same thing. The pixel font has capitals only; the kit makes them.</summary>
    static class LabText
    {
        static string N(long n) => n.ToString(CultureInfo.InvariantCulture);

        /// <summary>A time left in ticks as the design's mock writes it: "1 H 20 M", "20 M 5 S", "5 S" (rounded up: a job with a tick left still has a second left).</summary>
        public static string Time(long ticks)
        {
            var s = (ticks + 29) / 30;
            if (s < 0) s = 0;
            long h = s / 3600, m = s % 3600 / 60;
            if (h > 0) return m == 0 ? N(h) + " H" : N(h) + " H " + N(m) + " M";
            if (m > 0) return s % 60 == 0 ? N(m) + " M" : N(m) + " M " + N(s % 60) + " S";
            return N(s) + " S";
        }

        /// <summary>The largest unit of a time only (for a plate with no room): "1 H", "20 M", "5 S".</summary>
        public static string TimeShort(long ticks)
        {
            var s = (ticks + 29) / 30;
            return s >= 3600 ? N(s / 3600) + " H" : s >= 60 ? N(s / 60) + " M" : N(s) + " S";
        }

        /// <summary>The whole units a collector gathers an hour at <paramref name="level"/> (rounded), with the place the lab is in and the research that is done counted.</summary>
        public static int PerHour(LabRoom room, int gas, int level)
        {
            if (level < 1) return 0;
            var p = room.Plan;
            return (int)((p.Rate[gas][level - 1] * (long)p.PlacePercent[room.Place] * (100 + room.GatherPercent) + 5000) / 10000);
        }

        /// <summary>The cost of the next level of a part as words: "120 HELIUM and 15000 COINS".</summary>
        public static string Cost(LabRoom room, int part)
        {
            var p = room.Plan;
            var step = room.Level[part] - 1;   // the step to level n is entry n - 2: the part is at level n - 1
            return N(p.UpGas[step]) + " " + p.GasName[p.UpgradeGas(part)] + " and " + N(p.UpCoins[step]) + " coins";
        }

        /// <summary>What a recipe costs in gas: "40 HYDROGEN and 10 HELIUM".</summary>
        public static string Cost(LabPlan plan, int recipe)
        {
            var text = "";
            for (var g = 0; g < plan.Gases; g++)
                if (plan.Cost[recipe][g] > 0) text += (text.Length > 0 ? " and " : "") + N(plan.Cost[recipe][g]) + " " + plan.GasName[g];
            return text;
        }

        /// <summary>The number as text (the screens use it for counts).</summary>
        public static string Num(long n) => N(n);

        /// <summary>The name of the recipe in the queue at <paramref name="index"/>.</summary>
        public static string Job(LabRoom room, int index) => room.Plan.RecipeName[room.Queue[index]];
    }
}
