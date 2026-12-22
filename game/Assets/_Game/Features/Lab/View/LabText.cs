using System.Globalization;
using GD.Features.Lab.Sim;

namespace GD.Features.Lab.View
{
    /// <summary>The words and numbers of the Lab screen, worked out from the Sim's lab (<see cref="LabRoom"/>) and nothing else: one place, so the displays, the card and the news say the same thing. The font has capitals only; the kit makes them.</summary>
    static class LabText
    {
        static string N(long n) => n.ToString(CultureInfo.InvariantCulture);

        /// <summary>A time left in ticks as the design's mock writes it: "1 H 20 M", "20 M 5 S", "5 S" (rounded up: a job with a tick left still has a second left).</summary>
        public static string Time(long ticks)
        {
            var s = (ticks + 29) / 30;
            if (s < 0) s = 0;
            return Span(s);
        }

        /// <summary>A span of whole seconds: "1 H 20 M", "20 M 5 S", "5 S".</summary>
        public static string Span(long s)
        {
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
            return (int)((p.Rate[gas][level - 1] * (long)p.PlacePercent[room.Place] * (100 + room.GatherPercent + room.SkillGas) + 5000) / 10000);
        }

        /// <summary>The number as text (counts).</summary>
        public static string Num(long n) => N(n);

        /// <summary>Lode with a space between each three digits, as the mock writes it: "40 000".</summary>
        public static string Lode(long n) => n.ToString("#,0", new NumberFormatInfo { NumberGroupSeparator = " " });

        /// <summary>The name of the recipe in the queue at <paramref name="index"/>.</summary>
        public static string Job(LabRoom room, int index) => room.Plan.RecipeName[room.Queue[index]];
    }
}
