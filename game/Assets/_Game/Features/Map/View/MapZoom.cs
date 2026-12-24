using GD.Core.View;
using GD.Features.Map.Sim;
using GD.UI;
using UnityEngine;
using UnityEngine.UI;

namespace GD.Features.Map.View
{
    /// <summary>The zoom between levels (decisions 2026-12-15: it zooms in and out, it does not slide): going deeper, the universe grows round your star, up to data/maptuning.json zoomDepth times,
    /// and fades, while the new level grows out of that point to its full size and moves to its own middle; going back is the same run backwards. It takes zoomSeconds, eased at both ends; a second tap anywhere ends it.</summary>
    public sealed partial class MapScreen
    {
        RectTransform leaving;
        Image skip;
        float zoomT = 1f;
        bool zoomIn;
        Vector2 zoomFocus, zoomCentre;   // stage units: your star on the universe, the middle of the system's circle

        /// <summary>True while a zoom runs.</summary>
        public bool Zooming => leaving != null;

        public void Show(int level)
        {
            EndZoom();
            if (level == st.Level) return;
            var deeper = level > st.Level;
            st.Level = level;
            st.SystemPicked = -1;
            if (level == MapState.Universe) st.PanX = float.NaN;   // out of your system: onto it
            if (posed || tune.ZoomSeconds <= 0f || layer == null) { Build(); return; }
            leaving = layer;
            leaving.name = "Leaving";
            Fill();
            leaving.SetAsLastSibling();   // the old level fades over the new one going in, under it coming out
            if (!deeper) layer.SetAsLastSibling();
            zoomIn = deeper;
            zoomFocus = here >= 0 && starWhere != null ? starWhere[here] : new Vector2((W - 2) / 2f, (H - 2) / 2f);
            zoomCentre = new Vector2(mapX, mapY);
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
            var (a, b) = MapGeometry.Zoom(u, tune.ZoomDepth, zoomFocus.x, zoomFocus.y, zoomCentre.x, zoomCentre.y);
            Place(outer, a);
            Place(inner, b);
            glow?.Zoom(shownZoom * a.Scale);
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
            Scrap.Kill(leaving.gameObject);
            leaving = null;
            if (skip) Scrap.Kill(skip.gameObject);
            skip = null;
            zoomT = 1f;
            layer.localScale = Vector3.one;
            layer.anchoredPosition = Vector2.zero;
            layer.GetComponent<CanvasGroup>().alpha = 1f;
            glow?.Zoom(shownZoom);
        }

        /// <summary>Forgets a zoom without finishing it (the whole screen is made again).</summary>
        void StopZoom() { leaving = null; skip = null; zoomT = 1f; }
    }
}
