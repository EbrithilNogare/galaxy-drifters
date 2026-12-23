using System;
using System.Collections.Generic;
using GD.Core.Sim;
using GD.Data;

namespace GD.Features.Skills.Sim
{
    /// <summary>data/skillbranches.json: a branch of the honeycomb, its name and colour.</summary>
    public sealed class SkillBranch : IEntry
    {
        public string Id { get; }
        public string Name { get; }
        public string Color { get; }

        public SkillBranch(Fields f) { Id = f.String("id"); Name = f.String("name"); Color = f.String("color"); }

        public static Topic<SkillBranch> Topic() => new Topic<SkillBranch>("skillbranches", f => new SkillBranch(f));
    }

    /// <summary>data/skillstats.json: the name a small skill's number goes by; the ids are Core's <see cref="Perks.Ids"/>.</summary>
    public sealed class SkillStat : IEntry
    {
        public string Id { get; }
        public string Name { get; }
        /// <summary>Its picture on the honeycomb (GD.UI Icons).</summary>
        public string Icon { get; }

        public SkillStat(Fields f)
        {
            Id = f.String("id"); Name = f.String("name"); Icon = f.String("icon");
            if (Array.IndexOf(Perks.Ids(), Id) < 0) throw f.Bad("id", $"is \"{Id}\", which no perk of the game has");
        }

        public static Topic<SkillStat> Topic() => new Topic<SkillStat>("skillstats", f => new SkillStat(f));
    }

    /// <summary>One cell of data/skills.json. A small one changes <see cref="Stat"/> by <see cref="Step"/> percent, or (<c>small</c>) a rule like a big one; a big one has a name, what it <see cref="Says"/> and the rule it changes (<see cref="Big"/>, one of
    /// Core's <see cref="Perks.BigIds"/>; null: not built yet, it cannot be learned) and may need items.</summary>
    public sealed class Skill : IEntry, ILinks
    {
        public string Id { get; }
        public string Branch { get; }
        public string Stat { get; }
        public int Step { get; }
        public string Name { get; }
        public string Says { get; }
        public string Big { get; }
        /// <summary>The module that comes with a big skill (one, at mark 1, if the pilot has none), or null.</summary>
        public string Gives { get; }
        /// <summary>A big skill's picture; a small one has its stat's.</summary>
        public string Icon { get; }
        /// <summary>Its place: the honeycomb's two axes (east, south-east); the sign is 0, 0.</summary>
        public int Q { get; }
        public int R { get; }
        public (string Resource, int Amount)[] Needs { get; } = Array.Empty<(string, int)>();

        /// <summary>A big cell: at the end of its branch, after seven small ones.</summary>
        public bool IsBig { get; }
        public bool Built => Stat != null || Big != null;

        public Skill(Fields f)
        {
            Id = f.String("id"); Branch = f.String("branch");
            var at = f.Ints("at");
            if (at.Length != 2) throw f.Bad("at", $"has {at.Length} numbers, a cell has 2");
            foreach (var v in at) if (v < -10 || v > 10) throw f.Bad("at", $"has {v}, must be -10 to 10");
            Q = at[0]; R = at[1];
            if (f.Has("stat"))
            {
                Stat = f.String("stat"); Step = f.Int("step");
                if (Step == 0 || Step < -50 || Step > 50) throw f.Bad("step", $"is {Step}, must be -50 to 50 and not 0");
                return;
            }
            Name = f.String("name"); Says = f.String("says"); Icon = f.String("icon");
            IsBig = !f.Has("small");
            var rule = IsBig ? "big" : "small";
            if (f.Has(rule))
            {
                Big = f.String(rule);
                if (Array.IndexOf(Perks.BigIds(), Big) < 0) throw f.Bad(rule, $"is \"{Big}\", which the game does not have");
            }
            if (f.Has("gives")) Gives = f.String("gives");
            if (!f.Has("needs")) return;
            var needs = new List<(string, int)>();
            foreach (var n in f.Numbers("needs"))
            {
                if (!(n.Value >= 1 && n.Value <= 100000)) throw f.Bad("needs", $"{n.Key}: is {n.Value}, must be 1 to 100000");
                needs.Add((n.Key, (int)n.Value));
            }
            Needs = needs.ToArray();
        }

        public IEnumerable<(string Topic, string Id)> Links()
        {
            yield return ("skillbranches", Branch);
            if (Stat != null) yield return ("skillstats", Stat);
            if (Gives != null) yield return ("modules", Gives);
            foreach (var n in Needs) yield return ("resources", n.Resource);
        }

        public static Topic<Skill> Topic() => new Topic<Skill>("skills", f => new Skill(f));
    }

    /// <summary>data/skilltuning.json (one entry, "default"): how many levels give a point, how many small skills of a branch open its big one, what the first reset costs (each one after costs as much more) and what else
    /// gives a point, once each: an event's name and the id the save keeps (the boss's or the mission's).</summary>
    public sealed class SkillTuning : IEntry
    {
        public const string Default = "default";

        public string Id { get; }
        public int Levels { get; }
        public int BigAfter { get; }
        public int ResetCost { get; }
        public (string Id, string Event)[] Givers { get; }

        public SkillTuning(Fields f)
        {
            Id = f.String("id"); Levels = f.Int("levels"); BigAfter = f.Int("bigAfter"); ResetCost = f.Int("resetCost");
            Givers = f.Records("givers", g => (g.String("id"), g.String("event")));
            if (Levels < 1 || Levels > 1000) throw f.Bad("levels", $"is {Levels}, must be 1 to 1000");
            if (BigAfter < 1 || BigAfter > 10) throw f.Bad("bigAfter", $"is {BigAfter}, must be 1 to 10");
            if (ResetCost < 0 || ResetCost > 100000) throw f.Bad("resetCost", $"is {ResetCost}, must be 0 to 100000");
            if (Givers.Length > SkillsSave.MaxGivers) throw f.Bad("givers", $"has {Givers.Length}, a save keeps {SkillsSave.MaxGivers}");
        }

        public int CostOfReset(int before) => (int)Math.Min(GD.Core.Sim.Save.MaxSingle, (long)ResetCost * (before + 1));

        public static Topic<SkillTuning> Topic() => new Topic<SkillTuning>("skilltuning", f => new SkillTuning(f));

        public static SkillTuning Of(DataSet data)
        {
            foreach (var e in data.Get(Topic())) if (e.Id == Default) return e;
            throw new DataException(new[] { "skilltuning.json: no entry \"default\"" });
        }
    }
}
