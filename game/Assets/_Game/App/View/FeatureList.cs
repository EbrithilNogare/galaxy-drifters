using GD.Core.View;

namespace GD.App.View
{
    /// <summary>The View features that are on, one line each (docs/architecture.md → Features); the Sim's list is App/Sim/FeatureList.cs.</summary>
    public static class FeatureList
    {
        public static void Start(ViewContext view)
        {
            // One line per feature, e.g. GD.Features.Flight.View.FlightView.Start(view); (the first one: task m1-fly)
            _ = view;
        }
    }
}
