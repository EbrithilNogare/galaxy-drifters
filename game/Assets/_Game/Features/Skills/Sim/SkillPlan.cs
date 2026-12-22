using System;
using System.Collections.Generic;
using GD.Core.Sim;
using GD.Data;

namespace GD.Features.Skills.Sim
{
    /// <summary>The honeycomb worked out once from the data: which cells touch, and the rules of learning one.</summary>
    public sealed class SkillPlan
    {
        public readonly SkillTuning Tuning;
        public readonly IReadOnlyList<Skill> Skills;
        /// <summary>Per skill: the cells of its own branch it touches, and whether it touches the sign in the middle.</summary>
        public readonly int[][] Beside;
        public readonly bool[] First;
        readonly DataSet data;
        readonly Dictionary<string, int> byId = new Dictionary<string, int>();

        public SkillPlan(DataSet data)
        {
            this.data = data;
            Tuning = SkillTuning.Of(data);
            Skills = data.Get(Skill.Topic());
            if (Skills.Count > SkillsSave.MaxSkills) throw new DataException(new[] { $"skills.json: {Skills.Count} skills, a save keeps {SkillsSave.MaxSkills}" });
            Beside = new int[Skills.Count][]; First = new bool[Skills.Count];
            var at = new Dictionary<(int, int), int>();
            int[] stepQ = { 1, 0, -1, -1, 0, 1 }, stepR = { 0, 1, 1, 0, -1, -1 };
            for (int i = 0; i < Skills.Count; i++)
            {
                byId[Skills[i].Id] = i;
                if (at.ContainsKey((Skills[i].Q, Skills[i].R)) || (Skills[i].Q == 0 && Skills[i].R == 0)) throw new DataException(new[] { $"skills.json: {Skills[i].Id} is on a cell that is taken" });
                at[(Skills[i].Q, Skills[i].R)] = i;
            }
            for (int i = 0; i < Skills.Count; i++)
            {
                var near = new List<int>();
                for (int d = 0; d < 6; d++)
                {
                    var to = (Skills[i].Q + stepQ[d], Skills[i].R + stepR[d]);
                    if (to == (0, 0)) First[i] = true;
                    else if (at.TryGetValue(to, out var other) && Skills[other].Branch == Skills[i].Branch) near.Add(other);
                }
                if (near.Count == 0 && !First[i]) throw new DataException(new[] { $"skills.json: {Skills[i].Id} touches no skill of its branch" });
                Beside[i] = near.ToArray();
            }
        }

        public int IndexOf(string id) => id != null && byId.TryGetValue(id, out var i) ? i : -1;

        public int LearnedIn(in SkillTree tree, string branch)
        {
            var n = 0;
            for (int i = 0; i < Skills.Count; i++) if (tree.Has(i) && Skills[i].Branch == branch && !Skills[i].IsBig) n++;
            return n;
        }

        /// <summary>The skill touches one that is learned (or the sign), and a big one's branch is far enough.</summary>
        public bool Open(in SkillTree tree, int skill)
        {
            if (Skills[skill].IsBig && LearnedIn(tree, Skills[skill].Branch) < Tuning.BigAfter) return false;
            if (First[skill]) return true;
            foreach (var other in Beside[skill]) if (tree.Has(other)) return true;
            return false;
        }

        /// <summary>Why the ship cannot learn that skill now (the words the player reads), or null when it can.</summary>
        public string WhyNot(World world, int ship, in SkillTree tree, int skill)
        {
            var s = Skills[skill];
            if (tree.Has(skill)) return "You know this already.";
            if (!s.Built) return "Not in the game yet.";
            if (s.IsBig && LearnedIn(tree, s.Branch) < Tuning.BigAfter) return "Needs " + Tuning.BigAfter + " skills of its colour.";
            if (!Open(tree, skill)) return "Needs a skill beside it in its colour.";
            if (SkillsFeature.Free(Tuning, tree, Rank.LevelOf(world, ship)) < 1) return "No free point.";
            foreach (var (id, amount) in s.Needs)
                if (Held(world, ship, id) < amount) return "Needs " + amount + " " + Resource.Find(data, id).Name + ".";
            return null;
        }

        /// <summary>How many of a resource the ship holds.</summary>
        public int Held(World world, int ship, string resource) => StockOf(world, ship, resource)?.Of(resource) ?? 0;

        public void Pay(World world, int ship, int skill)
        {
            foreach (var (id, amount) in Skills[skill].Needs) StockOf(world, ship, id).Add(id, -amount);
        }

        /// <summary>Ore is in Core's <see cref="Hold"/>, salvage in its <see cref="Salvage"/>.</summary>
        Stock StockOf(World world, int ship, string resource)
        {
            var src = Resource.Find(data, resource).Src;
            if (src == Resource.Asteroid) return world.Find<Hold>() is { } holds && holds.Has(ship) ? holds.Get(ship).Items : null;
            if (src == Resource.Salvage) return world.Find<Salvage>() is { } salvage && salvage.Has(ship) ? salvage.Get(ship).Items : null;
            return null;
        }

        /// <summary>What the learned skills add up to.</summary>
        public Perks PerksOf(in SkillTree tree)
        {
            string[] ids = Perks.Ids(), big = Perks.BigIds();
            var p = new Perks { Percent = new int[ids.Length] };
            for (int i = 0; i < Skills.Count; i++)
            {
                if (!tree.Has(i)) continue;
                if (Skills[i].Stat != null) p.Percent[Array.IndexOf(ids, Skills[i].Stat)] += Skills[i].Step;
                else if (Skills[i].Big != null) p.Big |= 1 << Array.IndexOf(big, Skills[i].Big);
            }
            return p;
        }
    }
}
