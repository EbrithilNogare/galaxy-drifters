using System.Collections.Generic;
using GD.Core.Sim;
using GD.Core.View;
using GD.Features.Map.Sim;
using GD.UI;
using UnityEngine;
using UnityEngine.UI;

namespace GD.Features.Map.View
{
    /// <summary>The system you are in (the System level): a tilted drawing of its star and orbits, the planets with names, the belt as a ring of dots in the colours of the system's two ores (more dots where the rocks are richer),
    /// the station on its body and you pulsing beside it, and a disc of what is round you now (the ships, the station; the HUD's marks, seen from farther away). Orbits are squeezed, the square root of the real distance, so Saturn fits:
    /// the screen says so once. Everything comes from the HUD's sketch of the system (Sol tells it), the chart and the live marks.</summary>
    public sealed partial class MapScreen
    {
        readonly List<MapMark> marks = new List<MapMark>();
        MapDots disc, rocks;
        float discRadius, nextAround;

        float DiscRadius => big ? 80 : 56;

        static Color32 BodyColour(string kind) => kind == "terran" ? Palette.Hex("#6fa8ff") : kind == "gas" ? Palette.Hex("#e0b878") : Palette.Hex("#b8b0a4");

        string OreName(string id) { foreach (var r in view.Data.Get(Resource.Topic())) if (r.Id == id) return r.Name; return id; }

        Color32 OreColour(string id) { foreach (var r in view.Data.Get(Resource.Topic())) if (r.Id == id) return Palette.Hex(r.Color); return Palette.Dim; }

        void SystemLayer()
        {
            var sketch = view.Hud.Here;
            if (sketch == null || here < 0) { Say(clip, "The ship does not know where it is.", W / 2f, H / 2f, Palette.Dim, ts, .5f); return; }
            var node = plan.Systems[here];
            int side = big ? 190 : 110;
            float colW = big ? 270 : 170, left = 16, right = W - side - colW - 12, cx = (left + right) / 2f, cy = H / 2f + (big ? 24 : 14), tilt = .4f;
            Say(clip, sketch.Name, 16, 14, Palette.Ink, big ? 2.4f : 2f);
            Say(clip, "Orbits squeezed: the square root of the distance.", 16, 14 + (big ? 30 : 22), Palette.Dim);
            float maxAu = 0.1f;
            foreach (var b in sketch.Bodies) maxAu = Mathf.Max(maxAu, b.Au);
            float k = ((right - left) / 2f - 8) / Mathf.Sqrt(maxAu);
            var scale = big ? 1.4f : 1f;
            Halo(clip, cx, cy, 120 * scale, Palette.A(Palette.Hex("#ffe9b0"), .45f));
            Dot(clip, cx, cy, 15 * scale, Palette.Hex("#fff2cc"));
            var lines = Kit.Rect("Orbits", clip, 0, 0, W, H).gameObject.AddComponent<MapLines>();
            lines.raycastTarget = false;
            var seed = 7u;
            for (var i = 0; i < sketch.Bodies.Length; i++)
            {
                var b = sketch.Bodies[i];
                float a = k * Mathf.Sqrt(b.Au), c = a * tilt;
                Orbit(lines, cx, cy, a, c, b.Kind == "belt" ? .1f : .3f);
                if (b.Kind == "belt") { Belt(cx, cy, a, c, node, ref seed); Say(clip, b.Name.ToUpperInvariant(), cx - a - 8, cy - UiFont.Cap * ts * .45f, Palette.Dim, ts * .9f, 1f); continue; }   // the label is at the left end of its orbit: Earth's and Jupiter's labels are elsewhere
                var angle = .75f + i * 2.31f;
                float px = cx + a * Mathf.Cos(angle), py = cy + c * Mathf.Sin(angle), size = (b.Kind == "gas" ? 13 : b.Kind == "terran" ? 10 : 7) * scale;
                Halo(clip, px, py, size * 3f, Palette.A(BodyColour(b.Kind), .35f));
                Dot(clip, px, py, size, BodyColour(b.Kind));
                var lift = b.Station ? size * 1.7f : size / 2f;
                Say(clip, b.Name.ToUpperInvariant(), px, py + lift + 3, Palette.Menu, ts, .5f);
                if (b.Station) Station(px, py, size, b.Name);
            }
            Facts(right + 12, node, colW);
            Around();
        }

        /// <summary>An orbit as a thin polyline (an ellipse: the system is seen tilted).</summary>
        static void Orbit(MapLines lines, float cx, float cy, float a, float c, float alpha)
        {
            const int n = 96;
            var last = new Vector2(cx + a, cy);
            for (var i = 1; i <= n; i++)
            {
                var angle = i * Mathf.PI * 2f / n;
                var p = new Vector2(cx + a * Mathf.Cos(angle), cy + c * Mathf.Sin(angle));
                lines.Add(last, p, 1f, Palette.A(Palette.Holo, alpha));
                last = p;
            }
        }

        void Station(float px, float py, float size, string body)
        {
            Dot(clip, px + size * .9f, py - size * .9f, 5 * (big ? 1.4f : 1f), Palette.Hex("#c8d0dc"));
            var ring = Ring(clip, px, py, size * 3.2f, size * 3.2f, .07f, Palette.Holo);
            Pulse(ring, size * 3.2f);
            Say(clip, "You are near " + body, px - size * 1.8f, py - UiFont.Cap * ts * .45f, Palette.Holo, ts * .9f, 1f);   // left of the ring: right of it the belt's rocks are
        }

