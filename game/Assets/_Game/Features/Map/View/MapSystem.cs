using GD.Core.Sim;
using GD.Core.View;
using GD.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GD.Features.Map.View
{
    /// <summary>A tap on the system chart: the point of the stage it landed on.</summary>
    sealed class MapTap : MonoBehaviour, IPointerClickHandler
    {
        MapScreen screen;

        public void Init(MapScreen screen) => this.screen = screen;

        public void OnPointerClick(PointerEventData e)
        {
            var rt = (RectTransform)transform;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, e.position, e.pressEventCamera, out var local)) screen.TapAt(new Vector2(local.x, -local.y));
        }
    }

    /// <summary>The system you are in (the System level, where the map opens; decisions 2026-12-15): the whole system as one flat circle seen from straight above, north up, to scale (the play plane's cells; the system's circle
    /// and its chart come from the feature that lays it out, through <see cref="HudSlots.Here"/>). The star in the middle, the planets as marks on their orbits (pictures far below the plane: their places are the chart's, not to
    /// scale), the belt as a dashed ring, the station as a small mark with its name (beside its planet, which it circles), the rocks that can be picked up, every ship in its colour (you pulsing, friendly green, angry orange) and, while you fly somewhere, your course and its end.
    /// Names keep off one another and step aside while the course runs through them. A tap anywhere sends the move command point to move sends, to that point of the system (outside the rim: to the rim), and the map stays open while the ship flies: a tap elsewhere re-targets. Not draggable, no zoom gestures,
    /// no card of facts (that is the universe map's label).</summary>
    public sealed partial class MapScreen
    {
        MapDots rocks, ships;
        MapLines course;
        RectTransform you, target;
        float mapX, mapY, mapR, cellPx, nextLive;
        Vec2 middle;
        float radius;
        Color32 rockColour;

        /// <summary>The ships drawn on the chart now, yours too.</summary>
        public int ShipsHere { get; private set; }
        /// <summary>The rocks and wrecks drawn on the chart now.</summary>
        public int RocksHere { get; private set; }
        /// <summary>The point of the last tap on the chart (the move command it sent), for tests.</summary>
        public Vec2? LastTap { get; private set; }
        /// <summary>The chart's circle on the stage: its middle and radius (stage units), and how many units a cell is.</summary>
        public (Vector2 middle, float radius, float unitsPerCell) Circle => (new Vector2(mapX, mapY), mapR, cellPx);

        static Color32 BodyColour(string kind) => kind == "terran" ? Palette.Hex("#6fa8ff") : kind == "gas" ? Palette.Hex("#e0b878") : Palette.Hex("#b8b0a4");

        string OreName(string id) { foreach (var r in view.Data.Get(Resource.Topic())) if (r.Id == id) return r.Name; return id; }

        Color32 OreColour(string id) { foreach (var r in view.Data.Get(Resource.Topic())) if (r.Id == id) return Palette.Hex(r.Color); return Palette.Dim; }

        void ResetSystem() { rocks = null; ships = null; course = null; you = null; target = null; nextLive = 0f; }

        /// <summary>Where a point of the play plane is on the stage.</summary>
        Vector2 Stage(Vec2 w) => new Vector2(mapX + (w.X - middle.X) * cellPx, mapY - (w.Y - middle.Y) * cellPx);

        /// <summary>The point of the play plane under a point of the stage, kept inside the system's circle.</summary>
        public Vec2 PlaneAt(Vector2 stage) =>
            new Place { Middle = middle, Radius = radius }.Inside(new Vec2(middle.X + (stage.x - mapX) / cellPx, middle.Y - (stage.y - mapY) / cellPx));

        void SystemLayer()
        {
            var sketch = view.Hud.Here;
            if (sketch == null || sketch.Radius <= 0f) { Say(layer, "The ship does not know where it is.", (W - 2) / 2f, (H - 2) / 2f, Palette.Dim, ts, .5f); return; }
            middle = sketch.Middle; radius = sketch.Radius;
            float rail = (big ? tapMin : 40) + 30;
            mapX = (W - 2) / 2f; mapY = (H - 2) / 2f;
            mapR = Mathf.Floor(Mathf.Min(mapX - rail, mapY - (UiFont.Cap + 16) * ts));   // room for the north mark above the rim
            labels.Clear(); named.Clear();
            labels.Add(new Rect(mapX - 14 * ts, mapY - 14 * ts, 28 * ts, 28 * ts));   // the star
            cellPx = mapR / radius;
            var tap = Kit.Rect("Tap", layer, 0, 0, W - 2, H - 2).gameObject.AddComponent<Image>();   // under everything: a tap anywhere flies there
            tap.color = new Color32(0, 0, 0, 0); tap.raycastTarget = true;
            var press = tap.gameObject.AddComponent<MapTap>(); press.Init(this);
            var disc = Centered("Space", layer, mapX, mapY, 2 * mapR, 2 * mapR).gameObject.AddComponent<Image>();
            disc.sprite = Frames.Disc(); disc.color = Palette.A(Palette.Hex("#050a14"), .55f); disc.raycastTarget = false;
            var lines = Kit.Rect("Orbits", layer, 0, 0, W - 2, H - 2).gameObject.AddComponent<MapLines>();
            lines.raycastTarget = false;
            RingLine(lines, mapR, 1.5f * (big ? 1.4f : 1f), Palette.A(Palette.Holo, .7f), 0f);   // the rim: the end of the system (no jumps before M6)
            lines.Add(new Vector2(mapX, mapY - mapR - 7 * ts), new Vector2(mapX, mapY - mapR + 5 * ts), 1.5f, Palette.A(Palette.Holo, .9f));   // north
            Say(layer, "N", mapX, mapY - mapR - 9 * ts - UiFont.Cap * ts, Palette.Label, ts, .5f);
            if (sketch.Hole)
            {
                Halo(layer, mapX, mapY, 60 * ts, Palette.A(Palette.Chosen, .35f));
                Dot(layer, mapX, mapY, 11 * ts, Palette.Hex("#020306"));
                Ring(layer, mapX, mapY, 14 * ts, 14 * ts, .09f, Palette.Hex("#ffb060"));
            }
            else
            {
                Halo(layer, mapX, mapY, 70 * ts, Palette.A(Palette.Hex("#ffe9b0"), .5f));
                Dot(layer, mapX, mapY, 11 * ts, Palette.Hex("#fff2cc"));
            }
            foreach (var b in sketch.Bodies)
            {
                var r = b.Orbit * cellPx;
                if (b.Kind == "belt")
                {
                    RingLine(lines, r, 2.2f * ts, Palette.A(Palette.Hex("#8b8f95"), .45f), 3f * ts);
                    Label(b.Name.ToUpperInvariant(), new Vector2(mapX - r * .7071f, mapY - r * .7071f), 0f, Palette.Dim, true);
                    continue;
                }
                RingLine(lines, r, 1f, Palette.A(Palette.Holo, .16f), 0f);
            }
            foreach (var b in sketch.Bodies) if (!float.IsNaN(b.Angle)) { var at = PlanetAt(b); var size = PlanetSize(b); labels.Add(new Rect(at.x - size / 2f, at.y - size / 2f, size, size)); }   // names keep off every mark
            Stations();
            Goals();
            Sights(press);
            foreach (var b in sketch.Bodies) if (b.Station) Planet(b);   // the station's planet is named first, after its station
            for (var i = sketch.Bodies.Length - 1; i >= 0; i--) if (sketch.Bodies[i].Kind != "belt" && !sketch.Bodies[i].Station) Planet(sketch.Bodies[i]);   // then the outer ones: where the inner ones crowd, their names give way
            rockColour = Palette.A(Palette.Hex("#8b8f95"), .9f);
            foreach (var f in view.Hud.Fields) if (f.System == sketch.Id && f.Ores.Length > 0) rockColour = Palette.A(OreColour(f.Ores[0]), .9f);   // the ore of the field: what the rocks are
            rocks = Kit.Rect("Rocks", layer, 0, 0, W - 2, H - 2).gameObject.AddComponent<MapDots>(); rocks.raycastTarget = false;
            course = Kit.Rect("Course", layer, 0, 0, W - 2, H - 2).gameObject.AddComponent<MapLines>(); course.raycastTarget = false;
            target = Ring(layer, 0, 0, 16 * ts, 16 * ts, .14f, Palette.A(Palette.Holo, .95f)).rectTransform;
            target.pivot = new Vector2(.5f, .5f);
            target.name = "Target";
            ships = Kit.Rect("Ships", layer, 0, 0, W - 2, H - 2).gameObject.AddComponent<MapDots>(); ships.raycastTarget = false;
            var ring = Ring(layer, 0, 0, 20 * ts, 20 * ts, .1f, Palette.Holo);
            Pulse(ring, 20 * ts);
            you = ring.rectTransform;
            Say(layer, sketch.Name.ToUpperInvariant(), 16, 14, Palette.Ink, big ? 2.4f : 2f);
            RockNote(sketch.Id);
            Live(0f);
        }

        /// <summary>A circle round the star <paramref name="r"/> units out, as a polyline (dashed when <paramref name="dash"/> is above 0).</summary>
        void RingLine(MapLines lines, float r, float width, Color32 colour, float dash)
        {
            var n = Mathf.Clamp(Mathf.RoundToInt(r * .6f), 48, 240);
            var last = new Vector2(mapX + r, mapY);
            for (var i = 1; i <= n; i++)
            {
                var a = i * Mathf.PI * 2f / n;
                var p = new Vector2(mapX + r * Mathf.Cos(a), mapY + r * Mathf.Sin(a));
                if (dash <= 0f) lines.Add(last, p, width, colour);
                else if (i % 2 == 0) lines.Add(last, p, width, colour);
                last = p;
            }
        }

        readonly System.Collections.Generic.List<Rect> labels = new System.Collections.Generic.List<Rect>();

        float LabelSize => big ? ts * .75f : ts * .9f;

        /// <summary>How wide the station's mark is (GUI units), at every scale.</summary>
        float StationMark => big ? 14f : 12f;

        /// <summary>The names on the chart and where they are: one the course runs through steps aside (hides) until the course moves on.</summary>
        readonly System.Collections.Generic.List<(GD.UI.UiText text, Rect at)> named = new System.Collections.Generic.List<(GD.UI.UiText, Rect)>();

        /// <summary>Whether the segment from <paramref name="a"/> to <paramref name="b"/> passes through <paramref name="r"/> (clipped against its four sides).</summary>
        static bool Crosses(Vector2 a, Vector2 b, Rect r)
        {
            float t0 = 0f, t1 = 1f, dx = b.x - a.x, dy = b.y - a.y;
            bool Clip(float p, float q)
            {
                if (Mathf.Abs(p) < 1e-6f) return q >= 0f;
                var t = q / p;
                if (p < 0f) { if (t > t1) return false; if (t > t0) t0 = t; }
                else { if (t < t0) return false; if (t < t1) t1 = t; }
                return true;
            }
            return Clip(-dx, a.x - r.xMin) && Clip(dx, r.xMax - a.x) && Clip(-dy, a.y - r.yMin) && Clip(dy, r.yMax - a.y);
        }

        /// <summary>Hides the names the course from <paramref name="a"/> to <paramref name="b"/> runs through, shows the others.</summary>
        void ClearCourse(Vector2 a, Vector2 b, bool going)
        {
            foreach (var (text, at) in named)
            {
                if (!text) continue;
                var show = !going || !Crosses(a, b, new Rect(at.x - 3, at.y - 3, at.width + 6, at.height + 6));
                if (text.gameObject.activeSelf != show) text.gameObject.SetActive(show);
            }
        }

        /// <summary>A name beside a mark at <paramref name="p"/> (<paramref name="gap"/> from its middle): on its right, else on its left (first on the left when <paramref name="leftFirst"/>), else under it, else over it, else none, so names never sit on other names or the star.</summary>
        void Label(string words, Vector2 p, float gap, Color32 colour, bool leftFirst)
        {
            float w = UiFont.Width(words, LabelSize), h = UiFont.Cap * LabelSize, y = p.y - h / 2f;
            var right = new Rect(p.x + gap + 4, y, w, h); var left = new Rect(p.x - gap - 4 - w, y, w, h);
            var under = new Rect(p.x - w / 2f, p.y + gap + 5, w, h); var over = new Rect(p.x - w / 2f, p.y - gap - 5 - h, w, h);
            foreach (var r in leftFirst ? new[] { left, right, under, over } : new[] { right, left, under, over })
            {
                var grown = new Rect(r.x - 3, r.y - 3, r.width + 6, r.height + 6);
                if (labels.Exists(t => t.Overlaps(grown))) continue;
                labels.Add(r);
                named.Add((Say(layer, words, r.x, r.y, colour, LabelSize), r));
                return;
            }
        }

        Vector2 PlanetAt(SketchBody b) => new Vector2(mapX + b.Orbit * cellPx * Mathf.Cos(b.Angle), mapY - b.Orbit * cellPx * Mathf.Sin(b.Angle));

        float PlanetSize(SketchBody b) => (b.Kind == "gas" ? 11 : b.Kind == "terran" ? 8 : 6) * ts;

        /// <summary>A planet's mark on its orbit and its name beside it (the station's planet lies under its station).</summary>
        void Planet(SketchBody b)
        {
            if (float.IsNaN(b.Angle)) return;
            var p = PlanetAt(b);
            var size = PlanetSize(b);
            Halo(layer, p.x, p.y, size * 2.6f, Palette.A(BodyColour(b.Kind), .35f));
            Dot(layer, p.x, p.y, size, BodyColour(b.Kind));
            Label(b.Name.ToUpperInvariant(), p, size * .5f, Palette.Menu, b.Station);   // the station's planet names itself on the left: its station's name is on the right
        }

        /// <summary>The station's mark: a small ring, the same size at every scale (the station is 105 cells, but the chart is about where things are, and a true-size disc hid the inner planets), a little north-east of its planet,
        /// which it circles; its name beside it.</summary>
        void Stations()
        {
            var sim = view.Driver.Sim;
            if (sim == null) return;
            var list = new System.Collections.Generic.List<MapMark>();
            view.Hud.CollectMarks(sim, view.Player, list);
            string name = null;
            foreach (var b in view.Hud.Here.Bodies) if (b.Station) name = b.Name.ToUpperInvariant() + " STATION";
            foreach (var m in list)
            {
                if (m.Kind != MapKind.Station) continue;
                var p = Stage(m.Pos);
                var d = StationMark;
                p += new Vector2(d * .75f, -d * .75f);
                Dot(layer, p.x, p.y, d, Palette.A(Palette.Hex("#0a1220"), .9f));
                Ring(layer, p.x, p.y, d, d, .3f, Palette.Neutral).name = "Station";
                Dot(layer, p.x, p.y, d * .3f, Palette.Neutral);
                labels.Add(new Rect(p.x - d / 2f, p.y - d / 2f, d, d));
                if (!string.IsNullOrEmpty(m.Name)) Label(m.Name.ToUpperInvariant(), p, d / 2f, Palette.Menu, false);
                else if (name != null) Label(name, p, d / 2f, Palette.Menu, false);
            }
        }

        /// <summary>The live part of the chart, ten times a second: the rocks, the ships, you and your course.</summary>
        void Live(float dt)
        {
            if (ships == null) return;
            if (SightsChanged(dt)) { Build(); return; }
            nextLive -= dt;
            if (nextLive > 0f && !posed) return;
            nextLive = .1f;
            var sim = view.Driver.Sim;
            rocks.Clear(); ships.Clear();
            course.Clear();
            int shipCount = 0, rockCount = 0;
            if (sim != null)
            {
                var world = sim.World;
                var dot = (big ? 7f : 5f);
                for (var id = 1; id < world.NextId; id++)
                {
                    if (!world.Bodies.Has(id) || RockHidden(world, id) || (view.Camera && !view.Camera.Sees(world, view.Player, world.Bodies.Get(id).Pos))) continue;   // in a dark system only what you see
                    var p = Stage(world.Bodies.Get(id).Pos);
                    if (world.Pickups.Has(id) && world.Pickups.Get(id).Taken == 0)
                    {
                        rocks.Add(p.x, p.y, Mathf.Max(big ? 3.5f : 2.5f, 2f * world.Pickups.Get(id).Radius * cellPx), rockColour);
                        rockCount++;
                        continue;
                    }
                    if (id == view.Player) { shipCount++; continue; }
                    if (world.Ships.Has(id)) { ships.Add(p.x, p.y, dot, Palette.DotOf(false, false)); shipCount++; continue; }
                    if (!world.Npcs.Has(id) || world.Npcs.Get(id).Silent) continue;   // a silent one shows on no map
                    shipCount++;
                    var colour = Palette.DotOf(view.Hud.IsAngry(sim, id), world.Npcs.Get(id).Friendly);
                    ships.Add(p.x, p.y, dot, colour);
                }
                var me = world.Bodies.Has(view.Player) ? Stage(world.Bodies.Get(view.Player).Pos) : new Vector2(mapX, mapY);
                ships.Add(me.x, me.y, dot * 1.3f, Palette.Holo);
                you.anchoredPosition = new Vector2(me.x, -me.y);
                you.pivot = new Vector2(.5f, .5f);
                var to = view.Hud.Course?.Invoke(sim, view.Player);
                target.gameObject.SetActive(to.HasValue);
                ClearCourse(me, to.HasValue ? Stage(to.Value) : me, to.HasValue);
                if (to.HasValue)
                {
                    var end = Stage(to.Value);
                    course.Dashed(me, end, 1.6f * (big ? 1.4f : 1f), Palette.A(Palette.Holo, .85f), 6 * ts, 4 * ts, clock * 18f * ts);
                    target.anchoredPosition = new Vector2(end.x, -end.y);
                    course.Add(end + new Vector2(-4, 0) * ts, end + new Vector2(4, 0) * ts, 1.5f, Palette.Holo);
                    course.Add(end + new Vector2(0, -4) * ts, end + new Vector2(0, 4) * ts, 1.5f, Palette.Holo);
                }
            }
            ShipsHere = shipCount; RocksHere = rockCount;
        }

        /// <summary>A tap on the chart: the ship flies to that point of the system (Core's move command, as point to move sends it), the rim when outside. The map stays open; another tap re-targets.</summary>
        public void TapAt(Vector2 stage)
        {
            if (Zooming || cellPx <= 0f) return;
            var sim = view.Driver.Sim;
            if (sim == null) return;
            var point = PlaneAt(stage);
            sim.Send(new Command(Commands.MoveTo, view.Player, point));
            HidePlaceNames();   // a tap on a place names it again (MapPlaceName)
            LastTap = point;
            nextLive = 0f;
        }
    }
}
