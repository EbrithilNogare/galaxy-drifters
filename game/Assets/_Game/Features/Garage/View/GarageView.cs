using GD.Core.View;

namespace GD.Features.Garage.View
{
    /// <summary>The garage's View: puts the Garage screen (<see cref="GarageScreen"/>) on the HUD's Garage key, which the HUD shows only over a station. No object of its own: nothing to draw while the screen is closed.</summary>
    public static class GarageView
    {
        public const string Screen = "Garage";

        public static void Start(ViewContext view) =>
            view.Hud.Screen(Screen, (content, big) => content.gameObject.AddComponent<GarageScreen>().Init(view, big));
    }
}