        /// <summary>The belt: dots round its ellipse, each in one of the two ores' colours; richer rocks, more dots.</summary>
        void Belt(float cx, float cy, float a, float c, StarNode node, ref uint seed)
        {
            if (rocks == null) { rocks = Kit.Rect("Rocks", clip, 0, 0, W, H).gameObject.AddComponent<MapDots>(); rocks.raycastTarget = false; }   // one mesh for the whole belt
            var n = Mathf.RoundToInt(120 + 110 * node.Rich);
            for (var i = 0; i < n; i++)
            {
                seed = seed * 1664525u + 1013904223u; var r1 = (seed >> 8 & 0xFFFF) / 65535f;
                seed = seed * 1664525u + 1013904223u; var r2 = (seed >> 8 & 0xFFFF) / 65535f;
                var angle = r1 * Mathf.PI * 2f; var spread = 1f + (r2 - .5f) * .16f;
                rocks.Add(cx + a * spread * Mathf.Cos(angle), cy + c * spread * Mathf.Sin(angle), (2.2f + 2f * r2) * (big ? 1.3f : 1f), Palette.A(OreColour(node.Ores[i % 2]), .95f));
            }
        }

        /// <summary>The words beside the orbits: the ores and how rich the rocks are, the zone, what the zone means, the rule of the system.</summary>
        void Facts(float x, StarNode node, float w)
        {
            w = Mathf.Min(w, W - 2 * DiscRadius - (big ? 84 : 48) - x - 12);   // the disc of ships is at the bottom of this column's right side
            float y = big ? 190 : 120;
            Say(clip, "Ore here", x, y, Palette.Label);
            y += UiFont.Cap * ts + 8;
            foreach (var o in node.Ores)
            {
                Dot(clip, x + 5 * ts, y + UiFont.Cap * ts / 2f, 8 * ts, OreColour(o));
                Say(clip, OreName(o), x + 14 * ts, y, Palette.White);
                y += UiFont.Cap * ts + 6;
            }
            Say(clip, "Rocks pay x" + node.Rich.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture), x, y + 2, Palette.GoldText);
            y += UiFont.Cap * ts + 14;
            if (view.Hud.TryZone(node.Zone, out var zone))
            {
                Say(clip, zone.Name, x, y, zone.Color);
                y += UiFont.Cap * ts + 6;
                y = Paragraph(clip, FirstSentence(zone.Rule), x, y, w, Palette.Dim, ts * .9f) + 6;
            }
            if (node.Rule.Length > 0) Paragraph(clip, MapText.Rule(node.Rule), x, y, w, Palette.Bad, ts * .9f);
        }

        /// <summary>The disc of what is round you: the HUD's marks (ships, angry ships, the station) at this scale, you in the middle. Its dots follow the Sim five times a second.</summary>
        void Around()
        {
            discRadius = DiscRadius;
            float x = W - discRadius - (big ? 84 : 48), y = H - discRadius - (big ? 66 : 44);   // clear of the web page's fullscreen key in the corner
            Halo(clip, x, y, discRadius * 2.6f, Palette.A(Palette.Holo, .12f));
            var glass = Centered("Around", clip, x, y, discRadius * 2, discRadius * 2).gameObject.AddComponent<Image>();
            glass.sprite = Frames.Disc(); glass.color = Palette.A(Palette.Glass, .9f); glass.raycastTarget = false;
            for (var r = 1; r <= 3; r++) Ring(clip, x, y, discRadius * 2 * r / 3f, discRadius * 2 * r / 3f, .02f, Palette.A(Palette.Holo, .16f));
            Ring(clip, x, y, discRadius * 2, discRadius * 2, .03f, Palette.A(Palette.Holo, .7f));
            disc = Centered("Marks", clip, x, y, discRadius * 2, discRadius * 2).gameObject.AddComponent<MapDots>();
            disc.raycastTarget = false;
            Dot(clip, x, y, 6 * (big ? 1.4f : 1f), Palette.Holo);
            Say(clip, "Around you", x, y + discRadius + 6, Palette.Label, ts, .5f);
            Say(clip, tune.AroundCells.ToString("0", System.Globalization.CultureInfo.InvariantCulture) + " cells", x, y + discRadius + 6 + UiFont.Cap * ts + 4, Palette.Dim, ts * .9f, .5f);
            nextAround = 0f;
            Marks(0f);
        }

        /// <summary>Puts the marks on the disc (every 0.2 s).</summary>
        void Marks(float dt)
        {
            if (disc == null) return;
            nextAround -= dt;
            if (nextAround > 0f) return;
            nextAround = .2f;
            var sim = view.Driver.Sim;
            marks.Clear();
            var me = Vec2.Zero;
            if (sim != null)
            {
                view.Hud.CollectMarks(sim, view.Player, marks);   // the station
                if (sim.World.Bodies.Has(view.Player)) me = sim.World.Bodies.Get(view.Player).Pos;
                for (var id = 1; id < sim.World.NextId; id++)   // the ships, as the HUD's small map takes them
                    if (sim.World.Npcs.Has(id) && sim.World.Bodies.Has(id))
                        marks.Add(new MapMark { Pos = sim.World.Bodies.Get(id).Pos, Kind = view.Hud.IsAngry(sim, id) ? MapKind.Angry : MapKind.Ship });
            }
            disc.Clear();
            foreach (var m in marks)
            {
                var d = new Vector2(m.Pos.X - me.X, -(m.Pos.Y - me.Y)) * (discRadius / tune.AroundCells);
                if (d.magnitude > discRadius) continue;
                var size = m.Kind == MapKind.Station ? Mathf.Max(9f, m.Radius * discRadius / tune.AroundCells * 2f) : 4f * (big ? 1.5f : 1f);
                disc.Add(discRadius + d.x, discRadius + d.y, size, m.Kind == MapKind.Station ? Palette.Hex("#6b7686") : m.Kind == MapKind.Angry ? Palette.Chosen : Palette.Hex("#c8d0dc"));
            }
        }
    }
}
