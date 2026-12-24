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

        /// <summary>On a low stage, for each system: where its words and its flag's tag stand, from the star (null: not drawn). Null on a high stage, where every name stands under its star.</summary>
        Box?[] laidWords, laidTags;

        float NameSize => big ? 2.4f : 2f;

        /// <summary>The galaxy's hologram, in a part of the canvas of its own (a galaxy off the stage is not drawn).</summary>
        void Dots(Transform canvas, int g, float px)
        {
            var gal = plan.Galaxies[g];
            var cell = one.Cell(g);
            float left = Mathf.Round(cell.X), top = Mathf.Round(cell.Y);
            Vector2 P(float x, float y) { var (sx, sy) = one.At(g, x, y); return new Vector2(sx - left, sy - top); }
            stars.Add(MapStars.Make(canvas, left, top, cell.W, cell.H, SpecksOf(gal.Id), P, px, tune, gal.Id, glow.Stars));
        }

        /// <summary>The jump links inside each galaxy.</summary>
        void Links(Transform canvas)
        {
            var lines = MapLinks.Make(canvas, "Links", one.W, one.H, glow.Links);
            foreach (var gal in plan.Galaxies)
                foreach (var l in plan.Links(gal.Id))
                    if (l.A == here || l.B == here) lines.Add(canvasAt[l.A], canvasAt[l.B], 1.6f, Palette.A(Palette.Holo, .95f), 5, 4);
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
            var box = one.Name(g, 0f, 0f);
            var pin = Pin(canvas, "Galaxy pin " + gal.Id, new Vector2(box.X, box.Y + UniverseMap.NameUp));   // the middle of the top of its room; the name stands over that at every zoom
            var name = Word(pin, gal.Name.ToUpperInvariant(), Palette.Ink, NameSize, -1, true);
            name.Text.name = "Galaxy name " + gal.Id;
            name.Put(0f, -UniverseMap.NameUp);
            galaxyNames.Add(name);
            if (!Charted(gal)) Word(pin, NoCharts, Palette.Dim, ts, -1, false).Put(0f, UiFont.Cap * NameSize + 6f - UniverseMap.NameUp);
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
                        X = map.At(s).x - cell.X, Y = map.At(s).y - cell.Y,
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
                    if (laid.Words[i] is Box w) laidWords[systems[i]] = new Box(w.X - input[i].X, w.Y - input[i].Y, w.W, w.H);
                    if (laid.Tags[i] is Box t) laidTags[systems[i]] = new Box(t.X - input[i].X, t.Y - input[i].Y, t.W, t.H);
                }
            }
        }

        /// <summary>The name of a star and "You are here" under it, as a box from the star (no size when it has no name).</summary>
        Box WordsOf(int s, float k, bool named)
        {
            if (!named) return MapGeometry.NameBox(0f, 0f, k, 0f, 0f);
            float cap = UiFont.Cap * ts, wide = UiFont.WidthUnits(plan.Systems[s].Name.ToUpperInvariant(), ts);
            if (s != here || FarOut) return MapGeometry.NameBox(0f, 0f, k, wide, cap);
            var w = Mathf.Max(wide, UiFont.WidthUnits("You are here", ts * .9f));
            var first = MapGeometry.NameBox(0f, 0f, k, w, cap);
            return new Box(first.X, first.Y, first.W, MapGeometry.NameBox(0f, 0f, k, w, cap, 1).Bottom - first.Y);
        }

        /// <summary>One star on the canvas: a soft glow in the zone's colour, a bright core, the black hole's dark disc, the pulsing ring of "you", the running hexagon (<see cref="MapHexChase"/>) round the one whose plate is open, its name, and a press.</summary>
        void Star(Transform canvas, int s, bool charted)
        {
            var node = plan.Systems[s];
            var tint = charted ? ZoneColour(node.Zone) : Palette.Hex("#6f86a8");
            var pin = Pin(canvas, "Star " + node.Id, canvasAt[s]);
            var parts = Kit.Rect("Marks", pin, 0, 0, 0, 0);
            marks.Add(parts);
            var k = MapGeometry.StarScale(big);
            if (node.IsHole)
            {
                Halo(parts, 0, 0, 46 * k, Palette.A(Palette.Lode, .55f));
                Dot(parts, 0, 0, 13 * k, Palette.Hex("#020306"));
                Ring(parts, 0, 0, 15 * k, 15 * k, .09f, Palette.A(Palette.Lode, 1f));
                Ring(parts, 0, 0, 23 * k, 9 * k, .05f, Palette.A(Palette.LodeText, .7f));
            }
            else
            {
                Halo(parts, 0, 0, 30 * k, Palette.A(tint, .6f));
                Dot(parts, 0, 0, 7 * k, Color32.Lerp(tint, Palette.White, .7f));
            }
            if (s == here) Pulse(Ring(parts, 0, 0, 22 * k, 22 * k, .07f, Palette.Holo), 22 * k);
            if (s == st.SystemPicked)
            {
                chase = MapHexChase.Make(pin, 0f, 0f, 11f * k, k, Palette.Holo);
                chase.At(clock);
            }
            if (charted)
            {
                var name = Word(pin, node.Name.ToUpperInvariant(), s == st.SystemPicked ? Palette.ChosenText : s == here ? Palette.White : Palette.Menu, ts, s, s == here || s == st.SystemPicked);
                name.Text.name = "Name " + node.Id;
                if (s == here) Word(pin, "You are here", Palette.Holo, ts * .9f, s, false).Below = UiFont.Cap * ts + 4;
            }
            Hit(pin, 0, 0, 44 * k, () => Pick(s)).name = "Hit " + node.Id;
        }
    }
}
