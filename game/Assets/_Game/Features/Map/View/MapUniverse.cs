using GD.Features.Map.Sim;
using GD.UI;
using UnityEngine;

namespace GD.Features.Map.View
{
    /// <summary>The four galaxies (the Universe level, the user's pick "Four galaxies"): each galaxy's stars as the dot-matrix hologram in its own shape (made again when the zoom changes, so the dots stay sharp), its name under it and you ringed in your own galaxy. The one picked is drawn brighter and the others darker. They lie on one big canvas (data/maptuning.json universe, galaxyBox; each galaxy where data/galaxies.json puts it), the same at every screen size: the player drags it and zooms it with the wheel or two
    /// fingers (<see cref="UiPan"/>, decisions 2026-12-13 "galaxies stay put, the map drags"); the first look has the player's own galaxy in the middle, later looks keep the view.
    /// A press on a galaxy opens its card, which can open that galaxy's map.</summary>
    public sealed partial class MapScreen
    {
        UiPan pan;
        Rect[] boxes;
        float starZoom, restar;

        /// <summary>Where the middle of a galaxy's picture is on the stage now (the canvas dragged and zoomed).</summary>
        Vector2 UniversePoint(int g)
        {
            if (pan == null || boxes == null || g < 0 || g >= boxes.Length) return new Vector2((W - 2) / 2f, (H - 2) / 2f);
            return pan.Offset + boxes[g].center * pan.Zoom;
        }

        /// <summary>The stars of the four galaxies for the zoom of the canvas now.</summary>
        void UniverseStars()
        {
            foreach (var s in stars) if (s.Rect) Kill(s.Rect.gameObject);
            stars.Clear();
            starZoom = pan.Zoom;
            var px = PixelsPerUnit() * starZoom;
            for (var g = 0; g < plan.Galaxies.Length; g++)
            {
                var gal = plan.Galaxies[g];
                var fit = GalaxyFit.Of(plan, gal.Id, MapGeometry.UniverseRoom(gal, tune));
                Vector2 P(float x, float y) { var (sx, sy) = fit.At(x, y); return new Vector2(sx, sy); }
                var s = MapStars.Make(groups[g], tune.UniverseW, tune.UniverseH, SpecksOf(gal.Id), P, px, tune, gal.Id, st.GalaxyPicked == g ? PickedLift : 1f);
                s.Rect.SetAsFirstSibling();
                stars.Add(s);
            }
            Breathe(true);
        }

        /// <summary>After the canvas was zoomed, the stars are made again for the new size (a fifth of a second after the last change).</summary>
        void TickUniverse(float dt)
        {
            if (pan == null || st.Level != MapState.Universe || Mathf.Abs(pan.Zoom - starZoom) < .01f) { restar = .2f; return; }
            restar -= dt;
            if (restar <= 0f) UniverseStars();
        }

        /// <summary>How much brighter the dots of the picked galaxy are, and how much of the others is left while one is picked.</summary>
        const float PickedLift = 1.7f, Others = .45f;

        RectTransform[] groups;   // one for each galaxy: its links, stars and marks, dimmed together

        void UniverseLayer()
        {
            float uw = tune.UniverseW, uh = tune.UniverseH;
            pan = UiPan.Make(layer, 0, 0, W - 2, H - 2, uw, uh);
            var canvas = pan.Canvas;
            boxes = new Rect[plan.Galaxies.Length];
            groups = new RectTransform[plan.Galaxies.Length];
            for (var g = 0; g < plan.Galaxies.Length; g++)
            {
                var gal = plan.Galaxies[g];
                var on = st.GalaxyPicked == g;
                var group = groups[g] = Kit.Rect("Galaxy " + gal.Id, canvas, 0, 0, uw, uh);
                group.gameObject.AddComponent<CanvasGroup>().alpha = on || st.GalaxyPicked < 0 ? 1f : Others;
                var where = Draw(group, g, MapGeometry.UniverseRoom(gal, tune), false, 0f, out var used);
                var box = boxes[g] = used;
                var picked = g;   // the press keeps its own galaxy (the loop's g has moved on by then)
                foreach (var s in plan.SystemsOf(gal.Id)) Star(group, s, where[s], gal.Charted, false);
                Say(canvas, gal.Name.ToUpperInvariant(), box.center.x, box.yMax + 12, on ? Palette.ChosenText : st.GalaxyPicked < 0 ? Palette.Menu : Palette.Dim, ts, .5f);
                Hit(group, box.center.x, box.center.y, Mathf.Max(box.width, box.height) * 1.2f, () => { st.GalaxyPicked = picked; Build(); });
            }
            if (Low) pan.MinZoom = MapGeometry.FurthestOut;
            if (float.IsNaN(st.PanX))
            {
                var mine = here >= 0 ? plan.GalaxyIndex(plan.Systems[here].Galaxy) : 0;
                var home = boxes[Mathf.Max(0, mine)].center;
                var zoom = 1f;
                if (Low)   // on a phone the first look is far enough out that a galaxy is smaller here than on its own level
                {
                    var own = GalaxyFit.Of(plan, plan.Galaxies[Mathf.Max(0, mine)].Id, MapGeometry.GalaxyRoom(W, H, big, Keys, W));
                    zoom = MapGeometry.FirstZoom(own.Used.W, boxes[Mathf.Max(0, mine)].width, pan.MinZoom);
                }
                pan.Center(home.x, home.y, zoom);
            }
            else pan.Show(new Vector2(st.PanX, st.PanY), st.PanZoom);
            pan.Moved += (offset, zoom) => { st.PanX = offset.x; st.PanY = offset.y; st.PanZoom = zoom; };
            // the words stay on the window, over the canvas
            UniverseStars();
            Say(layer, "Four galaxies", 16, 14, Palette.Ink, big ? 2.4f : 2f);
            Say(layer, "Drag to look round. Press a galaxy.", 16, 14 + (big ? 30 : 22), Palette.Dim);
        }
    }
}
