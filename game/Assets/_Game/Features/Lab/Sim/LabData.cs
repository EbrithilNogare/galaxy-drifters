using System;
using System.Collections.Generic;
using GD.Core.Sim;
using GD.Data;

namespace GD.Features.Lab.Sim
{
    /// <summary>A gas and its collector, one entry of data/labgases.json: <see cref="Opens"/> is the player level where the collector appears (at level 1, free), <see cref="Rate"/> the whole units gathered an hour and
    /// <see cref="Tank"/> what the tank holds, by collector level 1 up.</summary>
    public sealed class Gas : IEntry
    {
        public string Id { get; }
        public string Name { get; }
        /// <summary>The short name for a place too small for the name (H2, He, Ne, Xe): the Lab's display of a tank.</summary>
        public string Symbol { get; }
        public string Color { get; }
        public int Opens { get; }
        public int[] Rate { get; }
        public int[] Tank { get; }
        /// <summary>What a new game's tank holds (0 to the level-1 tank): enough for the first lab job (decisions → Lab, 2026-12-19).</summary>
        public int Start { get; }

        public Gas(Fields f)
        {
            Id = f.String("id"); Name = f.String("name"); Symbol = f.String("symbol"); Color = f.String("color"); Opens = f.Int("opens"); Rate = f.Ints("rate"); Tank = f.Ints("tank"); Start = f.Int("start");
            if (Symbol.Length < 1 || Symbol.Length > 3) throw f.Bad("symbol", $"is \"{Symbol}\", must be 1 to 3 characters");
            if (Color.Length != 7 || Color[0] != '#') throw f.Bad("color", $"is \"{Color}\", must be #rrggbb");
            if (Opens < 1 || Opens > 1000) throw f.Bad("opens", $"is {Opens}, must be 1 to 1000");
            if (Rate.Length != Tank.Length || Rate.Length < 1 || Rate.Length > LabSave.MaxLevel) throw f.Bad("rate", $"has {Rate.Length} numbers and tank {Tank.Length}: one for each level, the same number, 1 to {LabSave.MaxLevel}");
            foreach (var r in Rate) if (r < 1 || r > 100000) throw f.Bad("rate", $"has {r}, must be 1 to 100000");
            foreach (var t in Tank) if (t < 1 || t > 1000000) throw f.Bad("tank", $"has {t}, must be 1 to 1000000");
            if (Start < 0 || Start > Tank[0] || (Start > 0 && Opens > 1)) throw f.Bad("start", $"is {Start}, must be 0 to the level-1 tank ({Tank[0]}), and 0 for a collector shut at the start");
        }

        public static Topic<Gas> Topic() => new Topic<Gas>("labgases", f => new Gas(f));
    }

    /// <summary>A machine of the lab, one entry of data/labmachines.json. Which of the optional numbers it has says what it does: the crafter and the desk a <see cref="TimeFactor"/> (the time one level multiplies by),
    /// the rack <see cref="QueuePerLevel"/>, the cell store <see cref="Holds"/> (cells, by level).</summary>
    public sealed class Machine : IEntry
    {
        public string Id { get; }
        public string Name { get; }
        public float TimeFactor { get; }
        public int QueuePerLevel { get; }
        public int[] Holds { get; }

        public Machine(Fields f)
        {
            Id = f.String("id"); Name = f.String("name"); f.String("does");
            TimeFactor = f.Has("timeFactor") ? f.Float("timeFactor") : 0f;
            QueuePerLevel = f.Has("queuePerLevel") ? f.Int("queuePerLevel") : 0;
            Holds = f.Has("holds") ? f.Ints("holds") : new int[0];
            if (TimeFactor != 0f && !(TimeFactor > 0f && TimeFactor <= 1f)) throw f.Bad("timeFactor", $"is {TimeFactor}, must be above 0 and at most 1");
            if (QueuePerLevel < 0 || QueuePerLevel > 8) throw f.Bad("queuePerLevel", $"is {QueuePerLevel}, must be 0 to 8");
            if (Holds.Length > LabSave.MaxLevel) throw f.Bad("holds", $"has {Holds.Length} numbers, at most {LabSave.MaxLevel}");
            foreach (var h in Holds) if (h < 1 || h > 100000) throw f.Bad("holds", $"has {h}, must be 1 to 100000");
        }

