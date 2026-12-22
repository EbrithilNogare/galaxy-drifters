using System.Collections.Generic;

namespace GD.Features.Lab.Sim
{
    /// <summary>What the lab opens at each player level, read from its plan: collectors, recipes, the lab's own research (a book or a drop opens the rest, not a level) and the upgrade steps of its parts.</summary>
    public static class LabUnlocks
    {
        public static IEnumerable<(int level, string name)> Of(LabPlan plan)
        {
            for (int g = 0; g < plan.Gases; g++) yield return (plan.Opens[g], plan.PartName(g));
            for (int r = 0; r < plan.Recipes; r++) yield return (plan.RecipeLevel[r], plan.RecipeName[r]);
            for (int t = 0; t < plan.Topics; t++) if (plan.TopicFrom[t] == LabPlan.FromLab) yield return (plan.TopicLevel[t], plan.TopicName[t]);
            for (int i = 0; i < plan.UpLevel.Length; i++)
            {
                var to = i + 2;   // the first step goes to level 2
                if (to <= plan.MachineLevels) yield return (plan.UpLevel[i], "Lab level " + to);
                else if (to <= plan.CollectorLevels) yield return (plan.UpLevel[i], "Collectors level " + to);
            }
        }
    }
}
