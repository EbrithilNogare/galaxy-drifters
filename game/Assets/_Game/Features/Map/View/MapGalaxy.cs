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
        /// <summary>The middle of the galaxy's picture on the Galaxy level (stage units): where the zoom from the four galaxies lands.</summary>
        Vector2 galaxyCentre;

        /// <summary>Puts one galaxy's stars and links into <paramref name="parent"/>, scaled to fit the box (left, top, width, height) and centred in it; returns where a system of it is. <paramref name="px"/>: real pixels per unit of the parent.</summary>
        Vector2[] Draw(Transform parent, int g, float left, float top, float w, float h, bool detail, float px, out Rect used)
        {
            var gal = plan.Galaxies[g];
            var b = plan.Bounds(gal.Id);
            b = (b.x0 - .7f, b.y0 - .7f, b.x1 + .7f, b.y1 + .7f);   // a margin, so the ends of the arms are in the picture
            float bw = b.x1 - b.x0, bh = b.y1 - b.y0, scale = Mathf.Min(w / bw, h / bh);
            float ox = left + (w - bw * scale) / 2f, oy = top + (h - bh * scale) / 2f;
            used = new Rect(ox, oy, bw * scale, bh * scale);
            Vector2 P(float x, float y) => new Vector2(ox + (x - b.x0) * scale, oy + (y - b.y0) * scale);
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
            int top = big ? 70 : 44, side = big ? 190 : 110;
            var where = Draw(layer, g, 20, top, W - 2 * 20 - (side - 20), H - top - 30, true, PixelsPerUnit(), out var used);
            galaxyCentre = used.center;
            Say(layer, gal.Name, 16, 14, Palette.Ink, big ? 2.4f : 2f);
            Say(layer, Charted(gal) ? "Charted. Press a star." : "No charts. Stars only.", 16, 14 + (big ? 30 : 22), Palette.Dim);
            starWhere = where;
            RouteLines(where);
            foreach (var s in plan.SystemsOf(gal.Id)) Star(layer, s, where[s], Charted(gal), true);
            Flags(where);
        }

        /// <summary>One star of a galaxy at <paramref name="p"/>: a soft glow in the zone's colour, a bright core, the black hole's dark disc, the pulsing ring of "you", the orange ring of the one whose card is open, its name, and a press.</summary>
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
            if (full && s == st.SystemPicked) Ring(parent, p.x, p.y, 28 * k, 28 * k, .08f, Palette.Chosen);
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
