using System.Collections.Generic;
using GD.Core.View;
using GD.Features.Map.Sim;
using GD.UI;
using UnityEngine;

namespace GD.Features.Map.View
{
    /// <summary>The Universe level (decisions 2026-12-22): one canvas with the four galaxies and every one of their systems (<see cref="UniverseMap"/>), each galaxy's stars as the dot-matrix hologram in its own shape, its jump links and its name (MapGalaxy.cs).
    /// Everything is placed once, for zoom 1. The wheel and two fingers (<see cref="UiPan"/>) scale the canvas; the shaders keep the dots and lines at their size on the screen (<see cref="MapLight"/>), and stars, words and flags hang on pins that are scaled back
    /// (<see cref="Pin"/>), so a turn of the wheel makes no mesh again. When the zoom rests, the words and flags find their spots for it, the drag gets its limit and an open plate is placed again (<see cref="LayOut"/>).
    /// The drag stops before the galaxies are lost. Out of a system the stage shows its whole galaxy, as large as it fits; on a phone it is bigger than that, and the stage lies halfway between the system and its galaxy's middle. The plate of a pressed star moves with the canvas.
    /// No line runs from one galaxy to another.</summary>
    public sealed partial class MapScreen
    {
        UniverseMap one, map;    // at zoom 1, as the canvas is made; and at the zoom the level rests at (its limits, the room of the words)
        UiPan pan;
        MapLight glow;
        Vector2 offset;          // where the canvas's top-left corner is on the stage
        Vector2[] canvasAt;      // where the systems are on the canvas
        Vector2[] starWhere;     // and on the stage, as dragged and zoomed (the plate keeps off them)
        RectTransform tie;       // the open plate and its line: they move with the canvas
        int framed = -1;         // a galaxy the next look is asked to frame
        float shownZoom = 1f, zoomedAt;   // the zoom drawn now, and when it changed last (real time)
        const float Settle = .15f;        // seconds without a turn of the wheel, and no finger down: the zoom rests

        readonly List<RectTransform> pins = new List<RectTransform>(), marks = new List<RectTransform>();
        readonly List<MapWord> words = new List<MapWord>(), galaxyNames = new List<MapWord>();

        /// <summary>Where a system is on the stage now, from the top-left corner (tests and pictures).</summary>
        public Vector2 StarAt(string system) => starWhere[plan.SystemIndex(system)];

        void UniverseLayer()
        {
            st.Zoom = float.IsNaN(st.PanX) ? 1f : Mathf.Clamp(st.Zoom, Farthest, tune.ZoomNear);
            one = new UniverseMap(plan, tune, W, H, big, Keys);
            map = st.Zoom == 1f ? one : new UniverseMap(plan, tune, W, H, big, Keys, st.Zoom);
            shownZoom = st.Zoom;
            pins.Clear(); marks.Clear(); words.Clear(); galaxyNames.Clear(); flags.Clear();
            glow ??= new MapLight(tune.Twinkle);
            var px = Mathf.Max(.25f, PixelsPerUnit());
            glow.Pixels(px); glow.At(clock / tune.TwinkleSeconds);
            var n = plan.Systems.Length;
            canvasAt = new Vector2[n]; starWhere = new Vector2[n];
            for (var s = 0; s < n; s++) { var (sx, sy) = one.At(s); canvasAt[s] = new Vector2(sx, sy); }
            pan = UiPan.Make(layer, 0, 0, W - 2, H - 2, one.W, one.H);
            pan.MinZoom = Farthest; pan.MaxZoom = tune.ZoomNear;
            pan.Slack = 2f * W;   // galaxies lie outside the canvas too: the limits are the map's (Dragged)
            (st.PanX, st.PanY) = FirstLook();
            pan.Moved += Dragged;
            ShowPan();

            var canvas = pan.Canvas;
            for (var g = 0; g < plan.Galaxies.Length; g++) Dots(canvas, g, px);
            Links(canvas);
            ReadFlags();
            RouteLines(canvas);
            for (var g = 0; g < plan.Galaxies.Length; g++)
            {
                GalaxyName(canvas, g);
                foreach (var s in plan.SystemsOf(plan.Galaxies[g].Id)) Star(canvas, s, Charted(plan.Galaxies[g]));
            }
            foreach (var spot in spots) Flag(canvas, spot);
            Scaled(st.Zoom);
            PlaceWords();
        }

        /// <summary>Puts the canvas where the level at rest lies.</summary>
        void ShowPan()
        {
            var (x, y) = map.Before(one, st.PanX, st.PanY);
            pan.Show(new Vector2(x, y), st.Zoom);
        }

        /// <summary>The offset the level is made with: the one it was dragged to; after the zoom out of a system, its galaxy (on a low stage halfway to the system); with a plate or a galaxy asked for from outside, that galaxy framed; and on a low stage never with
        /// the picked star under the plate's column.</summary>
        (float x, float y) FirstLook()
        {
            var asked = framed;
            framed = -1;
            var fresh = float.IsNaN(st.PanX);
            var picked = st.SystemPicked;
            if (picked >= 0 && (fresh || Low && map.Covered(picked, st.PanX))) return map.Beside(picked, plan.GalaxyIndex(plan.Systems[picked].Galaxy));
            if (asked >= 0) return map.Frame(asked);
            if (!fresh) return map.Limit(st.PanX, st.PanY);
            return here >= 0 ? map.Land(here, plan.GalaxyIndex(plan.Systems[here].Galaxy)) : map.Frame(0);
        }

        float Farthest => tune.ZoomFar / UniverseMap.Grown(tune, W, H, big);

        /// <summary>The Universe's zoom now.</summary>
        public float UniverseZoom => shownZoom;

