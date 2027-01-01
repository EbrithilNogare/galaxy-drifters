using GD.Core.Sim;
using GD.Core.View;

namespace GD.Features.Garage.View
{
    /// <summary>The garage's View: puts the Garage screen (<see cref="GarageScreen"/>) on the HUD's Garage key, which the HUD shows only over a station, and opens it by itself when the player's lost ship has burst
    /// (<see cref="ShipLoss.Settled"/>, task lost-ship-flow: the Garage on the class that was lost, with a line about it). No object of its own: nothing to draw while the screen is closed.</summary>
    public static class GarageView
    {
        public const string Screen = "Garage";

        public static void Start(ViewContext view)
        {
            view.Hud.Screen(Screen, (content, big) => content.gameObject.AddComponent<GarageScreen>().Init(view, big));
            view.Hud.About(Screen, "yours");
            view.Hud.Unlocks((sim, player, into) => { foreach (var ship in view.Data.Get(Ships.Topic())) into.Add(new Unlock(ship.Level, Screen, ship.Name)); });
            view.Hud.Fact("Ships", "Fit", PilotGroup.Fleet, (sim, player) => { var hangars = sim.World.Find<Sim.Hangar>(); return (hangars != null && hangars.Has(player) ? hangars.Get(player).Owned.Count : 1) + " / " + view.Data.Get(Ships.Topic()).Count; });
            MendedLine.Start(view);
            view.Loss.Settled += lost => GarageLoss.Offer(view, lost);
        }

        /// <summary>The class the Garage screen shows (kept for the run), null before it was first opened.</summary>
        public static string Chosen => GarageScreen.Last;

        /// <summary>When the repair of a class began, in seconds of the Sim's clock, or -1 when none is playing (the tests read it).</summary>
        public static float RepairStart(string ship) => GarageLoss.StartOf(ship);

        /// <summary>The line about the loss that opened the screen on this class, or null (the tests read it).</summary>
        public static string Notice(string ship) => GarageLoss.NoticeFor(ship);

        /// <summary>Forgets what the screen keeps while it is open (the editor's pictures and tests run no OnDestroy: they call it between runs).</summary>
        public static void Forget() => GarageLoss.Forget();
    }
}
