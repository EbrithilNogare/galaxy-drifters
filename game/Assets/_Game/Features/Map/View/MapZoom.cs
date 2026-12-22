using GD.Features.Map.Sim;
using GD.UI;
using UnityEngine;
using UnityEngine.UI;

namespace GD.Features.Map.View
{
    /// <summary>The zoom between levels (decisions 2026-12-15: it zooms in and out, it does not slide): going deeper, the level being left grows round the star (or galaxy) that opens, up to data/maptuning.json zoomDepth times
    /// (between a galaxy and the four: exactly as much as the galaxy is bigger on its own level, so it ends at the size and place it has there),
    /// and fades, while the new level grows out of that point to its full size and moves to its own middle; going back is the same run backwards. It takes zoomSeconds, eased at both ends; a second tap anywhere ends it.</summary>
    public sealed partial class MapScreen
    {
        RectTransform leaving;
        Image skip;
        float zoomT = 1f;
        bool zoomIn;
        float zoomDepth;
        Vector2 zoomFocus, zoomCentre;   // stage units: the point of the outer level that opens, the middle of the inner level

        /// <summary>True while a zoom runs.</summary>
        public bool Zooming => leaving != null;

        public void Show(int level)
        {
            EndZoom();
            if (level == st.Level) return;
            var from = st.Level;
            var deeper = level > from;
            var centre = deeper ? Vector2.zero : Centre(from);
            st.Level = level;
            if (level == MapState.Galaxy && st.GalaxyPicked >= 0) st.GalaxyShown = st.GalaxyPicked;
            else if (level == MapState.Galaxy && from == MapState.System && here >= 0) st.GalaxyShown = plan.GalaxyIndex(plan.Systems[here].Galaxy);   // out of your system: into your galaxy
            st.SystemPicked = -1;
            if (level != MapState.Universe) st.GalaxyPicked = -1;
            if (posed || tune.ZoomSeconds <= 0f || layer == null) { Build(); return; }
            var focus = deeper ? Focus(from, level) : Vector2.zero;
            leaving = layer;
            leaving.name = "Leaving";
            Fill();
            leaving.SetAsLastSibling();   // the old level fades over the new one going in, under it coming out
            if (!deeper) layer.SetAsLastSibling();
            zoomIn = deeper;
            zoomFocus = deeper ? focus : Focus(level, from);
            zoomCentre = deeper ? Centre(level) : centre;
            var g = st.GalaxyShown;
            zoomDepth = Mathf.Min(from, level) == MapState.Universe && Mathf.Max(from, level) == MapState.Galaxy ? galaxyWidth / (boxes[g].width * pan.Zoom) : tune.ZoomDepth;
            skip = Kit.Rect("Skip", clip, 0, 0, W - 2, H - 2).gameObject.AddComponent<Image>();   // a second tap ends it
            skip.color = new Color32(0, 0, 0, 0); skip.raycastTarget = true;
            skip.gameObject.AddComponent<MapClick>().Do = EndZoom;
            zoomT = 0f;
            ApplyZoom();
        }

        /// <summary>Holds a zoom to <paramref name="level"/> at <paramref name="t"/> (0 to 1) of its time, for pictures.</summary>
        public void ShowAt(int level, float t)
        {
            var wasPosed = posed;
            posed = false;
            Show(level);
            posed = wasPosed;
            if (leaving == null) return;
            zoomT = Mathf.Clamp01(t);
            ApplyZoom();
        }

        void TickZoom(float dt)
        {
            if (leaving == null || posed) return;
            zoomT += dt / tune.ZoomSeconds;
            if (zoomT >= 1f) EndZoom();
            else ApplyZoom();
        }

        void ApplyZoom()
        {
            var e = zoomT * zoomT * (3f - 2f * zoomT);
            var u = zoomIn ? e : 1f - e;   // 0: the outer level as it is, 1: the inner level as it is
            var outer = zoomIn ? leaving : layer;
            var inner = zoomIn ? layer : leaving;
            var (a, b) = MapGeometry.Zoom(u, zoomDepth, zoomFocus.x, zoomFocus.y, zoomCentre.x, zoomCentre.y);
            Place(outer, a);
            Place(inner, b);
        }

        static void Place(RectTransform rt, in LayerPlace p)
        {
            rt.localScale = new Vector3(p.Scale, p.Scale, 1f);
            rt.anchoredPosition = new Vector2(p.X, -p.Y);
            rt.GetComponent<CanvasGroup>().alpha = p.Alpha;
        }

        /// <summary>Ends a zoom where it was going.</summary>
        void EndZoom()
        {
            if (leaving == null) return;
            Kill(leaving.gameObject);
            leaving = null;
            if (skip) Kill(skip.gameObject);
            skip = null;
            zoomT = 1f;
            layer.localScale = Vector3.one;
            layer.anchoredPosition = Vector2.zero;
            layer.GetComponent<CanvasGroup>().alpha = 1f;
        }

        /// <summary>Forgets a zoom without finishing it (the whole screen is made again).</summary>
        void StopZoom() { leaving = null; skip = null; zoomT = 1f; }

        /// <summary>The point of the outer level that opens into the inner one: on a galaxy, the star of your system; on the four galaxies, the galaxy that opens (your own when it goes straight to your system).</summary>
        Vector2 Focus(int outer, int inner)
        {
            if (outer == MapState.Galaxy) return here >= 0 && starWhere != null && plan.GalaxyIndex(plan.Systems[here].Galaxy) == st.GalaxyShown ? starWhere[here] : new Vector2((W - 2) / 2f, (H - 2) / 2f);
            var g = inner == MapState.System && here >= 0 ? plan.GalaxyIndex(plan.Systems[here].Galaxy) : st.GalaxyShown;
            return UniversePoint(g);
        }

        /// <summary>The middle of an inner level on its own layer: the system's circle, or the galaxy's picture.</summary>
        Vector2 Centre(int inner) => inner == MapState.System ? new Vector2(mapX, mapY) : galaxyCentre;
    }
}