        public static Topic<Machine> Topic() => new Topic<Machine>("labmachines", f => new Machine(f));
    }

    /// <summary>What the crafter makes, one entry of data/labrecipes.json: <see cref="Minutes"/> at crafter level 1, the player <see cref="Level"/> it needs and the gas it costs (whole units by gas id).</summary>
    public sealed class Recipe : IEntry, ILinks
    {
        public string Id { get; }
        public string Name { get; }
        public int Minutes { get; }
        public int Level { get; }
        public string[] CostGas { get; }
        public int[] CostUnits { get; }

        public Recipe(Fields f)
        {
            Id = f.String("id"); Name = f.String("name"); Minutes = f.Int("minutes"); Level = f.Int("level");
            if (Minutes < 1 || Minutes > 100000) throw f.Bad("minutes", $"is {Minutes}, must be 1 to 100000");
            if (Level < 1 || Level > 1000) throw f.Bad("level", $"is {Level}, must be 1 to 1000");
            var cost = f.Numbers("cost");
            if (cost.Count == 0) throw f.Bad("cost", $"is empty");
            CostGas = new string[cost.Count]; CostUnits = new int[cost.Count];
            cost.Keys.CopyTo(CostGas, 0);
            System.Array.Sort(CostGas, string.CompareOrdinal);
            for (int i = 0; i < CostGas.Length; i++)
            {
                var n = cost[CostGas[i]];
                if (!(n >= 1 && n <= 100000) || n != (int)n) throw f.Bad("cost", $"has {n} of {CostGas[i]}, must be a whole number from 1 to 100000");
                CostUnits[i] = (int)n;
            }
        }

        public IEnumerable<(string Topic, string Id)> Links()
        {
            foreach (var g in CostGas) yield return ("labgases", g);
        }

        public static Topic<Recipe> Topic() => new Topic<Recipe>("labrecipes", f => new Recipe(f));
    }

    /// <summary>A research topic, one entry of data/labresearch.json. <see cref="From"/> says what starts it: the lab itself, a book (command <c>lab.book</c>) or an alien drop.</summary>
    public sealed class Research : IEntry
    {
        public const string FromLab = "lab", FromBook = "book", FromDrop = "drop";

        public string Id { get; }
        public string Name { get; }
        public string From { get; }
        public int Minutes { get; }
        public int Level { get; }
        /// <summary>The part of the lab (a gas or a machine) that must have reached <see cref="NeedsLevel"/> first; null for none.</summary>
        public string Needs { get; }
        public int NeedsLevel { get; }
        /// <summary>What it brings when done: the collector of this gas gathers <see cref="Times"/> as much in systems with the rule <see cref="In"/> (data/systemrules.json); null for a topic that only opens something. <see cref="Note"/> says it to the player.</summary>
        public string Gas { get; }
        public int Times { get; }
        public string In { get; }
        public string Note { get; }

        public Research(Fields f)
        {
            Id = f.String("id"); Name = f.String("name"); From = f.String("from"); Minutes = f.Int("minutes"); Level = f.Int("level");
            if (From != FromLab && From != FromBook && From != FromDrop) throw f.Bad("from", $"is \"{From}\", must be lab, book or drop");
            if (Minutes < 1 || Minutes > 100000) throw f.Bad("minutes", $"is {Minutes}, must be 1 to 100000");
            if (Level < 1 || Level > 1000) throw f.Bad("level", $"is {Level}, must be 1 to 1000");
            if (f.Has("needs"))
            {
                Needs = f.String("needs"); NeedsLevel = f.Int("needsLevel");
                if (NeedsLevel < 1 || NeedsLevel > LabSave.MaxLevel) throw f.Bad("needsLevel", $"is {NeedsLevel}, must be 1 to {LabSave.MaxLevel}");
            }
            Times = 1;
            if (!f.Has("gas")) return;
            Gas = f.String("gas"); Times = f.Int("times"); In = f.String("in"); Note = f.String("note");
            if (Times < 2 || Times > 10) throw f.Bad("times", $"is {Times}, must be 2 to 10");
        }

        public static Topic<Research> Topic() => new Topic<Research>("labresearch", f => new Research(f));
    }

