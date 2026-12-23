using System;
using System.Collections.Generic;
using GD.Core.View;
using GD.Features.Map.Sim;
using GD.UI;
using UnityEngine;
using UnityEngine.UI;

namespace GD.Features.Map.View
{
    /// <summary>The inside of the Map screen (docs/design/03-universe-zones.md → Map; decisions 2026-12-15): a dark glass stage on which light is projected. Two levels, chosen by two icon keys at the right (System, Universe;
    /// their names on hover or a long press): the system you are in as a flat circle you tap to fly to (MapSystem.cs, where it opens) and the universe, one canvas of the four galaxies with all their systems that only drags (MapUniverse.cs, MapGalaxy.cs).
    /// A press on a system opens its plate (MapPlate.cs, MapPlace.cs). Travel between systems is not built (M6), so every route is dashed and the plate says so.
    /// Changing level zooms into or out of the star of your system (MapZoom.cs). The clock (the pulse of "you", the breathing stars) follows <see cref="Time.unscaledTime"/> unless a picture holds it (<see cref="Pose"/>).</summary>
    public sealed partial class MapScreen : MonoBehaviour, IScreenPose
    {
        static readonly string[] LevelNames = { "Universe", "System" };

        ViewContext view;
        MapPlan plan;
        MapTuning tune;
        MapState st;
        bool big, posed;
        int W, H, tapMin, here = -1;
        float ts, clock, nextBreath;
        RectTransform root, clip, layer, chrome;
        readonly List<(RectTransform ring, float size)> pulses = new List<(RectTransform, float)>();
        readonly List<MapStars> stars = new List<MapStars>();

        public int Level => st.Level;
        public int SystemPicked => st.SystemPicked;
        /// <summary>The dots of the stars drawn now (pictures and tests).</summary>
        public int StarDots { get { var n = 0; foreach (var s in stars) n += s.Count; return n; } }

        internal void Init(ViewContext view, MapPlan plan, MapState state, bool big)
        {
            this.view = view; this.plan = plan; st = state; this.big = big;
            tune = MapTuning.Of(view.Data);
            if (view.Hud.Opening) { st.Level = MapState.System; st.SystemPicked = -1; st.PanX = float.NaN; st.More = false; }   // opened, not merely made again: your system
            root = (RectTransform)transform;
            Backdrop.Show(root, MenuPattern.StarChart);
            tapMin = view.Hud.TapMin;
            var sketch = view.Hud.Here;
            here = sketch == null ? -1 : plan.SystemIndex(sketch.Id);
            Build();
        }

        // ---- the screen

        /// <summary>The whole screen again: the stage, the level shown, its keys and plate (no zoom).</summary>
        void Build()
        {
            StopZoom();
            for (var i = root.childCount - 1; i >= 0; i--) Scrap.Kill(root.GetChild(i).gameObject);
            W = (int)root.sizeDelta.x; H = (int)root.sizeDelta.y;
            ts = big ? 1.6f : 1f;
            var stage = Kit.Card(root, 0, 0, W, H, 5, FrameStyle.Field);
            clip = Kit.Rect("Clip", stage.transform, 1, 1, W - 2, H - 2);
            clip.gameObject.AddComponent<RectMask2D>();
            Kit.CardBrackets(root, W, H, 10 * (big ? 2 : 1), Palette.A(Palette.Holo, .55f), big ? 2 : 1, inset: 3);
            layer = null; chrome = null; tie = null;
            Fill();
        }

        /// <summary>The level of <see cref="MapState.Level"/> on a layer of its own over the stage (the one before stays while a zoom runs), then its keys and the open plate.</summary>
        void Fill()
        {
            pulses.Clear(); stars.Clear();
            chase = null;   // a level that is left keeps its hexagon still
            ResetSystem();
            if (tie) Scrap.Kill(tie.gameObject);   // the plate of the level that is left
            tie = null;
            layer = Kit.Rect(LevelNames[st.Level], clip, 0, 0, W - 2, H - 2);
            layer.gameObject.AddComponent<CanvasGroup>();
            if (st.Level == MapState.Universe) UniverseLayer(); else SystemLayer();
            if (chrome) Scrap.Kill(chrome.gameObject);
            chrome = Kit.Rect("Keys", root, 0, 0, W, H);
            Rail();
            if (st.Level == MapState.Universe && st.SystemPicked >= 0) SystemPlate(st.SystemPicked);
            Breathe(true);
        }


