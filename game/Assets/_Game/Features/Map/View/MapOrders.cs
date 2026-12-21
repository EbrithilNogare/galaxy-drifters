using System.Collections.Generic;
using GD.Core.Sim;
using GD.Features.Map.Sim;
using GD.UI;
using UnityEngine;
using UnityEngine.UI;

namespace GD.Features.Map.View
{
    /// <summary>The orders on the Galaxy map (design 03 "Chart Table"): a flag planted on every system that holds the open step of an order or a contract, a glass tag on a pole in the kind's colour with its icon (collect, deliver, hunt, find) and,
    /// when several orders are in the system, one flag with their count; the tracked order's flag is lit. Five chips on top (All, Collect, Deliver, Hunt, Find) keep one kind. A press on a flag picks its system: the card lists
    /// its orders and the way there (jumps, one fuel cell each), the way is drawn dashed on the map. The steps come from <c>HudSlots.Flags</c> (Core): the Map knows no feature that gives orders.</summary>
    public sealed partial class MapScreen
    {
        static readonly string[] FlagKindIds = { FlagKinds.Collect, FlagKinds.Deliver, FlagKinds.Hunt, FlagKinds.Find };
        static readonly string[] FlagKindNames = { "Collect", "Deliver", "Hunt", "Find" };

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

        /// <summary>Reads the steps of the orders again and groups them by system under the chip that is on (each time the Galaxy level is made).</summary>
        void ReadFlags()
        {
            orderFlags.Clear();
            if (view.Driver.Sim != null) view.Hud.CollectFlags(view.Driver.Sim, view.Player, orderFlags);
            spots = FlagBoard.Spots(plan, orderFlags, st.Filter);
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

        /// <summary>One flag: a pole up from the star and a glass tag in the kind's colour with its icon, and the count when several orders are there. At least a finger high on a phone, and its press picks the system.</summary>
        void Flag(Transform parent, FlagSpot spot, Vector2 p)
        {
            var colour = FlagColour(spot.Kind);
            float h = big ? Mathf.Round(tapMin * .72f) : 24, count = spot.Count > 1 ? UiFont.WidthUnits("x" + spot.Count, ts) + 8 * ts : 0f, w = h + 6 * ts + count, pole = h + 8 * ts;
            bool picked = spot.System == st.SystemPicked;
            var stick = Kit.Rect("Pole", parent, p.x - 1, p.y - pole, 2, pole - 6 * ts).gameObject.AddComponent<Image>();
            stick.color = picked ? Palette.Chosen : Palette.A(colour, spot.Tracked ? 1f : .8f); stick.raycastTarget = false;
            float y = p.y - pole, x = LeftIsBetter(spot.System, p, w, h, y) ? p.x - w : p.x;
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

        /// <summary>The five chips on top, left of the level keys: All and a kind each. A kind no order has is dim and cannot be pressed; none are shown while there are no orders.</summary>
        void Chips()
        {
            chipsBottom = 0f;
            if (st.Level != MapState.Galaxy || orderFlags.Count == 0) return;
            int h = big ? tapMin : 26, k = big ? tapMin : 40, gap = Mathf.RoundToInt(6 * ts);
            var kinds = new List<string> { FlagBoard.All }; kinds.AddRange(FlagKindIds);
            var names = new List<string> { "All" }; names.AddRange(FlagKindNames);
            var widths = new int[kinds.Count];
            var total = 0;
            for (var i = 0; i < widths.Length; i++) { widths[i] = Kit.KeyWidth(names[i], ts); total += widths[i] + (i > 0 ? gap : 0); }
            var x = W - k - 14 - 14 - total;
            for (var i = 0; i < widths.Length; i++)
            {
                var kind = kinds[i];
                var chip = Kit.Button(chrome, x, 14, widths[i], h, names[i], () => { st.Filter = kind; Build(); }, ts);
                chip.name = "Chip " + names[i];
                chip.SetOn(st.Filter == kind);
                chip.Interactable = kind == FlagBoard.All || FlagBoard.Count(orderFlags, kind) > 0 || st.Filter == kind;
                x += widths[i] + gap;
            }
            chipsBottom = 14 + h;
        }

        /// <summary>The y under the chips (0 when none are shown): a card keeps below it.</summary>
        float chipsBottom;

        /// <summary>The orders of a system on its card (kind icon and name, three at most) and the way there; returns the y under them. Nothing when no order is there.</summary>
        float OrdersBlock(Transform card, int system, float x, float y, float inner)
        {
            var id = plan.Systems[system].Id;
            var local = orderFlags.FindAll(f => f.System == id);
            if (local.Count == 0) return y;
            Say(card, "Orders", x, y, Palette.Label, ts * .9f);
            y += UiFont.Cap * ts * .9f + 5;
            for (var i = 0; i < local.Count && i < 3; i++)
            {
                var icon = Kit.Icon(card, FlagIcon(local[i].Kind), x + 6 * ts, y + UiFont.Cap * ts * .45f, .5f * ts);
                icon.color = FlagColour(local[i].Kind);
                y = Paragraph(card, local[i].Title, x + 17 * ts, y, inner - 17 * ts, local[i].Tracked ? Palette.White : Palette.Menu, ts * .9f) + 1;
            }
            if (local.Count > 3) { Say(card, "+" + (local.Count - 3) + " more", x + 17 * ts, y, Palette.Dim, ts * .9f); y += UiFont.Cap * ts * .9f + 5; }
            if (system != here)
            {
                var route = here >= 0 ? plan.Route(here, system) : null;
                var jumps = MapPlan.Jumps(route);
                var words = jumps < 0 ? "No way from here: another galaxy." : "Route: " + jumps + (jumps == 1 ? " jump, 1 fuel cell" : " jumps, " + jumps + " fuel cells");
                y = Paragraph(card, words, x, y, inner, jumps < 0 ? Palette.Bad : Palette.Chosen, ts * .9f) + 2;
            }
            return y + 4;
        }
    }
}
