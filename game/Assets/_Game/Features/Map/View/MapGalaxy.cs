using GD.Features.Map.Sim;
using GD.UI;
using UnityEngine;
using UnityEngine.UI;

namespace GD.Features.Map.View
{
    /// <summary>One galaxy (the Galaxy level): its stars as the dot-matrix hologram in its own shape over the whole stage (<see cref="MapStars"/>), the jump links as thin lines of light, every system a star in its zone's colour, the black hole a dark disc with a lit rim, and you ringed
    /// and pulsing. A galaxy without charts shows its stars but no names. The links out of the system you are in are dashed and brighter: they are the routes that will open with the jump drive (M6).</summary>
    public sealed partial class MapScreen
    {
        /// <summary>The middle and the width of the galaxy's picture on the Galaxy level (stage units): where the zoom from the four galaxies lands.</summary>
        Vector2 galaxyCentre;
        float galaxyWidth;

        /// <summary>The mark round the picked system, and where its hexagon is (the plate keeps off it).</summary>
        MapHexChase chase;
        float hexY, hexR;

        /// <summary>The width of the level keys at the right.</summary>
        int Keys => big ? tapMin : 40;

        /// <summary>A stage as low as a phone's: the plate has a column of its own and the flags find a free spot between the stars.</summary>
        bool Low => MapGeometry.Low(W, H, big);

        /// <summary>Puts one galaxy's stars and links into <paramref name="parent"/>, scaled to fit the room and centred in it; returns where a system of it is. <paramref name="px"/>: real pixels per unit of the parent.</summary>
        Vector2[] Draw(Transform parent, int g, in Box room, bool detail, float px, out Rect used)
        {
            var gal = plan.Galaxies[g];
            var fit = GalaxyFit.Of(plan, gal.Id, room);
            used = new Rect(fit.Used.X, fit.Used.Y, fit.Used.W, fit.Used.H);
            Vector2 P(float x, float y) { var (sx, sy) = fit.At(x, y); return new Vector2(sx, sy); }
            var area = ((RectTransform)parent).sizeDelta;
            if (px > 0f) stars.Add(MapStars.Make(parent, area.x, area.y, SpecksOf(gal.Id), P, px, tune, gal.Id));
            var systems = plan.SystemsOf(gal.Id);
            var where = new Vector2[plan.Systems.Length];
            foreach (var s in systems) { var (x, y) = plan.Position(s); where[s] = P(x, y); }
            var lines = Kit.Rect("Links", parent, 0, 0, area.x, area.y).gameObject.AddComponent<MapLines>();
            lines.raycastTarget = false;
            foreach (var l in plan.Links(gal.Id))
            {
                var fromHere = l.A == here || l.B == here;
                if (fromHere && detail) lines.Dashed(where[l.A], where[l.B], 1.6f, Palette.A(Palette.Holo, .95f), 5, 4);
                else lines.Add(where[l.A], where[l.B], detail ? 1f : .8f, Palette.A(Palette.Holo, detail ? .3f : .35f));
            }
            return where;
        }

        void GalaxyLayer(int g)
        {
            ReadFlags();
            starNames.Clear(); flagRects.Clear();
            var gal = plan.Galaxies[g];
            var chips = orderFlags.Count > 0 ? ChipLayout(null) : W;
            var where = Draw(layer, g, MapGeometry.GalaxyRoom(W, H, big, Keys, chips), true, PixelsPerUnit(), out var used);
            galaxyCentre = used.center;
            galaxyWidth = used.width;
            Say(layer, gal.Name, 16, 14, Palette.Ink, big ? 2.4f : 2f);
            Say(layer, Charted(gal) ? "Charted. Press a star." : "No charts. Stars only.", 16, 14 + (big ? 30 : 22), Palette.Dim);
            starWhere = where;
            RouteLines(where);
            foreach (var s in plan.SystemsOf(gal.Id)) Star(layer, s, where[s], Charted(gal), true);
            Flags(where);
        }

        /// <summary>The name of a star and "You are here" under it, as a box (no size in a galaxy with no names).</summary>
        Box WordsOf(int s, Vector2 p, float k, bool charted)
        {
            if (!charted) return MapGeometry.NameBox(p.x, p.y, k, 0f, 0f);
            float cap = UiFont.Cap * ts, wide = UiFont.WidthUnits(plan.Systems[s].Name.ToUpperInvariant(), ts);
            if (s != here) return MapGeometry.NameBox(p.x, p.y, k, wide, cap);
            var w = Mathf.Max(wide, UiFont.WidthUnits("You are here", ts * .9f));
            var first = MapGeometry.NameBox(p.x, p.y, k, w, cap);
            return new Box(first.X, first.Y, first.W, MapGeometry.NameBox(p.x, p.y, k, w, cap, 1).Bottom - first.Y);
        }

        /// <summary>One star of a galaxy at <paramref name="p"/>: a soft glow in the zone's colour, a bright core, the black hole's dark disc, the pulsing ring of "you", the running hexagon (<see cref="MapHexChase"/>) round the one whose plate is open, its name, and a press.</summary>
        void Star(Transform parent, int s, Vector2 p, bool charted, bool full)
        {
            var node = plan.Systems[s];
            var tint = charted ? ZoneColour(node.Zone) : Palette.Hex("#6f86a8");
            var k = full ? (big ? 1.5f : 1f) : .5f;
            if (node.IsHole)
            {
                Halo(parent, p.x, p.y, 46 * k, Palette.A(Palette.Lode, .55f));
                Dot(parent, p.x, p.y, 13 * k, Palette.Hex("#020306"));
                Ring(parent, p.x, p.y, 15 * k, 15 * k, .09f, Palette.A(Palette.Lode, 1f));
                Ring(parent, p.x, p.y, 23 * k, 9 * k, .05f, Palette.A(Palette.LodeText, .7f));
            }
            else
            {
                Halo(parent, p.x, p.y, 30 * k, Palette.A(tint, .6f));
                Dot(parent, p.x, p.y, 7 * k, Color32.Lerp(tint, Palette.White, .7f));
            }
            if (s == here)
            {
                var ring = Ring(parent, p.x, p.y, 22 * k, 22 * k, .07f, Palette.Holo);
                Pulse(ring, 22 * k);
            }
            if (full && s == st.SystemPicked)
            {
                (hexY, hexR) = MapGeometry.HexAround(p.y, k, WordsOf(s, p, k, charted));
                chase = MapHexChase.Make(parent, p.x, hexY, hexR, k, Palette.Holo);
                chase.At(clock);
            }
            if (full && charted)
            {
                var name = node.Name.ToUpperInvariant();
                var label = Say(parent, name, p.x, p.y + 17 * k, s == st.SystemPicked ? Palette.ChosenText : s == here ? Palette.White : Palette.Menu, ts, .5f);
                label.name = "Name " + node.Id;
                var wide = UiFont.WidthUnits(name, ts);
                starNames.Add((label, new Rect(p.x - wide / 2f, p.y + 17 * k, wide, UiFont.Cap * ts), s));
                if (s == here)
                {
                    var here0 = Say(parent, "You are here", p.x, p.y + 17 * k + UiFont.Cap * ts + 4, Palette.Holo, ts * .9f, .5f);
                    var w2 = UiFont.WidthUnits("You are here", ts * .9f);
                    starNames.Add((here0, new Rect(p.x - w2 / 2f, p.y + 17 * k + UiFont.Cap * ts + 4, w2, UiFont.Cap * ts * .9f), s));
                }
            }
            if (full) Hit(parent, p.x, p.y, 44 * k, () => { st.SystemPicked = s; Build(); });
        }
    }
}
