using System;
using System.Collections.Generic;
using GD.Core.View;
using GD.Features.Map.Sim;
using GD.UI;
using UnityEngine;
using UnityEngine.UI;

namespace GD.Features.Map.View
{
    /// <summary>The inside of the Map screen (docs/design/03-universe-zones.md → Map; the user's picks "Spiral projection" and "Four galaxies"): a dark glass stage on which light is projected. Three levels, chosen on the zoom rail
    /// at the right: the four galaxies (the dust of each in its own shape, the black-hole tunnels between them), one galaxy (its dust, its systems as points of light joined by jump links, the system you are in ringed) and the system
    /// you are in (its star and orbits, the station, and a disc of the ships around you: MapSystem.cs). A press on a system or a galaxy opens its card (MapCard.cs). Travel is not built (M6), so every route is dashed and the card says so.
    /// The levels fade into one another; the pulse of "you" and the zoom follow <see cref="Time.unscaledTime"/> unless a picture holds them (<see cref="Pose"/>).</summary>
    public sealed partial class MapScreen : MonoBehaviour, IScreenPose
    {
        static readonly string[] LevelNames = { "Universe", "Galaxy", "System" };

        ViewContext view;
        MapPlan plan;
        MapTuning tune;
        MapState st;
        bool big, posed;
        int W, H, tapMin, here = -1;
        float ts, clock, fade = 1f;
        RectTransform root, clip;
        CanvasGroup layerGroup;
        Vector2[] starWhere;   // where the stars of the galaxy shown are on the stage (the card keeps off the one it is about)
        readonly List<(RectTransform ring, float size)> pulses = new List<(RectTransform, float)>();

        public int Level => st.Level;
        public int GalaxyShown => st.GalaxyShown;
        public int SystemPicked => st.SystemPicked;
        public int GalaxyPicked => st.GalaxyPicked;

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

        void Build()
        {
            for (var i = root.childCount - 1; i >= 0; i--) { var go = root.GetChild(i).gameObject; if (Application.isPlaying) Destroy(go); else DestroyImmediate(go); }
            pulses.Clear();
            disc = null; rocks = null; spin = null; shipCount = null;
            W = (int)root.sizeDelta.x; H = (int)root.sizeDelta.y;
            ts = big ? 1.6f : 1f;
            var stage = Kit.Card(root, 0, 0, W, H, 6, FrameStyle.Field);
            clip = Kit.Rect("Clip", stage.transform, 1, 1, W - 2, H - 2);
            clip.gameObject.AddComponent<RectMask2D>();
            layerGroup = clip.gameObject.AddComponent<CanvasGroup>();
            layerGroup.alpha = fade;
            layerGroup.blocksRaycasts = true;
            Kit.Brackets(root, 3, 3, W - 6, H - 6, 10 * (big ? 2 : 1), Palette.A(Palette.Holo, .55f), big ? 2 : 1);
            switch (st.Level)
            {
                case MapState.Universe: UniverseLayer(); break;
                case MapState.System: SystemLayer(); break;
                default: GalaxyLayer(st.GalaxyShown); break;
            }
            Rail();
            Card();
        }

        public void Show(int level)
        {
            if (level == st.Level) return;
            st.Level = level;
            if (level == MapState.Galaxy && st.GalaxyPicked >= 0) st.GalaxyShown = st.GalaxyPicked;
            st.SystemPicked = -1;
            if (level != MapState.Universe) st.GalaxyPicked = -1;
            fade = posed || tune.ZoomSeconds <= 0f ? 1f : 0f;
            Build();
        }

        /// <summary>The zoom rail: Universe, Galaxy, System, lit for the level shown.</summary>
        void Rail()
        {
            int bw = big ? 150 : 84, bh = big ? tapMin : 26, gap = 6, x = W - bw - 12;
            for (var i = 0; i < 3; i++)
            {
                var level = i;
                Kit.Button(root, x, 12 + i * (bh + gap), bw, bh, LevelNames[i], () => Show(level), big ? 1.6f : 1f).SetOn(i == st.Level);
            }
            if (st.Level == MapState.Galaxy && st.SystemPicked >= 0) return;   // the card sits where the legend is
            var legend = Kit.Rect("Legend", root, 14, H - 20 * (big ? 1.6f : 1f), 10, 10);
            var lines = Kit.Rect("Dash", legend, 0, 5, 26, 2).gameObject.AddComponent<MapLines>();
            lines.raycastTarget = false;
            lines.Dashed(new Vector2(0, 1), new Vector2(26, 1), 1.2f, Palette.A(Palette.Holo, .8f), 4, 3);
            Say(legend, "Jump link, not open yet", 34, -1, Palette.Dim);
        }

        // ---- the animation

        void Update() => Tick(Time.unscaledDeltaTime);

        /// <summary>One frame: the fade of a new level, the pulse of "you". Pictures call it with their own time (Unity runs no Update in edit mode).</summary>
        public void Tick(float dt)
        {
            if (!posed) clock += dt;
            if (fade < 1f)
            {
                fade = tune.ZoomSeconds <= 0f ? 1f : Mathf.Min(1f, fade + dt / tune.ZoomSeconds);
                layerGroup.alpha = fade * fade * (3f - 2f * fade);
                clip.localScale = Vector3.one * (0.94f + 0.06f * layerGroup.alpha);
            }
            else if (clip.localScale.x != 1f) clip.localScale = Vector3.one;
            Marks(dt);
            var beat = 0.5f + 0.5f * Mathf.Sin(clock * 3.2f);
            foreach (var (ring, size) in pulses)
            {
                var s = size * (1f + .22f * beat);
                ring.sizeDelta = new Vector2(s, s);
            }
        }

        /// <summary>Holds the screen at a moment (seconds into its clock; negative lets it run) and shows a level: "Universe", "Galaxy", "System", with a hyphen and a system or galaxy id for the card that is open
        /// ("Galaxy-sol", "Universe-ember"), or the System level turned by whole degrees ("System-spin90"). The pictures and scenarios use it.</summary>
        public void Pose(float seconds, string tab)
        {
            posed = seconds >= 0f;
            if (posed) { clock = seconds; fade = 1f; }
            if (tab != null)
            {
                var parts = tab.Split(new[] { (char)45, (char)58 });
                var level = Array.IndexOf(LevelNames, parts[0]);
                if (level >= 0) { st.Level = level; st.SystemPicked = -1; st.GalaxyPicked = -1; }
                if (parts.Length > 1 && parts[1].StartsWith("spin") && int.TryParse(parts[1].Substring(4), System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out var degrees))
                    st.Spin = degrees * Mathf.Deg2Rad;   // "System-spin90": the system turned a quarter round (pictures)
                else if (parts.Length > 1)
                {
                    var s = plan.SystemIndex(parts[1]); var g = plan.GalaxyIndex(parts[1]);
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
    }
}
