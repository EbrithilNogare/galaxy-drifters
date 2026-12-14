using System.Collections.Generic;
using GD.Core.Sim;
using GD.Core.View;
using GD.Features.Map.Sim;
using GD.UI;
using UnityEngine;
using UnityEngine.UI;

namespace GD.Features.Map.View
{
    /// <summary>The system you are in (the System level): a tilted drawing of its star and orbits, the planets where they are today (the angles the feature that lays out the system gives) with names, the belt as a ring of grey rocks,
    /// an ore icon of each ore beside the places it can really be mined (decisions 2026-12-14: only what is there; the fields the feature that makes the rocks tells), the station on its body and you pulsing beside it, how many ships are
    /// in the system, and a disc of what is round you now (the ships, the station; the HUD's marks, seen from farther away). A drag turns the drawing round its star (<see cref="MapState.Spin"/>). Orbits are squeezed, the square root
    /// of the real distance, so Saturn fits: the screen says so once. Everything comes from the HUD's sketch of the system, the chart and the live Sim.</summary>
    public sealed partial class MapScreen
    {
        const float Tilt = .4f;

        readonly List<MapMark> marks = new List<MapMark>();
        MapDots disc, rocks;
        RectTransform spin;
        UiText shipCount;
        float discRadius, nextAround, orbitX, orbitY, orbitK;

        float DiscRadius => big ? 80 : 56;

        /// <summary>The ships in the system now, yours too (the Sim's ships and NPCs that are in its space: one docked at the station is not).</summary>
        public int ShipsHere { get; private set; }

        static Color32 BodyColour(string kind) => kind == "terran" ? Palette.Hex("#6fa8ff") : kind == "gas" ? Palette.Hex("#e0b878") : Palette.Hex("#b8b0a4");

        string OreName(string id) { foreach (var r in view.Data.Get(Resource.Topic())) if (r.Id == id) return r.Name; return id; }

        Color32 OreColour(string id) { foreach (var r in view.Data.Get(Resource.Topic())) if (r.Id == id) return Palette.Hex(r.Color); return Palette.Dim; }

        void SystemLayer()
        {
            var sketch = view.Hud.Here;
            if (sketch == null || here < 0) { Say(clip, "The ship does not know where it is.", W / 2f, H / 2f, Palette.Dim, ts, .5f); return; }
            if (float.IsNaN(st.Spin)) st.Spin = tune.SpinStart * Mathf.Deg2Rad;
            var node = plan.Systems[here];
            int side = big ? 190 : 110;
            float colW = big ? 270 : 170, left = 16, right = W - side - colW - 12, cx = (left + right) / 2f, cy = H / 2f + (big ? 24 : 14);
            orbitX = cx; orbitY = cy;
            var turner = Kit.Rect("Turn", clip, 0, 0, W, H).gameObject.AddComponent<Image>();   // under everything: a drag anywhere on the stage turns the system
            turner.color = new Color32(0, 0, 0, 0); turner.raycastTarget = true;
            turner.gameObject.AddComponent<MapSpin>().Init(this);
            Say(clip, sketch.Name, 16, 14, Palette.Ink, big ? 2.4f : 2f);
            Say(clip, "Orbits squeezed: the square root of the distance. Drag to turn it.", 16, 14 + (big ? 30 : 22), Palette.Dim);
            shipCount = Say(clip, "", 16, 14 + (big ? 30 : 22) + UiFont.Cap * ts + 8, Palette.Label);
            float maxAu = 0.1f;
            foreach (var b in sketch.Bodies) maxAu = Mathf.Max(maxAu, b.Au);
            orbitK = ((right - left) / 2f - 8) / Mathf.Sqrt(maxAu);
            var scale = big ? 1.4f : 1f;
            Halo(clip, cx, cy, 120 * scale, Palette.A(Palette.Hex("#ffe9b0"), .45f));
            Dot(clip, cx, cy, 15 * scale, Palette.Hex("#fff2cc"));
            var lines = Kit.Rect("Orbits", clip, 0, 0, W, H).gameObject.AddComponent<MapLines>();
            lines.raycastTarget = false;
            var seed = 7u;
            foreach (var b in sketch.Bodies)
            {
                float a = orbitK * Mathf.Sqrt(b.Au), c = a * Tilt;
                Orbit(lines, cx, cy, a, c, b.Kind == "belt" ? .1f : .3f);
                if (b.Kind != "belt") continue;
                Belt(cx, cy, a, c, node, ref seed);   // the belt is round: it looks the same however the system is turned
                var belt = Label(clip, b.Name.ToUpperInvariant(), Palette.Dim);   // outside the rocks, at the belt's left end
                belt.Place(cx - a * 1.1f - 6 - belt.W / 2f, cy - belt.H / 2f);
                beltRect = belt.Rect;
            }
            spin = Kit.Rect("Spin", clip, 0, 0, W, H);
            Planets();
            Layout();
            Facts(right + 12, node, colW);
            Around();
        }

