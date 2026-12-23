using System.Collections.Generic;
using GD.Features.Map.Sim;
using GD.UI;
using UnityEngine;

namespace GD.Features.Map.View
{
    /// <summary>A galaxy on the Universe: its stars as the dot-matrix hologram (<see cref="MapStars"/>) with its name over them, the jump links as thin lines of light, every system a star in its zone's colour, the black hole a dark disc with a lit rim, and you ringed
    /// and pulsing. A galaxy without charts shows its stars but no names. The links out of the system you are in are dashed and brighter: they are the routes that will open with the jump drive (M6).</summary>
    public sealed partial class MapScreen
    {
        const string NoCharts = "No charts. Stars only.";

        /// <summary>The mark round the picked system, and where its hexagon is on the stage (the plate keeps off it).</summary>
        MapHexChase chase;
        float hexY, hexR;

        /// <summary>The width of the level keys at the right.</summary>
        int Keys => big ? tapMin : 40;

        /// <summary>A stage as low and wide as a phone's: the plate has a column of its own, and the flags and names find free spots between the stars (<see cref="MapLabels"/>).</summary>
        bool Low => MapGeometry.Low(W, H, big);

        /// <summary>On a low stage, for each system: where its words and its flag's tag stand on the canvas (null: not drawn). Null on a high stage, where every name stands under its star.</summary>
        Box?[] laidWords, laidTags;

        float NameSize => big ? 2.4f : 2f;

        /// <summary>The galaxy's hologram, in a part of the canvas of its own (a galaxy off the stage is not drawn).</summary>
        void Dots(Transform canvas, int g, float px)
        {
            var gal = plan.Galaxies[g];
            var cell = map.Cell(g);
            float left = Mathf.Round(cell.X), top = Mathf.Round(cell.Y);   // whole units: the dots stay on whole pixels
            var part = Kit.Rect("Galaxy " + gal.Id, canvas, left, top, cell.W, cell.H);
            Vector2 P(float x, float y) { var (sx, sy) = map.At(g, x, y); return new Vector2(sx - left, sy - top); }
            stars.Add(MapStars.Make(part, cell.W, cell.H, SpecksOf(gal.Id), P, px, tune, gal.Id));
        }

        /// <summary>The jump links inside each galaxy.</summary>
        void Links(Transform canvas)
        {
            var lines = Kit.Rect("Links", canvas, 0, 0, map.W, map.H).gameObject.AddComponent<MapLines>();
            lines.raycastTarget = false;
            foreach (var gal in plan.Galaxies)
                foreach (var l in plan.Links(gal.Id))
                    if (l.A == here || l.B == here) lines.Dashed(canvasAt[l.A], canvasAt[l.B], 1.6f, Palette.A(Palette.Holo, .95f), 5, 4);
                    else lines.Add(canvasAt[l.A], canvasAt[l.B], 1f, Palette.A(Palette.Holo, .3f));
        }

        /// <summary>The box of a galaxy's name (and the note of one without charts) on the canvas.</summary>
        Box NameOf(int g)
        {
            var gal = plan.Galaxies[g];
            float w = UiFont.WidthUnits(gal.Name.ToUpperInvariant(), NameSize), h = UiFont.Cap * NameSize;
            if (!Charted(gal) && !FarOut) { w = Mathf.Max(w, UiFont.WidthUnits(NoCharts, ts)); h += 6f + UiFont.Cap * ts; }
            return map.Name(g, w, h);
        }

        void GalaxyName(Transform canvas, int g)
        {
            var gal = plan.Galaxies[g];
            var box = NameOf(g);
            var name = Say(canvas, gal.Name.ToUpperInvariant(), box.MidX, box.Y, Palette.Ink, NameSize, .5f);
            name.name = "Galaxy name " + gal.Id;
            starNames.Add((name, new Rect(box.X + offset.x, box.Y + offset.y, box.W, UiFont.Cap * NameSize), -1));
            if (!Charted(gal) && !FarOut) Say(canvas, NoCharts, box.MidX, box.Y + UiFont.Cap * NameSize + 6f, Palette.Dim, ts, .5f);
        }

        /// <summary>The words and tags of a low stage, galaxy by galaxy, so that none lies on another (no two galaxies share a part of the canvas).</summary>
        void LayWords()
        {
            laidWords = laidTags = null;
            if (!Low) return;
            laidWords = new Box?[plan.Systems.Length]; laidTags = new Box?[plan.Systems.Length];
            for (var g = 0; g < plan.Galaxies.Length; g++)
            {
                var gal = plan.Galaxies[g];
                var systems = plan.SystemsOf(gal.Id);
                var charted = Charted(gal);
                var cell = map.Cell(g);
                var picture = map.Picture(g);
                var input = new MapLabels.Star[systems.Length];
                var picked = -1;
                for (var i = 0; i < systems.Length; i++)
                {
                    var s = systems[i];
                    var spot = FlagBoard.At(spots, s);
                    input[i] = new MapLabels.Star
                    {
                        X = canvasAt[s].x - cell.X, Y = canvasAt[s].y - cell.Y,
                        Name = Named(s, charted) ? UiFont.WidthUnits(plan.Systems[s].Name.ToUpperInvariant(), ts) : 0f,
                        Here = charted && s == here && !FarOut ? UiFont.WidthUnits("You are here", ts * .9f) : 0f,
                        Tag = spot == null ? 0f : MapGeometry.FlagTag(true, big, tapMin, ts, FlagCountWidth(spot)).w,
                    };
                    if (s == st.SystemPicked) picked = i;
                }
                var name = NameOf(g);
                var taken = new List<Box> { new Box(name.X - cell.X, name.Y - cell.Y, name.W, name.H) };
                var laid = MapLabels.Place(input, picked, MapGeometry.StarScale(big), UiFont.Cap * ts, MapGeometry.FlagTag(true, big, tapMin, ts, 0f).h, taken,
                    new Box(0f, 0f, cell.W, cell.H), picture.MidX - cell.X, picture.MidY - cell.Y);
                for (var i = 0; i < systems.Length; i++)
                {
                    if (laid.Words[i] is Box w) laidWords[systems[i]] = new Box(w.X + cell.X, w.Y + cell.Y, w.W, w.H);
                    if (laid.Tags[i] is Box t) laidTags[systems[i]] = new Box(t.X + cell.X, t.Y + cell.Y, t.W, t.H);
                }
            }
        }