    /// <summary>What upgrading costs and takes, the "upgrade" part of data/labtuning.json: the entry for the step to level n is index n - 2 of each list.</summary>
    public sealed class UpgradeTable
    {
        public int[] Lode { get; }
        public int[] Gas { get; }
        public int[] Minutes { get; }
        public int[] Level { get; }
        public int[] Antimatter { get; }

        public UpgradeTable(Fields f)
        {
            Lode = f.Ints("lode"); Gas = f.Ints("gas"); Minutes = f.Ints("minutes"); Level = f.Ints("level"); Antimatter = f.Ints("antimatter");
            if (Gas.Length != Lode.Length || Minutes.Length != Lode.Length || Level.Length != Lode.Length || Antimatter.Length != Lode.Length) throw f.Bad("lode", $"lode, gas, minutes, level and antimatter must have the same number of entries");
            foreach (var a in Antimatter) if (a < 0 || a > 1000000) throw f.Bad("antimatter", $"has {a}, must be 0 to 1000000");
            foreach (var c in Lode) if (c < 0 || c > 1000000000) throw f.Bad("lode", $"has {c}, must be 0 to 1000000000");
            foreach (var g in Gas) if (g < 0 || g > 1000000) throw f.Bad("gas", $"has {g}, must be 0 to 1000000");
            foreach (var m in Minutes) if (m < 1 || m > 100000) throw f.Bad("minutes", $"has {m}, must be 1 to 100000");
            foreach (var l in Level) if (l < 1 || l > 1000) throw f.Bad("level", $"has {l}, must be 1 to 1000");
        }
    }

    /// <summary>data/labtuning.json (one entry, "default"): the queue's slots, the hours the lab works while the game is closed, the highest level of the collectors (with their tanks) and of the machines, how many module parts the racks hold, the upgrade
    /// table and the multiplier of each zone (<see cref="Places"/>, an id of data/zones.json to a number).</summary>
    public sealed class LabTuning : IEntry
    {
        public const string Default = "default";
        public string Id { get; }
        public int Queue { get; }
        public int OfflineHours { get; }
        public int CollectorLevels { get; }
        public int MachineLevels { get; }
        public int PartsMax { get; }
        public UpgradeTable Upgrade { get; }
        public Dictionary<string, float> Places { get; }

        public LabTuning(Fields f)
        {
            Id = f.String("id"); Queue = f.Int("queue"); OfflineHours = f.Int("offlineHours"); CollectorLevels = f.Int("collectorLevels"); MachineLevels = f.Int("machineLevels"); PartsMax = f.Int("partsMax");
            Upgrade = f.Object("upgrade", u => new UpgradeTable(u)); Places = f.Numbers("places");
            if (Queue < 1 || Queue > 16) throw f.Bad("queue", $"is {Queue}, must be 1 to 16");
            if (OfflineHours < 0 || OfflineHours > 72) throw f.Bad("offlineHours", $"is {OfflineHours}, must be 0 to 72");
            if (CollectorLevels < 1 || CollectorLevels > LabSave.MaxLevel) throw f.Bad("collectorLevels", $"is {CollectorLevels}, must be 1 to {LabSave.MaxLevel}");
            if (MachineLevels < 1 || MachineLevels > LabSave.MaxLevel) throw f.Bad("machineLevels", $"is {MachineLevels}, must be 1 to {LabSave.MaxLevel}");
            if (PartsMax < 1 || PartsMax > 9999) throw f.Bad("partsMax", $"is {PartsMax}, must be 1 to 9999");
            var steps = Math.Max(CollectorLevels, MachineLevels) - 1;
            if (Upgrade.Lode.Length != steps) throw f.Bad("upgrade", $"has {Upgrade.Lode.Length} steps, the highest level {steps + 1} needs {steps}");
            if (Places.Count == 0) throw f.Bad("places", $"is empty");
            foreach (var p in Places) if (!(p.Value >= 0.01f && p.Value <= 100f)) throw f.Bad("places", $"has {p.Value} for {p.Key}, must be 0.01 to 100");
        }

        public static Topic<LabTuning> Topic() => new Topic<LabTuning>("labtuning", f => new LabTuning(f));

        public static LabTuning Of(DataSet data)
        {
            foreach (var e in data.Get(Topic())) if (e.Id == Default) return e;
            throw new DataException(new[] { "labtuning.json: no entry \"default\"" });
        }
    }
}
