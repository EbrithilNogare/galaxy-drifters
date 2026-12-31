using System;
using System.Collections.Generic;
using GD.Core.Sim;
using GD.Data;

namespace GD.Features.Lab.Sim
{
    /// <summary>The lab's data (the five labgases, labmachines, labrecipes, labresearch and labtuning files) as flat arrays of whole numbers, checked against each other once, so the rules never read a float or look up an id while they run.
    /// The parts of the lab are numbered: the collectors in the order of data/labgases.json (0 to <see cref="Gases"/> - 1), then <see cref="Crafter"/>, <see cref="Desk"/>, <see cref="Rack"/> and <see cref="Store"/> (see <see cref="PartOf"/>).
    /// Time is ticks (<see cref="Simulation.TickRate"/> a second), gas is counted in sub-units of <see cref="Unit"/> to a whole unit, so that an hour of collecting is exact whatever the rate, the place and the research.</summary>
    public sealed class LabPlan
    {
        /// <summary>Ticks in an hour (108 000): the data's rates are per hour.</summary>
        public const int Hour = Simulation.TickRate * 3600;
        /// <summary>Sub-units of one whole gas unit: an hour of ticks, times 100 (the place multiplier is a whole percent) and 100 (the research bonus is a whole percent). One tick gathers rate × place percent × (100 + research percent) sub-units.</summary>
        public const long Unit = (long)Hour * 100 * 100;
        public const int MinuteTicks = Simulation.TickRate * 60;
        /// <summary>The gas a machine's upgrade is paid in (a collector pays in its own).</summary>
        public const string MachineGas = "helium";
        public const int Crafter = 0, Desk = 1, Rack = 2, Store = 3, Machines = 4;
        /// <summary>What a recipe makes: its id says it (the lab knows how to make these two and nothing else).</summary>
        public const int MakesCell = 1, MakesParts = 2;
        public const string CellId = "cell", PartsId = "parts";

        public readonly int Gases, Recipes, Topics, Queue, CollectorLevels, MachineLevels, PartsMax, OfflineHours, MaxSlots, QueuePerLevel, CrafterPercent, DeskPercent, Haven;
        public readonly string[] GasId, GasName, RecipeId, RecipeName, TopicId, TopicName, PlaceId;
        public readonly int[] Opens, StartGas, RecipeMinutes, RecipeLevel, Makes, TopicMinutes, TopicLevel, TopicFrom, StoreHolds, PlacePercent;
        public readonly int[][] Rate, Tank, Cost;
        /// <summary>Per topic: the part it needs (-1 for none) at which level, and the gas it brings more of (-1 for none), how many times as much and under which rule of a system.</summary>
        public readonly int[] TopicNeeds, TopicNeedsLevel, TopicGas, TopicTimes;
        public readonly string[] TopicIn, TopicNote;
        public readonly int[] UpLode, UpGas, UpMinutes, UpLevel, UpAntimatter;

        public const int FromLab = 0, FromBook = 1, FromDrop = 2;

