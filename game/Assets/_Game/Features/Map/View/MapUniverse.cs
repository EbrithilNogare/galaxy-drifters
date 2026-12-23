using GD.Features.Map.Sim;
using GD.UI;
using UnityEngine;

namespace GD.Features.Map.View
{
    /// <summary>The Universe level (decisions 2026-12-22): one canvas with the four galaxies and every one of their systems (<see cref="UniverseMap"/>), each galaxy's stars as the dot-matrix hologram in its own shape, its jump links and its name (MapGalaxy.cs).
    /// The canvas only drags (<see cref="UiPan"/> with no zoom), and the drag stops before the galaxies are lost. Out of a system the stage shows its whole galaxy, as large as it fits; on a phone it is bigger than that, and the stage lies halfway between the system and its galaxy's middle. The plate of a pressed star moves with the canvas.
    /// No line runs from one galaxy to another.</summary>
    public sealed partial class MapScreen
    {
        UniverseMap map;
        UiPan pan;
        Vector2 offset;          // where the canvas's top-left corner is on the stage
        Vector2[] canvasAt;      // where the systems are on the canvas
        Vector2[] starWhere;     // and on the stage, as dragged (the plate keeps off them)
        RectTransform tie;       // the open plate and its line: they move with the canvas
        int framed = -1;         // a galaxy the next look is asked to frame

        /// <summary>Where a system is on the stage now, from the top-left corner (tests and pictures).</summary>
        public Vector2 StarAt(string system) => starWhere[plan.SystemIndex(system)];

        void UniverseLayer()
        {
            map = new UniverseMap(plan, tune, W, H, big, Keys);
            var n = plan.Systems.Length;
            canvasAt = new Vector2[n]; starWhere = new Vector2[n];
            pan = UiPan.Make(layer, 0, 0, W - 2, H - 2, map.W, map.H);
            pan.MinZoom = pan.MaxZoom = 1f;   // it only drags
            var (x, y) = FirstLook();
            pan.Show(new Vector2(x, y), 1f);
            offset = pan.Offset; st.PanX = offset.x; st.PanY = offset.y;
            pan.Moved += (to, _) => Dragged(to);
            for (var s = 0; s < n; s++)
            {
                var (sx, sy) = map.At(s);
                canvasAt[s] = new Vector2(sx, sy);
                starWhere[s] = offset + canvasAt[s];
            }

            var canvas = pan.Canvas;
            var px = PixelsPerUnit();
            for (var g = 0; g < plan.Galaxies.Length; g++) Dots(canvas, g, px);
            Links(canvas);
            ReadFlags();
            starNames.Clear(); flagRects.Clear();
            LayWords();
            RouteLines(canvas);
            for (var g = 0; g < plan.Galaxies.Length; g++)
            {
                GalaxyName(canvas, g);
                foreach (var s in plan.SystemsOf(plan.Galaxies[g].Id)) Star(canvas, s, Charted(plan.Galaxies[g]));
            }
            Flags(canvas);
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

        /// <summary>The canvas moved: no further than the limit, and what is on the stage with it (the plate, the places of the stars).</summary>
        void Dragged(Vector2 to)
        {
            var (x, y) = map.Limit(to.x, to.y);
            if (x != to.x || y != to.y) { pan.Show(new Vector2(x, y), 1f); return; }
            var by = to - offset;
            offset = to; st.PanX = x; st.PanY = y;
            for (var s = 0; s < starWhere.Length; s++) starWhere[s] += by;
            if (tie) tie.anchoredPosition += new Vector2(by.x, -by.y);
        }
    }
}