        bool FarOut => shownZoom * UniverseMap.Grown(tune, W, H, big) < tune.NamesFrom;

        /// <summary>Far out only the galaxies' names stand, and those of your star and the picked one.</summary>
        bool Named(int s, bool charted) => charted && (!FarOut || s == here || s == st.SystemPicked);

        /// <summary>Zooms by a factor round a point of the screen, as the wheel does, and lets the zoom rest at once (pictures and tests).</summary>
        public void ZoomBy(Vector2 screen, float factor) { pan.ZoomAt(screen, factor); LayOut(); }

        /// <summary>A press on a star or its flag: its plate opens, at the zoom seen now.</summary>
        void Pick(int system) { LayOut(); st.SystemPicked = system; st.Goods = false; Build(); }

        void TickStretch()
        {
            if (st.Level == MapState.Universe && shownZoom != st.Zoom && !UiPan.Held && Time.unscaledTime - zoomedAt > Settle) LayOut();
        }

        /// <summary>The zoom rests: the limits of the drag, the spots of words and flags and the open plate for it.</summary>
        void LayOut()
        {
            if (shownZoom == st.Zoom) return;
            st.Zoom = shownZoom;
            map = new UniverseMap(plan, tune, W, H, big, Keys, st.Zoom);
            (st.PanX, st.PanY) = map.After(one, offset.x, offset.y);
            ShowPan();
            PlaceWords();
            if (st.SystemPicked < 0) return;
            if (tie) Scrap.Kill(tie.gameObject);
            tie = null;
            SystemPlate(st.SystemPicked);
        }

        /// <summary>The canvas moved or zoomed: at rest no further than the limit, and what is on the stage with it (the plate, the places of the stars).</summary>
        void Dragged(Vector2 to, float zoom)
        {
            if (zoom != st.Zoom) zoomedAt = Time.unscaledTime;   // the limits come back when it rests
            else
            {
                var (x, y) = map.After(one, to.x, to.y);
                var (bx, by) = map.Before(one, x, y);
                if (Mathf.Abs(bx - to.x) > 1f || Mathf.Abs(by - to.y) > 1f) { pan.Show(new Vector2(bx, by), zoom); return; }   // less is the rounding to whole units
                st.PanX = x; st.PanY = y;
            }
            var was = st.SystemPicked >= 0 ? starWhere[st.SystemPicked] : default;
            offset = to;
            for (var s = 0; s < starWhere.Length; s++) starWhere[s] = offset + canvasAt[s] * zoom;
            if (tie && st.SystemPicked >= 0) { var moved = starWhere[st.SystemPicked] - was; tie.anchoredPosition += new Vector2(moved.x, -moved.y); }
            if (zoom != shownZoom) Scaled(zoom);
        }

        /// <summary>Draws the canvas's zoom: numbers for the shaders, the scales of the pins and which words stand. No mesh changes.</summary>
        void Scaled(float zoom)
        {
            shownZoom = zoom;
            glow.Zoom(zoom);
            var back = new Vector3(1f / zoom, 1f / zoom, 1f);
            foreach (var pin in pins) pin.localScale = back;
            var small = Mathf.Clamp(zoom, .6f, 1f);   // far out the stars are smaller, what takes a press is not
            foreach (var m in marks) m.localScale = new Vector3(small, small, 1f);
            var far = FarOut;
            foreach (var w in words) w.Show(far);
        }

        /// <summary>A point of the canvas whose children, in units from it, keep their size at every zoom.</summary>
        RectTransform Pin(Transform canvas, string name, Vector2 at)
        {
            var pin = Kit.Rect(name, canvas, at.x, at.y, 0, 0);
            pins.Add(pin);
            return pin;
        }

        MapWord Word(Transform pin, string text, Color32 colour, float size, int system, bool far)
        {
            var word = new MapWord(pin, text, colour, size, system, far);
            words.Add(word);
            return word;
        }

        /// <summary>Finds the words, the flags and the hexagon their places at the zoom the level rests at.</summary>
        void PlaceWords()
        {
            LayWords();
            flagRects.Clear();
            var k = MapGeometry.StarScale(big) * Mathf.Clamp(st.Zoom, .6f, 1f);
            foreach (var w in words)
            {
                w.Covered = false;
                if (w.System < 0) continue;
                var spot = laidWords == null ? WordsOf(w.System, k, Named(w.System, true)) : laidWords[w.System];   // under the star, on a low stage wherever there is room (or nowhere)
                w.Laid = spot != null;
                if (!(spot is Box box)) continue;
                w.Put(box.MidX, box.Y + w.Below);
                var at = starWhere[w.System];
                w.Rect = new Rect(at.x + box.MidX - w.Text.Width / 2f, at.y + box.Y + w.Below, w.Text.Width, UiFont.Cap * w.Text.Size);
            }
            for (var g = 0; g < galaxyNames.Count; g++)
            {
                var box = NameOf(g);
                galaxyNames[g].Rect = new Rect(box.X + st.PanX, box.Y + st.PanY, box.W, UiFont.Cap * NameSize);
            }
            var far = FarOut;
            foreach (var w in words) w.Show(far);
            for (var i = 0; i < spots.Count; i++) LayFlag(i);
            var s = st.SystemPicked;
            if (s < 0 || !chase) return;
            var inside = laidWords == null ? WordsOf(s, k, Named(s, Charted(plan.Galaxies[plan.GalaxyIndex(plan.Systems[s].Galaxy)]))) : laidWords[s];
            var (middle, radius) = MapGeometry.HexAround(0f, 0f, k, inside ?? MapGeometry.NameBox(0f, 0f, k, 0f, 0f));
            chase.Fit(0f, middle, radius, k);
            hexY = starWhere[s].y + middle; hexR = radius;
        }
    }
}