        public LabPlan(DataSet data)
        {
            var tuning = LabTuning.Of(data);
            var gases = data.Get(Gas.Topic());
            var machines = data.Get(Machine.Topic());
            var recipes = data.Get(Recipe.Topic());
            var research = data.Get(Research.Topic());
            var problems = new List<string>();
            Queue = tuning.Queue; CollectorLevels = tuning.CollectorLevels; MachineLevels = tuning.MachineLevels; PartsMax = tuning.PartsMax; OfflineHours = tuning.OfflineHours;
            UpLode = tuning.Upgrade.Lode; UpGas = tuning.Upgrade.Gas; UpMinutes = tuning.Upgrade.Minutes; UpLevel = tuning.Upgrade.Level; UpAntimatter = tuning.Upgrade.Antimatter;

            Gases = gases.Count;
            GasId = new string[Gases]; GasName = new string[Gases]; Opens = new int[Gases]; StartGas = new int[Gases]; Rate = new int[Gases][]; Tank = new int[Gases][];
            for (int g = 0; g < Gases; g++)
            {
                GasId[g] = gases[g].Id; GasName[g] = gases[g].Name; Opens[g] = gases[g].Opens; StartGas[g] = gases[g].Start; Rate[g] = gases[g].Rate; Tank[g] = gases[g].Tank;
                if (Rate[g].Length != CollectorLevels) problems.Add($"labgases.json: {GasId[g]} has {Rate[g].Length} levels, labtuning.json collectorLevels is {CollectorLevels}");
            }
            if (Array.IndexOf(GasId, MachineGas) < 0) problems.Add($"labgases.json: no gas \"{MachineGas}\" (the gas every machine upgrade is paid in)");

            Machine crafter = Find(machines, "crafter", problems), desk = Find(machines, "desk", problems), rack = Find(machines, "rack", problems), store = Find(machines, "store", problems);
            if (crafter != null) CrafterPercent = Percent(crafter, problems);
            if (desk != null) DeskPercent = Percent(desk, problems);
            if (rack != null) QueuePerLevel = rack.QueuePerLevel;
            StoreHolds = store?.Holds ?? new int[0];
            if (store != null && StoreHolds.Length != MachineLevels) problems.Add($"labmachines.json: store holds {StoreHolds.Length} numbers, machineLevels is {MachineLevels}");
            MaxSlots = Queue + QueuePerLevel * (MachineLevels - 1);
            if (MaxSlots > LabSave.MaxJobs) problems.Add($"labtuning.json: the queue can grow to {MaxSlots} jobs, at most {LabSave.MaxJobs}");

            Recipes = recipes.Count;
            RecipeId = new string[Recipes]; RecipeName = new string[Recipes]; RecipeMinutes = new int[Recipes]; RecipeLevel = new int[Recipes]; Makes = new int[Recipes]; Cost = new int[Recipes][];
            for (int r = 0; r < Recipes; r++)
            {
                var rec = recipes[r];
                RecipeId[r] = rec.Id; RecipeName[r] = rec.Name; RecipeMinutes[r] = rec.Minutes; RecipeLevel[r] = rec.Level;
                Makes[r] = rec.Id == CellId ? MakesCell : rec.Id == PartsId ? MakesParts : 0;
                if (Makes[r] == 0) problems.Add($"labrecipes.json: \"{rec.Id}\" is not something the lab can make (it makes {CellId} and {PartsId})");
                Cost[r] = new int[Gases];
                for (int c = 0; c < rec.CostGas.Length; c++) { var g = Array.IndexOf(GasId, rec.CostGas[c]); if (g >= 0) Cost[r][g] = rec.CostUnits[c]; }
            }

            Topics = research.Count;
            TopicId = new string[Topics]; TopicName = new string[Topics]; TopicMinutes = new int[Topics]; TopicLevel = new int[Topics]; TopicFrom = new int[Topics];
            TopicNeeds = new int[Topics]; TopicNeedsLevel = new int[Topics]; TopicGas = new int[Topics]; TopicTimes = new int[Topics]; TopicIn = new string[Topics]; TopicNote = new string[Topics];
            for (int t = 0; t < Topics; t++) TopicId[t] = research[t].Id;
            for (int t = 0; t < Topics; t++)
            {
                var r = research[t];
                TopicName[t] = r.Name; TopicMinutes[t] = r.Minutes; TopicLevel[t] = r.Level;
                TopicFrom[t] = r.From == Research.FromLab ? FromLab : r.From == Research.FromBook ? FromBook : FromDrop;
                TopicNeeds[t] = r.Needs == null ? -1 : PartOf(r.Needs); TopicNeedsLevel[t] = r.NeedsLevel;
                TopicGas[t] = r.Gas == null ? -1 : Array.IndexOf(GasId, r.Gas); TopicTimes[t] = r.Times; TopicIn[t] = r.In; TopicNote[t] = r.Note;
                if (r.Needs != null && (TopicNeeds[t] < 0 || TopicNeedsLevel[t] > Top(TopicNeeds[t]))) problems.Add($"labresearch.json: {r.Id} needs {r.Needs} at level {r.NeedsLevel}, the lab has no such thing");
                if (r.Gas != null && TopicGas[t] < 0) problems.Add($"labresearch.json: {r.Id} brings more {r.Gas}, no gas of the lab");
            }

            var places = new List<string>(tuning.Places.Keys);
            places.Sort(string.CompareOrdinal);
            PlaceId = places.ToArray(); PlacePercent = new int[PlaceId.Length];
            for (int p = 0; p < PlaceId.Length; p++)
            {
                var m = tuning.Places[PlaceId[p]] * 100f;
                PlacePercent[p] = (int)MathF.Round(m);
                if (Math.Abs(m - PlacePercent[p]) > 0.01f) problems.Add($"labtuning.json: places.{PlaceId[p]} is {tuning.Places[PlaceId[p]]}, a whole number of percent is needed (1.25 is fine, 1.255 is not)");
            }
            Haven = Array.IndexOf(PlaceId, "haven");
            if (Haven < 0) problems.Add("labtuning.json: places has no \"haven\" (the place a ship is in when no one says where)");
            if (problems.Count > 0) throw new DataException(problems);
        }

