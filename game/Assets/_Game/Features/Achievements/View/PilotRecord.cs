using System;
using GD.Core.Sim;
using GD.Core.View;
using GD.Features.Achievements.Sim;
using GD.UI;

namespace GD.Features.Achievements.View
{
    /// <summary>What the counters of data/achcounts.json say about the pilot, put on the Account screen (<see cref="HudSlots.Fact"/>): time, distance, and what was done.</summary>
    public static class PilotRecord
    {
        public static void Register(ViewContext view)
        {
            var metres = LampTuning.Of(view.Data).CellMetres;
            void Put(string label, string icon, PilotGroup group, Func<long, string> show, params string[] counters) => view.Hud.Fact(label, icon, group, (sim, player) => show(Sum(sim, player, counters)));
            Put("Played", "Clock", PilotGroup.Flying, Time, "minutes");
            Put("Flown", "Speed", PilotGroup.Flying, cells => Distance(cells, metres), "flown");
            Put("Destroyed", "Hunt", PilotGroup.Fleet, Amount, "kills");
            Put("Rocks", "Ore", PilotGroup.Work, Amount, "rocks");
            Put("Jumps", "Jump", PilotGroup.Flying, UiWords.Spaced, "jumps");
            Put("Lode made", "Lode", PilotGroup.Work, Amount, "earned");
            Put("Missions", "Missions", PilotGroup.Work, UiWords.Spaced, "missions", "contracts");
        }

        static long Sum(Simulation sim, int player, string[] counters)
        {
            var store = sim.World.Find<Achieved>();
            if (store == null || !store.Has(player)) return 0;
            var a = store.Get(player);
            long sum = 0;
            foreach (var id in counters) { var at = Array.IndexOf(a.Ids, id); if (at >= 0) sum += a.Counts[at]; }
            return sum;
        }

        /// <summary>The number itself; from a million on in millions, so it keeps to its place: "12.3 M".</summary>
        public static string Amount(long n) => n < 1_000_000 ? UiWords.Spaced(n) : (Math.Floor(n / 100_000.0) / 10).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " M";

        /// <summary>"45 min", "2 h 5 min", from ten hours on "12.5 h", from a hundred on whole hours: never longer than its place.</summary>
        public static string Time(long minutes) => minutes < 60 ? minutes + " min" : minutes < 600 ? minutes / 60 + " h " + minutes % 60 + " min" : minutes < 6000 ? minutes / 60 + "." + minutes % 60 / 6 + " h" : UiWords.Spaced(minutes / 60) + " h";

        /// <summary>Kilometres; one decimal while there are few of them.</summary>
        public static string Distance(long cells, float metres)
        {
            var km = cells * (double)metres / 1000.0;
            return (km < 100 ? km.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) : UiWords.Spaced((long)Math.Round(km))) + " km";
        }
    }
}