        /// <summary>A name on a small glass plate (the GUI's banner), so it reads over the belt's rocks and the orbits; placed by its middle.</summary>
        sealed class Plate
        {
            public RectTransform Rt;
            public float W, H, X, Y;
            public Rect Rect => new Rect(X - W / 2f, Y, W, H);
            public void Place(float centreX, float top) { X = centreX; Y = top; Rt.anchoredPosition = new Vector2(Pixel.Round(centreX - W / 2f), -Pixel.Round(top)); }
        }

        Plate Label(Transform parent, string words, Color32 colour)
        {
            var size = ts * .9f;
            var pill = Kit.Banner(parent, words, 0, 0, colour, size);
            pill.raycastTarget = false;
            return new Plate { Rt = pill.rectTransform, W = pill.rectTransform.sizeDelta.x, H = pill.rectTransform.sizeDelta.y };
        }

        /// <summary>One body on the drawing: its group (dot, halo, the station's ring, the ore icons, drawn round its middle) and its name plate; a drag only moves them (<see cref="Layout"/>).</summary>
        sealed class Drawn
        {
            public SketchBody Body;
            public int Index;
            public float Size;
            public RectTransform Group;
            public Plate Name;
            public int Ores;
        }

        readonly List<Drawn> drawn = new List<Drawn>();
        readonly List<Rect> taken = new List<Rect>();
        Rect beltRect;

        /// <summary>The planets, the station and the ore icons, made once for the level (each round its own middle); their names on plates.</summary>
        void Planets()
        {
            drawn.Clear();
            var sketch = view.Hud.Here;
            var scale = big ? 1.4f : 1f;
            for (var i = 0; i < sketch.Bodies.Length; i++)
            {
                var b = sketch.Bodies[i];
                if (b.Kind == "belt") continue;
                var size = (b.Kind == "gas" ? 13 : b.Kind == "terran" ? 10 : 7) * scale;
                var group = Kit.Rect(b.Name, spin, 0, 0, 0, 0);
                Halo(group, 0, 0, size * 3f, Palette.A(BodyColour(b.Kind), .35f));
                Dot(group, 0, 0, size, BodyColour(b.Kind));
                if (b.Station) Station(group, size);
                var ores = FieldOres(b.Name, b.Station);
                for (var o = 0; o < ores.Count; o++) OreIcon(group, size * 1.7f + 8 * ts + o * 18 * ts, -size * .3f, ores[o]);
                var name = Label(spin, b.Station ? "You are near " + b.Name : b.Name.ToUpperInvariant(), b.Station ? Palette.Holo : Palette.Menu);   // the station's planet is named by "You are near"
                drawn.Add(new Drawn { Body = b, Index = i, Size = size, Group = group, Name = name, Ores = ores.Count });
            }
        }

        /// <summary>Puts every body where today's angle turned by <see cref="MapState.Spin"/> puts it and its name where it is clear of the dots, the icons, the belt's name and the names before it.</summary>
        void Layout()
        {
            taken.Clear();
            taken.Add(beltRect);
            var scale = big ? 1.4f : 1f;
            foreach (var d in drawn)
            {
                var (px, py) = Where(d.Body, d.Index);
                d.Group.anchoredPosition = new Vector2(px, -py);
                var ring = d.Body.Station ? d.Size * 1.6f : d.Size / 2f + 1f;   // the dot (its size is its width), or the ring round you
                taken.Add(new Rect(px - ring, py - ring, 2 * ring, 2 * ring));
                if (d.Ores > 0) taken.Add(new Rect(px + d.Size * 1.7f, py - d.Size * .3f - 9 * ts, 8 * ts + d.Ores * 18 * ts, 18 * ts));
            }
            foreach (var d in drawn)
            {
                var (px, py) = Where(d.Body, d.Index);
                var r = Free(d.Body.Station ? px - d.Size * 1.8f - d.Name.W / 2f : px, d.Body.Station ? py - d.Name.H / 2f : py + d.Size / 2f + 3, d.Name.W, d.Name.H, d.Body.Station ? -1 : 1);
                d.Name.Place(r.center.x, r.y);
            }
        }

