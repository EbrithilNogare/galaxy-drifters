using GD.Features.Map.Sim;
using GD.UI;
using UnityEngine;

namespace GD.Features.Map.View
{
    /// <summary>The four galaxies (the Universe level, the user's pick "Four galaxies"): each galaxy's stars as the dot-matrix hologram in its own shape (made again when the zoom changes, so the dots stay sharp), its name under it, you ringed in your own galaxy, and the black-hole tunnels between them as dashed purple
    /// lines from hole to hole. They lie on one big canvas (data/maptuning.json universe, galaxyBox; each galaxy where data/galaxies.json puts it), the same at every screen size: the player drags it and zooms it with the wheel or two
    /// fingers (<see cref="UiPan"/>, decisions 2026-12-13 "galaxies stay put, the map drags"); the first look has the player's own galaxy in the middle, later looks keep the view. Every tunnel is locked: nothing can cross a black hole
    /// yet. A press on a galaxy opens its card, which can open that galaxy's map.</summary>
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
                var b = plan.Bounds(gal.Id);
                b = (b.x0 - .7f, b.y0 - .7f, b.x1 + .7f, b.y1 + .7f);
                var box = boxes[g];
                float bw = b.x1 - b.x0, bh = b.y1 - b.y0, scale = Mathf.Min(box.width / bw, box.height / bh);
                Vector2 P(float x, float y) => new Vector2(box.x + (x - b.x0) * scale, box.y + (y - b.y0) * scale);
                var s = MapStars.Make(pan.Canvas, tune.UniverseW, tune.UniverseH, SpecksOf(gal.Id), P, px, tune, gal.Id);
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

        void UniverseLayer()
        {
            float uw = tune.UniverseW, uh = tune.UniverseH, cw = tune.GalaxyW, ch = tune.GalaxyH;
            pan = UiPan.Make(layer, 0, 0, W - 2, H - 2, uw, uh);
            var canvas = pan.Canvas;
            var where = new Vector2[plan.Systems.Length];
            boxes = new Rect[plan.Galaxies.Length];
            for (var g = 0; g < plan.Galaxies.Length; g++)
            {
                var gal = plan.Galaxies[g];
                float cx = uw * gal.AtX, cy = uh * gal.AtY;
                var w = Draw(canvas, g, cx - cw / 2f, cy - ch / 2f, cw, ch * .86f, false, 0f, out var used);
                boxes[g] = used;
                foreach (var s in plan.SystemsOf(gal.Id)) where[s] = w[s];
            }
            var lines = Kit.Rect("Tunnels", canvas, 0, 0, uw, uh).gameObject.AddComponent<MapLines>();
            lines.raycastTarget = false;
            foreach (var t in plan.Tunnels()) lines.Dashed(where[t.A], where[t.B], 1.6f, Palette.A(Palette.Lode, .9f), 6, 5);
            for (var g = 0; g < plan.Galaxies.Length; g++)
            {
                var gal = plan.Galaxies[g];
                var box = boxes[g];
                var on = st.GalaxyPicked == g;
                var picked = g;   // the press keeps its own galaxy (the loop's g has moved on by then)
                foreach (var s in plan.SystemsOf(gal.Id)) Star(canvas, s, where[s], gal.Charted, false);
                if (on) Ring(canvas, box.center.x, box.center.y, Mathf.Max(box.width, box.height) * 1.25f, Mathf.Max(box.width, box.height) * 1.25f, .01f, Palette.A(Palette.Chosen, .8f));
                Say(canvas, gal.Name.ToUpperInvariant(), box.center.x, box.yMax + 12, on ? Palette.ChosenText : Palette.Menu, ts, .5f);
                Hit(canvas, box.center.x, box.center.y, Mathf.Max(box.width, box.height) * 1.2f, () => { st.GalaxyPicked = picked; Build(); });
            }
            if (float.IsNaN(st.PanX))
            {
                var mine = here >= 0 ? plan.GalaxyIndex(plan.Systems[here].Galaxy) : 0;
                var home = boxes[Mathf.Max(0, mine)].center;
                pan.Center(home.x, home.y, 1f);
            }
            else pan.Show(new Vector2(st.PanX, st.PanY), st.PanZoom);
            pan.Moved += (offset, zoom) => { st.PanX = offset.x; st.PanY = offset.y; st.PanZoom = zoom; };
            // the words stay on the window, over the canvas
            UniverseStars();
            Say(layer, "Four galaxies", 16, 14, Palette.Ink, big ? 2.4f : 2f);
            Say(layer, "Drag to look round. Tunnels between them open at the black holes.", 16, 14 + (big ? 30 : 22), Palette.Dim);
        }
    }
}
