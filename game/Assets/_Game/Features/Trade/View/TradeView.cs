using GD.Core.Sim;
using GD.Core.View;
using GD.Features.Trade.Sim;

namespace GD.Features.Trade.View
{
    /// <summary>Trade's View: the lode of the HUD and the Trade screen (docs/design/07-ui-controls.md → GUI; design/gdd-data.js → ui.screens → trade; <see cref="TradeScreen"/>). It only turns presses into
    /// commands and draws what the Sim says. The key that opens it is the HUD's, shown over a station.</summary>
    public static class TradeView
    {
        public const string Screen = "Trade";

        public static void Start(ViewContext view)
        {
            view.Hud.Stat(HudSlots.Lode, Lode);
            view.Hud.Unlocks((sim, player, into) => { foreach (var mark in view.Data.Get(Mark.Topic())) into.Add(new Unlock(mark.Level, "Fit", mark.Name + " modules")); });
            view.Hud.Half(Screen);
            view.Hud.Screen(Screen, (content, big) => content.gameObject.AddComponent<TradeScreen>().Init(view, big));
        }

        static (float, float)? Lode(Simulation sim, int player)
        {
            var purses = sim.World.Find<Purse>();
            return purses != null && purses.Has(player) ? (purses.Get(player).Lode, 0f) : ((float, float)?)null;
        }
    }
}