        static Machine Find(IReadOnlyList<Machine> list, string id, List<string> problems)
        {
            foreach (var m in list) if (m.Id == id) return m;
            problems.Add($"labmachines.json: no machine \"{id}\"");
            return null;
        }

        static int Percent(Machine m, List<string> problems)
        {
            var p = (int)MathF.Round(m.TimeFactor * 100f);
            if (p < 1 || p > 100 || Math.Abs(m.TimeFactor * 100f - p) > 0.01f) problems.Add($"labmachines.json: {m.Id} timeFactor is {m.TimeFactor}, a whole number of percent from 0.01 to 1 is needed");
            return p;
        }

        // ---- The parts of the lab

        public int Parts => Gases + Machines;
        public int MachinePart(int machine) => Gases + machine;
        public bool IsCollector(int part) => part >= 0 && part < Gases;
        /// <summary>The highest level of a part: the collectors (with their tanks) and the machines have their own.</summary>
        public int Top(int part) => IsCollector(part) ? CollectorLevels : MachineLevels;

        /// <summary>The part of a collector's gas id or a machine's id (crafter, desk, rack, store), or -1.</summary>
        public int PartOf(string id)
        {
            var g = Array.IndexOf(GasId, id);
            if (g >= 0) return g;
            return id == "crafter" ? Gases + Crafter : id == "desk" ? Gases + Desk : id == "rack" ? Gases + Rack : id == "store" ? Gases + Store : -1;
        }

        public string PartId(int part) => part < Gases ? GasId[part] : part == Gases + Crafter ? "crafter" : part == Gases + Desk ? "desk" : part == Gases + Rack ? "rack" : "store";

        public string PartName(int part) => part < Gases ? GasName[part] + " collector" : part == Gases + Crafter ? "Crafter" : part == Gases + Desk ? "Research desk" : part == Gases + Rack ? "Queue rack" : "Cell store";

        /// <summary>The gas that pays the upgrade of this part.</summary>
        public int UpgradeGas(int part) => part < Gases ? part : Array.IndexOf(GasId, MachineGas);

        public int RecipeOf(string id) => Array.IndexOf(RecipeId, id);
        public int TopicOf(string id) => Array.IndexOf(TopicId, id);
        public int PlaceOf(string zone)
        {
            var i = zone == null ? -1 : Array.IndexOf(PlaceId, zone);
            return i >= 0 ? i : Haven;
        }

        public int Slots(int rackLevel) => Queue + QueuePerLevel * (rackLevel - 1);
        public int StoreCapacity(int storeLevel) => StoreHolds[storeLevel - 1];

        /// <summary>Ticks of a job: <paramref name="minutes"/> at level 1, times <paramref name="percent"/>/100 for every level above 1, rounded to whole ticks, never under 1. Exact (decimal arithmetic, one rounding at the end).</summary>
        public static int Ticks(int minutes, int percent, int level)
        {
            decimal num = (decimal)minutes * MinuteTicks, den = 1m;
            for (int i = 1; i < level; i++) { num *= percent; den *= 100m; }
            var ticks = Math.Floor(num / den + 0.5m);
            return ticks < 1m ? 1 : (int)ticks;
        }
    }
}
