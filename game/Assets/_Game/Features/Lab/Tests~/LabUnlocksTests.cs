using System.Linq;
using GD.App.Sim.Tests;
using GD.Features.Lab.Sim;
using NUnit.Framework;

namespace GD.Features.Lab.Tests
{
    /// <summary>The lab's part of the level window follows data/lab*.json.</summary>
    public class LabUnlocksTests
    {
        [Test]
        public void EveryGateOfThePlanIsListedAtItsLevel()
        {
            var plan = new LabPlan(AppSimTests.RepoData());
            var all = LabUnlocks.Of(plan).ToList();
            for (int g = 0; g < plan.Gases; g++) Assert.That(all, Does.Contain((plan.Opens[g], plan.PartName(g))));
            for (int r = 0; r < plan.Recipes; r++) Assert.That(all, Does.Contain((plan.RecipeLevel[r], plan.RecipeName[r])));
            Assert.That(all, Does.Contain((plan.UpLevel[0], "Lab level 2")));
            Assert.That(all, Does.Contain((plan.UpLevel[plan.MachineLevels - 1], "Collectors level " + (plan.MachineLevels + 1))), "past the machines' top only the collectors go on");
            Assert.That(all, Does.Contain((plan.UpLevel[plan.CollectorLevels - 2], "Collectors level " + plan.CollectorLevels)));
            var books = Enumerable.Range(0, plan.Topics).Where(t => plan.TopicFrom[t] != LabPlan.FromLab).Select(t => plan.TopicName[t]);
            Assert.That(all.Select(u => u.name).Intersect(books), Is.Empty, "a book or a drop opens it, not a level");
        }
    }
}
