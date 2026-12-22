using System;
using GD.Core.Sim;
using GD.Data;

namespace GD.Features.Skills.Sim
{
    /// <summary>The skills feature (docs/design/08-progress.md → Skills): a honeycomb of 66 cells round the lab's sign (data/skills.json), six branches of ten small skills and a big one. A level gives a point, and so does the first time
    /// for each giver of data/skilltuning.json (a boss, a mission). A skill needs a learned neighbour of its own branch (the ones round the sign need none); a big one also seven of its branch and its items. What the skills change
    /// is Core's <see cref="Perks"/>: whoever owns a number asks there. Its lines in App/Sim/FeatureList.cs are <see cref="Topics"/>, <see cref="Systems"/> and <see cref="Points"/>.</summary>
    public static class SkillsFeature
    {
        /// <summary><c>skills.learn:&lt;skill id&gt;</c>: learn a skill for one point (and its items). Entity = the ship.</summary>
        public const string Learn = "skills.learn";
        /// <summary><c>skills.reset</c>: take every point back, at a station, for Antimatter (<see cref="SkillTuning.CostOfReset"/>). Items are not given back.</summary>
        public const string Reset = "skills.reset";
        /// <summary>A skill was learned: entity = the ship, value = how many are learned now.</summary>
        public const string Learned = "skill.learned";

        public static string LearnOf(string skill) => Learn + ":" + skill;

        public static Topic[] Topics() => new Topic[] { SkillBranch.Topic(), SkillStat.Topic(), Skill.Topic(), SkillTuning.Topic() };

        /// <summary>The orders and the perks: before every feature that reads <see cref="Perks"/>.</summary>
        public static ISystem[] Systems(DataSet data) => new ISystem[] { new SkillsSystem(new SkillPlan(data)) };

        /// <summary>The points given once: after the features whose events give them.</summary>
        public static ISystem[] Points(DataSet data) => new ISystem[] { new SkillGivers(SkillTuning.Of(data)) };

        /// <summary>The ship's skills, or null before its first tick.</summary>
        public static SkillTree? Of(World world, int ship)
        {
            var trees = world.Find<SkillTree>();
            return trees != null && trees.Has(ship) ? trees.Get(ship) : (SkillTree?)null;
        }

        /// <summary>All the points earned so far: a level each after the first (to the plan's last), and one per giver.</summary>
        public static int Earned(SkillTuning tuning, in SkillTree tree, int level) => Math.Min(tuning.Levels, Math.Max(0, level - 1)) + tree.Givers.Count;

        /// <summary>The points not spent yet.</summary>
        public static int Free(SkillTuning tuning, in SkillTree tree, int level) => Math.Max(0, Earned(tuning, tree, level) - tree.Count);
    }
}
