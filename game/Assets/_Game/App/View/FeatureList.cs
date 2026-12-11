using GD.Core.View;

namespace GD.App.View
{
    /// <summary>The View features that are on, one line each (docs/architecture.md → Features); the Sim's list is App/Sim/FeatureList.cs.</summary>
    public static class FeatureList
    {
        public static void Start(ViewContext view)
        {
            GD.Features.Flight.View.FlightView.Start(view);
            GD.Features.Sol.View.SolView.Start(view);
            GD.Features.Mining.View.MiningView.Start(view);
            GD.Features.Combat.View.CombatView.Start(view);
        }
    }
}