        /// <summary>Where a body is drawn: on its orbit at today's angle (or a made-up one when the feature gives none), turned by <see cref="MapState.Spin"/>, counter-clockwise with north up.</summary>
        (float x, float y) Where(SketchBody b, int i)
        {
            float a = orbitK * Mathf.Sqrt(b.Au), c = a * Tilt;
            var angle = (float.IsNaN(b.Angle) ? .75f + i * 2.31f : b.Angle) + st.Spin;
            return (orbitX + a * Mathf.Cos(angle), orbitY - c * Mathf.Sin(angle));
        }

        /// <summary>A plate <paramref name="w"/> by <paramref name="h"/> whose middle is <paramref name="x"/> and top <paramref name="y"/>, moved a line at a time in <paramref name="way"/> (1 down, -1 up) until it overlaps nothing
        /// placed before (at most five lines); the place is then taken.</summary>
        Rect Free(float x, float y, float w, float h, int way)
        {
            var r = new Rect(x - w / 2f, y, w, h);
            for (var tries = 0; tries < 5 && taken.Exists(t => t.Overlaps(r)); tries++) r.y += way * (h + 2f);
            taken.Add(r);
            return r;
        }

        /// <summary>The ores that can be mined beside that body (the fields of this system the HUD was told of; a field with no body is round the station).</summary>
        List<string> FieldOres(string body, bool station)
        {
            var ores = new List<string>();
            var id = view.Hud.Here.Id;
            foreach (var f in view.Hud.Fields)
                if (f.System == id && (f.Body == body || f.Body == null && station))
                    foreach (var o in f.Ores) if (!ores.Contains(o)) ores.Add(o);
            return ores;
        }

        /// <summary>An ore's icon: a rock with a vein in the ore's colour (one icon, tinted by data/resources.json).</summary>
        void OreIcon(Transform parent, float cx, float cy, string ore)
        {
            Halo(parent, cx, cy, 22 * ts, Palette.A(OreColour(ore), .25f));
            Kit.Icon(parent, "Ore", cx, cy, .75f * ts).color = OreColour(ore);
        }

        /// <summary>Turns the drawing by <paramref name="radians"/> (a drag round the star, times data/maptuning.json spinGain).</summary>
        internal void Turn(float radians)
        {
            if (spin == null || Mathf.Abs(radians) < 1e-4f) return;
            st.Spin = Mathf.Repeat(st.Spin + radians * tune.SpinGain, 2f * Mathf.PI);
            Layout();   // the same objects, moved
        }

        /// <summary>The angle of a point of the stage (GUI units from its top-left corner) round the star, as the tilted drawing shows it.</summary>
        internal float AngleAt(Vector2 stage) => Mathf.Atan2(-(stage.y - orbitY) / Tilt, stage.x - orbitX);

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

        /// <summary>The station beside its planet (a small grey dot) and the ring that beats round you, in the planet's group.</summary>
        void Station(Transform group, float size)
        {
            Dot(group, size * .9f, -size * .9f, 5 * (big ? 1.4f : 1f), Palette.Hex("#c8d0dc"));
            var ring = Ring(group, 0, 0, size * 3.2f, size * 3.2f, .07f, Palette.Holo);
            Pulse(ring, size * 3.2f);
        }

        /// <summary>The belt: grey rocks round its ellipse, more where the chart says they are richer (what they hold is shown only where it can be mined).</summary>
        void Belt(float cx, float cy, float a, float c, StarNode node, ref uint seed)
        {
            if (rocks == null) { rocks = Kit.Rect("Rocks", clip, 0, 0, W, H).gameObject.AddComponent<MapDots>(); rocks.raycastTarget = false; }   // one mesh for the whole belt
            var n = Mathf.RoundToInt(120 + 110 * node.Rich);
            for (var i = 0; i < n; i++)
            {
                seed = seed * 1664525u + 1013904223u; var r1 = (seed >> 8 & 0xFFFF) / 65535f;
                seed = seed * 1664525u + 1013904223u; var r2 = (seed >> 8 & 0xFFFF) / 65535f;
                var angle = r1 * Mathf.PI * 2f; var spread = 1f + (r2 - .5f) * .16f;
                rocks.Add(cx + a * spread * Mathf.Cos(angle), cy + c * spread * Mathf.Sin(angle), (2.2f + 2f * r2) * (big ? 1.3f : 1f), Palette.A(Palette.Hex("#8b8f95"), .45f + .35f * r2));
            }
        }
    }
}
