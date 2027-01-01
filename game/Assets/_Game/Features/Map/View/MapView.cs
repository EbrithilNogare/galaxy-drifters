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
            view.Hud.About(Screen, "jumps");
        }
    }

    /// <summary>What the open map shows, kept while its screen is made again (a resize): the level (0 the universe, 1 the system you are in), the system whose plate is open (-1: none), where the universe was dragged to. Every opening starts on the system the player is in (decisions 2026-12-24).</summary>
    public sealed class MapState
    {
        public const int Universe = 0, System = 1;
        public int Level = System;
        public int SystemPicked = -1;
        /// <summary>Whether the card of a system shows what waits behind its More key.</summary>
        public bool More;
        /// <summary>Whether it shows what the stations there sell; closed again with every other system.</summary>
        public bool Goods;
        /// <summary>Where the Universe canvas was dragged to (its top-left corner on the stage); NaN: the next look puts your system in the middle.</summary>
        public float PanX = float.NaN, PanY;
        /// <summary>The Universe's zoom, kept while the Map lies where it was dragged to.</summary>
        public float Zoom = 1f;
    }
}