        /// <summary>The name of a star and "You are here" under it, as a box (no size in a galaxy with no names).</summary>
        Box WordsOf(int s, Vector2 p, float k, bool charted)
        {
            if (!charted) return MapGeometry.NameBox(p.x, p.y, k, 0f, 0f);
            float cap = UiFont.Cap * ts, wide = UiFont.WidthUnits(plan.Systems[s].Name.ToUpperInvariant(), ts);
            if (s != here || FarOut) return MapGeometry.NameBox(p.x, p.y, k, wide, cap);
            var w = Mathf.Max(wide, UiFont.WidthUnits("You are here", ts * .9f));
            var first = MapGeometry.NameBox(p.x, p.y, k, w, cap);
            return new Box(first.X, first.Y, first.W, MapGeometry.NameBox(p.x, p.y, k, w, cap, 1).Bottom - first.Y);
        }

        /// <summary>One star on the canvas: a soft glow in the zone's colour, a bright core, the black hole's dark disc, the pulsing ring of "you", the running hexagon (<see cref="MapHexChase"/>) round the one whose plate is open, its name, and a press.</summary>
        void Star(Transform canvas, int s, bool charted)
        {
            var p = canvasAt[s];
            var node = plan.Systems[s];
            var tint = charted ? ZoneColour(node.Zone) : Palette.Hex("#6f86a8");
            float full = MapGeometry.StarScale(big), k = full * Mathf.Clamp(st.Zoom, .6f, 1f);   // far out the stars are smaller, what takes a press is not
            if (node.IsHole)
            {
                Halo(canvas, p.x, p.y, 46 * k, Palette.A(Palette.Lode, .55f));
                Dot(canvas, p.x, p.y, 13 * k, Palette.Hex("#020306"));
                Ring(canvas, p.x, p.y, 15 * k, 15 * k, .09f, Palette.A(Palette.Lode, 1f));
                Ring(canvas, p.x, p.y, 23 * k, 9 * k, .05f, Palette.A(Palette.LodeText, .7f));
            }
            else
            {
                Halo(canvas, p.x, p.y, 30 * k, Palette.A(tint, .6f));
                Dot(canvas, p.x, p.y, 7 * k, Color32.Lerp(tint, Palette.White, .7f));
            }
            if (s == here)
            {
                var ring = Ring(canvas, p.x, p.y, 22 * k, 22 * k, .07f, Palette.Holo);
                Pulse(ring, 22 * k);
            }
            var words = laidWords == null ? WordsOf(s, p, k, Named(s, charted)) : laidWords[s];   // under the star, on a low stage wherever there is room (or nowhere)
            if (s == st.SystemPicked)
            {
                var (middle, radius) = MapGeometry.HexAround(p.x, p.y, k, words ?? MapGeometry.NameBox(p.x, p.y, k, 0f, 0f));
                chase = MapHexChase.Make(canvas, p.x, middle, radius, k, Palette.Holo);
                chase.At(clock);
                hexY = middle + offset.y; hexR = radius;
            }
            if (Named(s, charted) && words is Box at)
            {
                var name = node.Name.ToUpperInvariant();
                var label = Say(canvas, name, at.MidX, at.Y, s == st.SystemPicked ? Palette.ChosenText : s == here ? Palette.White : Palette.Menu, ts, .5f);
                label.name = "Name " + node.Id;
                var wide = UiFont.WidthUnits(name, ts);
                starNames.Add((label, new Rect(at.MidX - wide / 2f + offset.x, at.Y + offset.y, wide, UiFont.Cap * ts), s));
                if (s == here && !FarOut)
                {
                    var here0 = Say(canvas, "You are here", at.MidX, at.Y + UiFont.Cap * ts + 4, Palette.Holo, ts * .9f, .5f);
                    var w2 = UiFont.WidthUnits("You are here", ts * .9f);
                    starNames.Add((here0, new Rect(at.MidX - w2 / 2f + offset.x, at.Y + UiFont.Cap * ts + 4 + offset.y, w2, UiFont.Cap * ts * .9f), s));
                }
            }
            Hit(canvas, p.x, p.y, 44 * full, () => { st.SystemPicked = s; Build(); }).name = "Hit " + node.Id;
        }
    }
}
