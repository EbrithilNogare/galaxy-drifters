using GD.Core.View;
using GD.Features.Lab.Sim;

namespace GD.Features.Lab.View
{
    /// <summary>The lab's View (task lab-screen; design/gdd-data.js → ui.screens → lab, docs/design/10-lab.md): the Lab screen (<see cref="LabScreen"/>, opened by the HUD's Lab button) and the dot on that button while something has
    /// finished or a tank has filled up that the player has not seen. It turns presses into <see cref="LabFeature"/> commands and draws what the lab says; the HUD knows nothing of it, so a game without the lab shows the HUD's "not built yet" voice instead.</summary>
    public static class LabView
    {
        public const string Screen = "Lab";

        public static void Start(ViewContext view)
        {
            var state = new LabState();
            view.Hud.Half(Screen);
            view.Hud.Screen(Screen, (content, big) => content.gameObject.AddComponent<LabScreen>().Init(view, state, big));
            view.Hud.About(Screen, "jumps");   // what the lab's fuel cells are for
            var plan = new LabPlan(view.Data);
            view.Hud.Unlocks((sim, player, into) => { foreach (var (level, name) in LabUnlocks.Of(plan)) into.Add(new Unlock(level, Screen, name)); });
            view.Hud.Badge(Screen, (sim, player) =>
            {
                var room = LabFeature.RoomOf(sim.World, player);
                return room != null && state.News(room);
            });
        }
    }
}
