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

        /// <summary>The whole units a collector gathers an hour at <paramref name="level"/> (rounded), with the place the lab is in and the research that is done counted.</summary>
        public static int PerHour(LabRoom room, int gas, int level)
        {
            if (level < 1) return 0;
            var p = room.Plan;
            return (int)((p.Rate[gas][level - 1] * (long)p.PlacePercent[room.Place] * (100 + room.GatherPercent) + 5000) / 10000);
        }

        /// <summary>The ticks left of a collector's tank to fill (0 when full or closed), for the plate's "full in" line.</summary>
        public static long FullIn(LabRoom room, int gas)
        {
            var gain = room.Gain(gas);
            if (gain <= 0) return 0;
            var missing = room.Capacity(gas) - room.Gas[gas];
            return missing <= 0 ? 0 : (missing + gain - 1) / gain;
        }

        /// <summary>The cost of the next level of a part as words: "120 HELIUM  15000 COINS".</summary>
        public static string Cost(LabRoom room, int part)
        {
            var p = room.Plan;
            var step = room.Level[part] - 1;   // the step to level n is entry n - 2: the part is at level n - 1
            return N(p.UpGas[step]) + " " + p.GasName[p.UpgradeGas(part)] + "  " + N(p.UpCoins[step]) + " COINS";
        }

        /// <summary>What a recipe costs in gas: "40 HYDROGEN 10 HELIUM".</summary>
        public static string Cost(LabPlan plan, int recipe)
        {
            var text = "";
            for (var g = 0; g < plan.Gases; g++)
                if (plan.Cost[recipe][g] > 0) text += (text.Length > 0 ? "  " : "") + N(plan.Cost[recipe][g]) + " " + plan.GasName[g];
            return text;
        }

        /// <summary>The number as text (the screens use it for counts).</summary>
        public static string Num(long n) => N(n);

        /// <summary>The name of a part with its level: "Crafter 2".</summary>
        public static string Part(LabRoom room, int part) => room.Plan.PartName(part) + " " + N(room.Level[part]);

        /// <summary>True when the part can be upgraded at all: open and under the top level.</summary>
        public static bool CanUpgrade(LabRoom room, int part) => room.Level[part] >= 1 && room.Level[part] < room.Plan.MaxLevel;

        /// <summary>The name of the recipe in the queue at <paramref name="index"/>.</summary>
        public static string Job(LabRoom room, int index) => room.Plan.RecipeName[room.Queue[index]];
    }
}
