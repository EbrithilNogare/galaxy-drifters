using GD.Core.View;
using GD.Features.Guide.Sim;
using UnityEngine;

namespace GD.Features.Guide.View
{
    /// <summary>The cheat sheet's View (docs/design/07-ui-controls.md → Cheat sheet): puts its screen on the HUD and answers the help keys of the title bars (<see cref="HudSlots.Explain"/>), so without this feature there are none.
    /// It lies over the screen it was opened from: closing it goes back there. The page read last is kept while the game runs.</summary>
    public static class GuideView
    {
        public const string Screen = "Guide";

        /// <summary>The inside of the window a desktop wishes (units at the normal GUI size); a phone takes the whole screen.</summary>
        public static Vector2 Wish(bool big) => big ? new Vector2(float.PositiveInfinity, float.PositiveInfinity) : new Vector2(1150, 640);

        /// <param name="met">Says what the pilot has met (the composition root knows who to ask).</param>
        public static void Start(ViewContext view, IMet met)
        {
            var state = new GuideState(GuideFeature.Sheets(view.Data));
            view.Hud.Screen(Screen, (content, big) => content.gameObject.AddComponent<GuideScreen>().Init(view, met, state, big), Wish);
            view.Hud.Title(Screen, "Cheat sheet", "Help");
            view.Hud.Over(Screen);
            view.Hud.Explain = page =>
            {
                state.Turn(page);
                view.OpenScreen?.Invoke(Screen);
            };
        }
    }

    /// <summary>The pages, and which one is open.</summary>
    sealed class GuideState
    {
        public readonly System.Collections.Generic.List<GuideSheet> Sheets;
        public GuideSheet Open;

        public GuideState(System.Collections.Generic.List<GuideSheet> sheets) { Sheets = sheets; Open = sheets[0]; }

        /// <summary>Opens a page by its id, or the first one the data made from an entry of that id ("modules"); an unknown id and null leave it.</summary>
        public bool Turn(string id)
        {
            if (id == null) return false;
            var found = Sheets.Find(s => s.Id == id) ?? Sheets.Find(s => s.Topic != null && s.Id.StartsWith(id + ".", System.StringComparison.Ordinal));
            if (found == null) return false;
            Open = found;
            return true;
        }
    }
}
