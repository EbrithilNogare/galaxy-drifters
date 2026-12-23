using GD.Core.Sim;
using GD.Core.View;
using GD.Features.Skills.Sim;

namespace GD.Features.Skills.View
{
    /// <summary>The skills' View (docs/design/08-progress.md → Skills): the honeycomb screen (<see cref="SkillScreen"/>), which the Lab's research desk opens, and the dot on the Lab key and the word on the
    /// desk while a free point can be spent.</summary>
    public static class SkillsView
    {
        public const string Screen = "Skills", Lab = "Lab";

        public static void Start(ViewContext view)
        {
            var plan = new SkillPlan(view.Data);
            view.Hud.Screen(Screen, (content, big) => content.gameObject.AddComponent<SkillScreen>().Init(view, plan, big));
            view.Hud.Badge(Lab, (sim, player) => CanSpend(plan, sim, player));
            view.Hud.Badge(Screen, (sim, player) => CanSpend(plan, sim, player));   // the Lab's desk asks for it
            foreach (var s in plan.Skills)
                if (s.Big == "scanner") view.Hud.RocksHidden = (sim, player) => Perks.Has(sim.World, player, BigPerk.Scanner) ? null : "The skill " + s.Name + " shows the rocks here.";
        }

        public static bool CanSpend(SkillPlan plan, Simulation sim, int player)
        {
            if (!(SkillsFeature.Of(sim.World, player) is { } tree) || SkillsFeature.Free(plan.Tuning, tree, Rank.LevelOf(sim.World, player)) < 1) return false;
            for (int i = 0; i < plan.Skills.Count; i++)
                if (!tree.Has(i) && !plan.Skills[i].IsBig && plan.Open(tree, i)) return true;
            return false;
        }
    }
}
