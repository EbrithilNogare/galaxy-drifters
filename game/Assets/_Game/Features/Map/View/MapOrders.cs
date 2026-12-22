using System.Collections.Generic;
using GD.Core.Sim;
using GD.Features.Map.Sim;
using GD.UI;
using UnityEngine;
using UnityEngine.UI;

namespace GD.Features.Map.View
{
    /// <summary>The orders on the Galaxy map (design 03 "Chart Table"): a flag planted on every system that holds the open step of an order or a contract, a glass tag on a pole in the kind's colour with its icon (collect, deliver, hunt, find) and,
    /// when several orders are in the system, one flag with their count; the tracked order's flag is lit. A press on a flag picks its system: the plate lists
    /// its orders and the way there (jumps, one fuel cell each), the way is drawn dashed on the map. The steps come from <c>HudSlots.Flags</c> (Core): the Map knows no feature that gives orders.</summary>
    public sealed partial class MapScreen
    {
        readonly List<OrderFlag> orderFlags = new List<OrderFlag>();
        List<FlagSpot> spots = new List<FlagSpot>();

        /// <summary>The flags drawn on the Galaxy level now (pictures and tests).</summary>
        public IReadOnlyList<FlagSpot> Spots => spots;

        /// <summary>The colour of a kind of order: collect amber, deliver green, hunt red, find pale violet.</summary>
        public static Color32 FlagColour(string kind) =>
            kind == FlagKinds.Deliver ? Palette.Good : kind == FlagKinds.Hunt ? Palette.Bad : kind == FlagKinds.Find ? Palette.LodeText : Palette.Amber;

        /// <summary>The icon of a kind of order (the UI kit's).</summary>
        public static string FlagIcon(string kind) =>
            kind == FlagKinds.Deliver ? "Deliver" : kind == FlagKinds.Hunt ? "Hunt" : kind == FlagKinds.Find ? "Find" : "Collect";

        /// <summary>Reads the steps of the orders again and groups them by system (each time the Galaxy level is made).</summary>
        void ReadFlags()
        {
            orderFlags.Clear();
            if (view.Driver.Sim != null) view.Hud.CollectFlags(view.Driver.Sim, view.Player, orderFlags);
            spots = FlagBoard.Spots(plan, orderFlags);
        }

        /// <summary>The way from the system you are in to the one picked, when it holds a flag; drawn under the stars as dashes in the orange of what you aimed at.</summary>
        void RouteLines(Vector2[] where)
        {
            var route = RouteTo(st.SystemPicked);
            if (route == null || route.Length < 2) return;
            var lines = Kit.Rect("Route", layer, 0, 0, W - 2, H - 2).gameObject.AddComponent<MapLines>();
            lines.raycastTarget = false;
            for (var i = 1; i < route.Length; i++) lines.Dashed(where[route[i - 1]], where[route[i]], big ? 3.4f : 2.4f, Palette.Chosen, 7 * ts, 5 * ts);
        }

        int[] RouteTo(int system) => here >= 0 && system >= 0 && system != here && orderFlags.Exists(f => f.System == plan.Systems[system].Id) ? plan.Route(here, system) : null;

        /// <summary>The flags of the galaxy shown, on top of its stars.</summary>
        void Flags(Vector2[] where)
        {
            foreach (var spot in spots)
                if (plan.Systems[spot.System].Galaxy == plan.Galaxies[st.GalaxyShown].Id) Flag(layer, spot, where[spot.System]);
        }

        /// <summary>The width of the "x3" of a flag with several orders, 0 for one.</summary>
        float FlagCountWidth(FlagSpot spot) => spot.Count > 1 ? UiFont.WidthUnits("x" + spot.Count, ts) : 0f;

        /// <summary>One flag: a pole from the star and a glass tag in the kind's colour with its icon, and the count when several orders are there; its press picks the system (at least a finger wide on a phone). On a desktop the tag stands
        /// over its star; on a low stage it takes a free spot round it, so it hides no other star or name (<see cref="MapLabels"/>).</summary>
        void Flag(Transform parent, FlagSpot spot, Vector2 p)
        {
            var colour = FlagColour(spot.Kind);
            bool low = Low, picked = spot.System == st.SystemPicked;
            var (w, h) = MapGeometry.FlagTag(low, big, tapMin, ts, FlagCountWidth(spot));
            var ink = picked ? Palette.Chosen : Palette.A(colour, spot.Tracked ? 1f : .8f);
            float x, y, pole = h + 8 * ts;
            if (low)
            {
                var free = laidTags[spot.System].Value;
                x = free.X; y = free.Y;
                var line = Kit.Rect("Pole", parent, 0, 0, W - 2, H - 2).gameObject.AddComponent<MapLines>();
                line.raycastTarget = false;
                line.Add(p, new Vector2(Mathf.Clamp(p.x, free.X, free.Right), Mathf.Clamp(p.y, free.Y, free.Bottom)), 2f, ink);
                flagRects.Add(new Rect(x - 2, y - 2, w + 4, h + 4));
            }
            else
            {
                var stick = Kit.Rect("Pole", parent, p.x - 1, p.y - pole, 2, pole - 6 * ts).gameObject.AddComponent<Image>();
                stick.color = ink; stick.raycastTarget = false;
                y = p.y - pole; x = LeftIsBetter(spot.System, p, w, h, y) ? p.x - w : p.x;
                flagRects.Add(new Rect(x - 2, y - 2, w + 4, pole + 2));
            }
            if (spot.Tracked) Kit.Glow(parent, x, y, w, h, 5, Palette.A(colour, .55f), big ? 8 : 5);
            var tag = Kit.Cut(parent, x, y, w, h, 5, spot.Tracked ? FrameStyle.Tint(colour, 1f, .55f) : FrameStyle.Tint(colour, picked ? 1f : .7f, .16f));
            tag.name = "Flag " + plan.Systems[spot.System].Id;
            var icon = Kit.Icon(tag.transform, FlagIcon(spot.Kind), h / 2f + 1, h / 2f, (h - 8) / Icons.Size);
            icon.color = spot.Tracked ? Palette.White : colour;
            if (spot.Count > 1) Say(tag.transform, "x" + spot.Count, h + 2 * ts, (h - UiFont.Cap * ts) / 2f, spot.Tracked ? Palette.White : Palette.Ink);
            Hit(parent, x + w / 2f, y + h / 2f, Mathf.Max(w, h), () => { st.SystemPicked = spot.System; Build(); }).name = "Hit flag " + plan.Systems[spot.System].Id;
        }

        /// <summary>Whether the tag fits better to the left of its pole: fewer other stars and names of stars under it than to the right (ties go right).</summary>
        bool LeftIsBetter(int system, Vector2 p, float w, float h, float y)
        {
            if (starWhere == null) return false;
            var k = big ? 1.5f : 1f;
            float Crowd(float x0)
            {
                var tag = new Rect(x0, y, w, h);
                var n = 0;
                for (var s = 0; s < starWhere.Length; s++)
                {
                    var q = starWhere[s];
                    if (s == system || q == Vector2.zero) continue;
                    if (new Rect(tag.x - 6, tag.y - 6, tag.width + 12, tag.height + 12).Contains(q)) n += 3;   // a star
                    var name = UiFont.WidthUnits(plan.Systems[s].Name.ToUpperInvariant(), ts);
                    if (tag.Overlaps(new Rect(q.x - name / 2f, q.y + 17 * k, name, UiFont.Cap * ts))) n += 2;   // its name, under the star
                }
                return n;
            }
            return Crowd(p.x - w) < Crowd(p.x);
        }
    }
}
