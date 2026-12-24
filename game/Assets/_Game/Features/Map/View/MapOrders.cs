using System.Collections.Generic;
using GD.Core.Sim;
using GD.Features.Map.Sim;
using GD.UI;
using UnityEngine;
using UnityEngine.UI;

namespace GD.Features.Map.View
{
    /// <summary>The orders on the Universe (design 03 "Chart Table"): a flag planted on every system that holds the open step of an order or a contract, a glass tag on a pole in the kind's colour with its icon (collect, deliver, hunt, find) and,
    /// when several orders are in the system, one flag with their count; the tracked order's flag is lit. A press on a flag picks its system: the plate lists
    /// its orders and the way there (jumps, one fuel cell each), the way is drawn dashed on the map. The steps come from <c>HudSlots.Flags</c> (Core): the Map knows no feature that gives orders.</summary>
    public sealed partial class MapScreen
    {
        readonly List<OrderFlag> orderFlags = new List<OrderFlag>();
        List<FlagSpot> spots = new List<FlagSpot>();

        /// <summary>The flags drawn on the Universe now (pictures and tests).</summary>
        public IReadOnlyList<FlagSpot> Spots => spots;

        /// <summary>The colour of a kind of order: collect amber, deliver green, hunt red, find pale violet.</summary>
        public static Color32 FlagColour(string kind) =>
            kind == FlagKinds.Deliver ? Palette.Good : kind == FlagKinds.Hunt ? Palette.Bad : kind == FlagKinds.Find ? Palette.LodeText : Palette.Amber;

        /// <summary>The icon of a kind of order (the UI kit's).</summary>
        public static string FlagIcon(string kind) =>
            kind == FlagKinds.Deliver ? "Deliver" : kind == FlagKinds.Hunt ? "Hunt" : kind == FlagKinds.Find ? "Find" : "Collect";

        /// <summary>Reads the steps of the orders again and groups them by system (each time the Universe is made).</summary>
        void ReadFlags()
        {
            orderFlags.Clear();
            if (view.Driver.Sim != null) view.Hud.CollectFlags(view.Driver.Sim, view.Player, orderFlags);
            spots = FlagBoard.Spots(plan, orderFlags);
        }

        /// <summary>The way from the system you are in to the one picked, when it holds a flag; drawn under the stars as dashes in the orange of what you aimed at.</summary>
        void RouteLines(Transform canvas)
        {
            var route = RouteTo(st.SystemPicked);
            if (route == null || route.Length < 2) return;
            var lines = MapLinks.Make(canvas, "Route", one.W, one.H, glow.Links);
            for (var i = 1; i < route.Length; i++) lines.Add(canvasAt[route[i - 1]], canvasAt[route[i]], big ? 3.4f : 2.4f, Palette.Chosen, 7 * ts, 5 * ts);
        }

        int[] RouteTo(int system) => here >= 0 && system >= 0 && system != here && orderFlags.Exists(f => f.System == plan.Systems[system].Id) ? plan.Route(here, system) : null;

        /// <summary>The width of the "x3" of a flag with several orders, 0 for one.</summary>
        float FlagCountWidth(FlagSpot spot) => spot.Count > 1 ? UiFont.WidthUnits("x" + spot.Count, ts) : 0f;

        /// <summary>The parts of a flag that move when the words are laid out for another zoom.</summary>
        readonly List<(RectTransform tag, RectTransform pole)> flags = new List<(RectTransform, RectTransform)>();

        /// <summary>One flag, on top of the stars: a pole from the star and a glass tag in the kind's colour with its icon, and the count when several orders are there; its press picks the system (at least a finger wide on a phone). On a desktop the tag stands
        /// over its star; on a low stage it takes a free spot round it, so it hides no other star or name (<see cref="MapLabels"/>). Its place is given by <see cref="LayFlag"/>.</summary>
        void Flag(Transform canvas, FlagSpot spot)
        {
            var id = plan.Systems[spot.System].Id;
            var pin = Pin(canvas, "Flag pin " + id, canvasAt[spot.System]);
            var colour = FlagColour(spot.Kind);
            var picked = spot.System == st.SystemPicked;
            var (w, h) = MapGeometry.FlagTag(Low, big, tapMin, ts, FlagCountWidth(spot));
            var pole = Kit.Rect("Pole", pin, 0, 0, 2, 1);
            pole.pivot = new Vector2(.5f, 0f);
            var stick = pole.gameObject.AddComponent<Image>();
            stick.color = picked ? Palette.Chosen : Palette.A(colour, spot.Tracked ? 1f : .8f); stick.raycastTarget = false;
            var parent = Kit.Rect("Tag", pin, 0, 0, w, h);
            if (spot.Tracked) Kit.Glow(parent, 0, 0, w, h, 5, Palette.A(colour, .55f), big ? 8 : 5);
            var tag = Kit.Cut(parent, 0, 0, w, h, 5, spot.Tracked ? FrameStyle.Tint(colour, 1f, .55f) : FrameStyle.Tint(colour, picked ? 1f : .7f, .16f));
            tag.name = "Flag " + id;
            var icon = Kit.Icon(tag.transform, FlagIcon(spot.Kind), h / 2f + 1, h / 2f, (h - 8) / Icons.Size);
            icon.color = spot.Tracked ? Palette.White : colour;
            if (spot.Count > 1) Say(tag.transform, "x" + spot.Count, h + 2 * ts, (h - UiFont.Cap * ts) / 2f, spot.Tracked ? Palette.White : Palette.Ink);
            Hit(parent, w / 2f, h / 2f, Mathf.Max(w, h), () => Pick(spot.System)).name = "Hit flag " + id;
            flags.Add((parent, pole));
        }

        /// <summary>Puts flag <paramref name="i"/> beside its star for the zoom the level is laid out at: only transforms change.</summary>
        void LayFlag(int i)
        {
            var spot = spots[i];
            var (tag, pole) = flags[i];
            var star = starWhere[spot.System];
            float w = tag.sizeDelta.x, h = tag.sizeDelta.y, high = h + 8 * ts;
            Vector2 at, from, to;   // from the star, y down: the tag's corner, the ends of the pole
            if (Low)
            {
                var free = laidTags[spot.System].Value;
                at = new Vector2(free.X, free.Y); from = Vector2.zero;
                to = new Vector2(Mathf.Clamp(0f, free.X, free.Right), Mathf.Clamp(0f, free.Y, free.Bottom));
            }
            else
            {
                at = new Vector2(LeftIsBetter(spot.System, star, w, h, star.y - high) ? -w : 0f, -high);
                from = new Vector2(0f, -6 * ts); to = new Vector2(0f, -high);
            }
            tag.anchoredPosition = new Vector2(at.x, -at.y);
            var way = to - from;
            pole.anchoredPosition = new Vector2(from.x, -from.y);
            pole.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(-way.x, -way.y) * Mathf.Rad2Deg);
            pole.localScale = new Vector3(1f, way.magnitude, 1f);
            flagRects.Add(new Rect(star.x + at.x - 2, star.y + at.y - 2, w + 4, (Low ? h : high) + (Low ? 4 : 2)));
        }

        /// <summary>Whether the tag fits better to the left of its pole: fewer other stars and names of stars under it than to the right (ties go right).</summary>
        bool LeftIsBetter(int system, Vector2 p, float w, float h, float y)
        {
            var k = big ? 1.5f : 1f;
            float Crowd(float x0)
            {
                var tag = new Rect(x0, y, w, h);
                var n = 0;
                for (var s = 0; s < starWhere.Length; s++)
                {
                    var q = starWhere[s];
                    if (s == system) continue;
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
