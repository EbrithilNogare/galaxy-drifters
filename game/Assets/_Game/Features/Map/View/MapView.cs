using GD.Core.View;
using GD.Features.Map.Sim;

namespace GD.Features.Map.View
{
    /// <summary>The Map's View (task lab-map-screens): the Map screen of the HUD's Map key and of a press on the small map. It knows the star chart (<see cref="MapPlan"/>) and what other features told the HUD (the system the player is in,
    /// the zones: <see cref="HudSlots"/>), and nothing else, so a game without it shows the HUD's "not built yet" voice. What it remembers between the screen being open and shut is <see cref="MapState"/>.</summary>
    public static class MapView
    {
        public const string Screen = "Map";

        public static void Start(ViewContext view)
        {
            var plan = new MapPlan(view.Data);
            var state = new MapState();
            string lastFrom = null, lastTo = null;   // the HUD asks every frame: the route is worked out again only when the pair changes
            var lastJumps = -1;
            view.Hud.JumpsTo = id =>
            {
                var here = view.Hud.Here?.Id;
                if (here == null) return -1;
                if (here != lastFrom || id != lastTo)
                {
                    var from = plan.SystemIndex(here);
                    var to = plan.SystemIndex(id);
                    lastJumps = from < 0 || to < 0 ? -1 : MapPlan.Jumps(plan.Route(from, to));
                    lastFrom = here; lastTo = id;
                }
                return lastJumps;
            };
            view.Hud.Screen(Screen, (content, big) => content.gameObject.AddComponent<MapScreen>().Init(view, plan, state, big));
        }
    }

    /// <summary>Where the map was left: the zoom level (0 the four galaxies, 1 one galaxy, 2 the system you are in), the galaxy shown, the system or galaxy whose card is open (-1: none), the Universe canvas's view. The map opens on the system the player is in (decisions 2026-12-15).</summary>
    public sealed class MapState
    {
        public const int Universe = 0, Galaxy = 1, System = 2;
        public int Level = System;
        public int GalaxyShown = -1, SystemPicked = -1, GalaxyPicked = -1;
        /// <summary>The chip that is on over the Galaxy level: <see cref="FlagBoard.All"/> or a kind of order.</summary>
        public string Filter = FlagBoard.All;
        /// <summary>Where the Universe canvas was dragged to and its zoom; NaN until the first look, which centres the player's galaxy.</summary>
        public float PanX = float.NaN, PanY, PanZoom = 1f;
    }
}
