using System;
using System.Collections.Generic;
using GD.Core.View;
using GD.Features.Map.Sim;
using GD.UI;
using UnityEngine;
using UnityEngine.UI;

namespace GD.Features.Map.View
{
    /// <summary>The inside of the Map screen (docs/design/03-universe-zones.md → Map; decisions 2026-12-15): a dark glass stage on which light is projected. Three levels, chosen by three icon keys at the right (System, Galaxy,
    /// Universe; their names on hover or a long press): the system you are in as a flat circle you tap to fly to (MapSystem.cs, where it opens), one galaxy (its stars as the dot-matrix hologram, its systems as points of light
    /// joined by jump links, the system you are in ringed) and the four galaxies. A press on a system opens its plate (MapPlate.cs, MapPlace.cs), a press on a galaxy its card (MapCard.cs). Travel between systems is not built (M6), so every route is dashed and the plate says so.
    /// Changing level zooms into or out of the star or galaxy it opens (MapZoom.cs). The clock (the pulse of "you", the breathing stars) follows <see cref="Time.unscaledTime"/> unless a picture holds it (<see cref="Pose"/>).</summary>
    public sealed partial class MapScreen : MonoBehaviour, IScreenPose
    {
        static readonly string[] LevelNames = { "Universe", "Galaxy", "System" };

        ViewContext view;
        MapPlan plan;
        MapTuning tune;
        MapState st;
        bool big, posed;
        int W, H, tapMin, here = -1;
        float ts, clock, nextBreath;
        RectTransform root, clip, layer, chrome;
        Vector2[] starWhere;   // where the stars of the galaxy shown are on the stage (the card keeps off the one it is about)
        readonly List<(RectTransform ring, float size)> pulses = new List<(RectTransform, float)>();
        readonly List<MapStars> stars = new List<MapStars>();

        public int Level => st.Level;
        public int GalaxyShown => st.GalaxyShown;
        public int SystemPicked => st.SystemPicked;
        public int GalaxyPicked => st.GalaxyPicked;
        /// <summary>The dots of the stars drawn now (pictures and tests).</summary>
        public int StarDots { get { var n = 0; foreach (var s in stars) n += s.Count; return n; } }

        internal void Init(ViewContext view, MapPlan plan, MapState state, bool big)
        {
            this.view = view; this.plan = plan; st = state; this.big = big;
            tune = MapTuning.Of(view.Data);
            root = (RectTransform)transform;
            tapMin = view.Hud.TapMin;
            var sketch = view.Hud.Here;
            here = sketch == null ? -1 : plan.SystemIndex(sketch.Id);
            if (st.GalaxyShown < 0) st.GalaxyShown = here >= 0 ? plan.GalaxyIndex(plan.Systems[here].Galaxy) : 0;
            Build();
        }

        // ---- the screen

        /// <summary>The whole screen again: the stage, the level shown, its keys and card (no zoom).</summary>
        void Build()
        {
            StopZoom();
            for (var i = root.childCount - 1; i >= 0; i--) Kill(root.GetChild(i).gameObject);
            W = (int)root.sizeDelta.x; H = (int)root.sizeDelta.y;
            ts = big ? 1.6f : 1f;
            var stage = Kit.Card(root, 0, 0, W, H, 6, FrameStyle.Field);
            clip = Kit.Rect("Clip", stage.transform, 1, 1, W - 2, H - 2);
            clip.gameObject.AddComponent<RectMask2D>();
            Kit.Brackets(root, 3, 3, W - 6, H - 6, 10 * (big ? 2 : 1), Palette.A(Palette.Holo, .55f), big ? 2 : 1);
            layer = null; chrome = null;
            Fill();
        }

        /// <summary>The level of <see cref="MapState.Level"/> on a layer of its own over the stage (the one before stays while a zoom runs), then its keys and card.</summary>
        void Fill()
        {
            pulses.Clear(); stars.Clear();
            chase = null;   // a level that is left keeps its hexagon still
            ResetSystem();
            layer = Kit.Rect(LevelNames[st.Level], clip, 0, 0, W - 2, H - 2);
            layer.gameObject.AddComponent<CanvasGroup>();
            switch (st.Level)
            {
                case MapState.Universe: UniverseLayer(); break;
                case MapState.System: SystemLayer(); break;
                default: GalaxyLayer(st.GalaxyShown); break;
            }
            if (chrome) Kill(chrome.gameObject);
            chrome = Kit.Rect("Keys", root, 0, 0, W, H);
            Rail();
            Chips();
            Card();
            Breathe(true);
        }

        void Kill(GameObject go) { if (Application.isPlaying) Destroy(go); else DestroyImmediate(go); }

        /// <summary>The three level keys at the top right, square icon keys a finger high on a phone, lit for the level shown; deepest first (System, Galaxy, Universe). Their names show on hover or a long press.</summary>
        void Rail()
        {
            int k = big ? tapMin : 40, gap = 8, x = W - k - 14;
            var order = new[] { MapState.System, MapState.Galaxy, MapState.Universe };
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
            if (st.Level != MapState.Galaxy || st.SystemPicked >= 0 || Low) return;   // the legend of the dashed links; the card sits there when one is open, and a low stage gives its room to the galaxy
            var legend = Kit.Rect("Legend", chrome, 14, H - 20 * ts, 10, 10);
            var lines = Kit.Rect("Dash", legend, 0, 5, 26, 2).gameObject.AddComponent<MapLines>();
            lines.raycastTarget = false;
            lines.Dashed(new Vector2(0, 1), new Vector2(26, 1), 1.2f, Palette.A(Palette.Holo, .8f), 4, 3);
            Say(legend, "Jump link, not open yet", 34, -1, Palette.Dim);
        }

        /// <summary>Shows the name of a level key ("System", "Galaxy", "Universe") as a hover or a long press does (pictures, tests); false when there is no such key.</summary>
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
            Live(dt);
            TickUniverse(dt);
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

        /// <summary>Holds the screen at a moment (seconds into its clock; negative lets it run) and shows a level: "Universe", "Galaxy", "System", with a hyphen and a system or galaxy id for the card that is open
        /// ("Galaxy-sol", "Universe-ember"). The pictures and scenarios use it.</summary>
        public void Pose(float seconds, string tab)
        {
            posed = seconds >= 0f;
            if (posed) clock = seconds;
            if (tab != null)
            {
                var parts = tab.Split(new[] { (char)45, (char)58 }, 2);   // the level, then an id that may hold a hyphen
                var level = Array.IndexOf(LevelNames, parts[0]);
                if (level >= 0) { st.Level = level; st.SystemPicked = -1; st.GalaxyPicked = -1; }
                if (parts.Length > 1)
                {
                    var s = plan.SystemIndex(parts[1]); var g = plan.GalaxyIndex(parts[1]);
                    if (s >= 0) st.Filter = FlagBoard.All;   // a flag opened on (Set course) is never hidden by a chip left on
                    if (st.Level == MapState.Galaxy && s >= 0) { st.GalaxyShown = plan.GalaxyIndex(plan.Systems[s].Galaxy); st.SystemPicked = s; }
                    else if (st.Level == MapState.Galaxy && g >= 0) st.GalaxyShown = g;
                    else if (st.Level == MapState.Universe && g >= 0) st.GalaxyPicked = g;
                }
                else if (level == MapState.Galaxy && here >= 0) st.GalaxyShown = plan.GalaxyIndex(plan.Systems[here].Galaxy);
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