        /// <summary>The two level keys at the top right, square icon keys a finger high on a phone, lit for the level shown; deepest first (System, Universe). Their names show on hover or a long press.</summary>
        void Rail()
        {
            int k = big ? tapMin : 40, gap = 8, x = W - k - 14;
            var order = new[] { MapState.System, MapState.Universe };
            for (var i = 0; i < order.Length; i++)
            {
                var level = order[i];
                var key = Kit.Button(chrome, x, 14 + i * (k + gap), k, k, "", null, ts);
                key.name = "Button " + LevelNames[level];
                key.SetOn(level == st.Level);
                var icon = MapIcons.Image(key.transform, LevelNames[level], k / 2f, k / 2f, k / 28f);
                icon.color = level == st.Level ? Palette.White : Palette.Ink;
                key.gameObject.AddComponent<MapKeyName>().Init(chrome, LevelNames[level], new Vector2(x - 8, 14 + i * (k + gap) + k / 2f), ts, () => Show(level));
            }
            if (st.Level != MapState.Universe || st.SystemPicked >= 0 || Low) return;   // the legend of the dashed links; a plate may sit there when one is open, and a low stage gives its room to the stars
            var legend = Kit.Rect("Legend", chrome, 14, H - 20 * ts, 10, 10);
            var lines = Kit.Rect("Dash", legend, 0, 5, 26, 2).gameObject.AddComponent<MapLines>();
            lines.raycastTarget = false;
            lines.Dashed(new Vector2(0, 1), new Vector2(26, 1), 1.2f, Palette.A(Palette.Holo, .8f), 4, 3);
            Say(legend, "Jump link, not open yet", 34, -1, Palette.Dim);
        }

        /// <summary>Shows the name of a level key ("System", "Universe") as a hover or a long press does (pictures, tests); false when there is no such key.</summary>
        public bool ShowKeyName(string level)
        {
            foreach (var k in GetComponentsInChildren<MapKeyName>(true)) if (k.name == "Button " + level) { k.Name(true); return true; }
            return false;
        }

        // ---- the animation

        void Update() => Tick(Time.unscaledDeltaTime);

        /// <summary>One frame: the zoom, the ships on the system chart, the pulse of "you", the breath of the stars. Pictures call it with their own time (Unity runs no Update in edit mode).</summary>
        public void Tick(float dt)
        {
            if (!posed) clock += dt;
            TickZoom(dt);
            TickStretch();
            Live(dt);
            Breathe(false);
            if (chase) chase.At(clock);
            var beat = 0.5f + 0.5f * Mathf.Sin(clock * 3.2f);
            foreach (var (ring, size) in pulses)
            {
                if (!ring) continue;
                var s = size * (1f + .22f * beat);
                ring.sizeDelta = new Vector2(s, s);
            }
        }

        /// <summary>The stars breathe ten times a second (at once when <paramref name="now"/>).</summary>
        void Breathe(bool now)
        {
            if (!now && clock < nextBreath && !posed) return;
            nextBreath = clock + .1f;
            foreach (var s in stars) s.Breathe(clock, now || posed);
        }

        static readonly Dictionary<string, Speck[]> Specks = new Dictionary<string, Speck[]>();

        /// <summary>A galaxy's specks, worked out once (they follow from the data alone, MapPlan.Dust).</summary>
        Speck[] SpecksOf(string galaxy)
        {
            var key = galaxy + "/" + tune.Dust;
            if (!Specks.TryGetValue(key, out var s)) Specks[key] = s = plan.Dust(galaxy, tune.Dust);
            return s;
        }

        /// <summary>Holds the screen at a moment (seconds into its clock; negative lets it run) and shows a level: "Universe", "System". "Universe" with a hyphen and a system id frames its galaxy with the plate open ("Universe-sol"), with a
        /// galaxy id frames that galaxy ("Universe-ember"). Missions, the pictures and scenarios use it.</summary>
        public void Pose(float seconds, string tab)
        {
            posed = seconds >= 0f;
            if (posed) clock = seconds;
            if (tab != null)
            {
                var parts = tab.Split(new[] { (char)45, (char)58 }, 2);   // the level, then an id that may hold a hyphen
                var level = Array.IndexOf(LevelNames, parts[0]);
                if (level >= 0) { st.Level = level; st.SystemPicked = -1; st.PanX = float.NaN; }
                if (level == MapState.Universe && parts.Length > 1) { st.SystemPicked = plan.SystemIndex(parts[1]); framed = plan.GalaxyIndex(parts[1]); }
            }
            Build();
            Tick(0f);
        }

        // ---- the places things are in

        Color32 ZoneColour(string zone) => view.Hud.TryZone(zone, out var z) ? z.Color : Palette.Holo;

        /// <summary>Real screen pixels per GUI unit on the stage (the dot matrix is measured in them).</summary>
        float PixelsPerUnit()
        {
            var canvas = root.GetComponentInParent<Canvas>();
            if (!canvas) return 1f;
            canvas = canvas.rootCanvas;
            var k = canvas.transform.lossyScale.x;
            return k > 0f ? canvas.scaleFactor * root.lossyScale.x / k : canvas.scaleFactor;
        }
    }
}
