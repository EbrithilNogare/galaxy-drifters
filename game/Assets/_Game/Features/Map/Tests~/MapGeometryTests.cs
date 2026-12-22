using System.Collections.Generic;
using GD.App.Sim.Tests;
using GD.Features.Map.Sim;
using NUnit.Framework;

namespace GD.Features.Map.Tests
{
    public class MapGeometryTests
    {
        // The screen's content in GUI units (Hud's ScreenFrame: the view less 64 by 110 on a phone, by 78 on a desktop) and the level keys' width.
        static readonly (string name, float w, float h, bool big, float keys)[] Stages =
        {
            ("16:9 1920x1080", 1307, 693, false, 40), ("16:9 1280x720", 1216, 642, false, 40),
            ("4:3 1600x1200", 1079, 779, false, 40), ("4:3 1024x768", 960, 690, false, 40),
            ("phone 2532x1170", 1202, 475, true, 56), ("phone 2340x1080", 1106, 430, true, 56), ("phone 844x390", 780, 280, true, 56),
        };

        static (MapPlan plan, MapTuning tune) Game()
        {
            var data = AppSimTests.RepoData();
            return (new MapPlan(data), MapTuning.Of(data));
        }

        [Test]
        public void TheGalaxyShrinksToExactlyItsPlaceAmongTheFourAndGrowsBack()
        {
            var (plan, tune) = Game();
            Assert.That(plan.Galaxies.Length, Is.EqualTo(4));
            foreach (var (name, w, h, big, keys) in Stages)
                foreach (var g in plan.Galaxies)
                {
                    var own = GalaxyFit.Of(plan, g.Id, MapGeometry.GalaxyRoom(w, h, big, keys, w));
                    var four = GalaxyFit.Of(plan, g.Id, MapGeometry.UniverseRoom(g, tune));
                    var first = MapGeometry.FirstZoom(own.Used.W, four.Used.W, MapGeometry.FurthestOut);
                    foreach (var zoom in new[] { first, 1f, 1.7f })
                    {
                        // the canvas as the screen first shows it: this galaxy in the middle
                        float ox = (w - 2) / 2f - four.Used.MidX * zoom, oy = (h - 2) / 2f - four.Used.MidY * zoom;
                        var there = new Box(ox + four.Used.X * zoom, oy + four.Used.Y * zoom, four.Used.W * zoom, four.Used.H * zoom);
                        var depth = MapGeometry.Depth(own, four, zoom);
                        var what = name + " " + g.Id + " zoom " + zoom;
                        foreach (var u in new[] { 0f, .2f, .5f, .8f, 1f })
                        {
                            var (outer, inner) = MapGeometry.Zoom(u, depth, there.MidX, there.MidY, own.Used.MidX, own.Used.MidY);
                            foreach (var s in plan.SystemsOf(g.Id))
                            {
                                var (x, y) = plan.Position(s);
                                var (ax, ay) = four.At(x, y);
                                var (bx, by) = own.At(x, y);
                                Assert.That(inner.X + inner.Scale * bx, Is.EqualTo(outer.X + outer.Scale * (ox + ax * zoom)).Within(.05f), what + " u " + u);
                                Assert.That(inner.Y + inner.Scale * by, Is.EqualTo(outer.Y + outer.Scale * (oy + ay * zoom)).Within(.05f), what + " u " + u);
                            }
                        }
                        // the two ends are the two levels as they are
                        var at0 = MapGeometry.Zoom(0f, depth, there.MidX, there.MidY, own.Used.MidX, own.Used.MidY);
                        Same(at0.inner.On(own.Used), there, what + " among the four");
                        Assert.That((at0.outer.Scale, at0.outer.X, at0.outer.Y, at0.outer.Alpha, at0.inner.Alpha), Is.EqualTo((1f, 0f, 0f, 1f, 0f)), what);
                        var at1 = MapGeometry.Zoom(1f, depth, there.MidX, there.MidY, own.Used.MidX, own.Used.MidY);
                        Same(at1.outer.On(there), own.Used, what + " on its own");
                        Assert.That(at1.inner.Scale, Is.EqualTo(1f).Within(1e-4f), what);
                        Assert.That((at1.outer.Alpha, at1.inner.Alpha), Is.EqualTo((0f, 1f)), what);
                        if (zoom == first) Assert.That(depth, Is.GreaterThan(1.2f), what + ": going out, the galaxy gets smaller");
                    }
                }
        }

        static void Same(Box a, Box b, string what)
        {
            Assert.That(a.X, Is.EqualTo(b.X).Within(.05f), what);
            Assert.That(a.Y, Is.EqualTo(b.Y).Within(.05f), what);
            Assert.That(a.W, Is.EqualTo(b.W).Within(.05f), what);
            Assert.That(a.H, Is.EqualTo(b.H).Within(.05f), what);
        }

        // a name is never wider than this in the game's font (the widest of the star names is under 6.4 a letter at size 1)
        static float Wide(string words, float size) => 6.5f * words.Length * size;

        [Test]
        public void OnAPhoneNoFlagHidesANeighbourAndNoStarLiesUnderThePlate()
        {
            var (plan, _) = Game();
            var bad = new List<string>();
            var checkedSystems = 0;
            foreach (var (name, w, h, big, keys) in Stages)
            {
                if (!MapGeometry.Low(w, h, big)) continue;
                float k = MapGeometry.StarScale(big), ts = 1.6f, cap = 7 * ts, tapMin = 56;
                var column = MapGeometry.PlateColumn(w, h, keys);
                var chips = w - keys - 28 - 420;   // the five order chips at the top, left of the level keys
                foreach (var g in plan.Galaxies)
                {
                    var fit = GalaxyFit.Of(plan, g.Id, MapGeometry.GalaxyRoom(w, h, big, keys, chips));
                    var systems = plan.SystemsOf(g.Id);
                    foreach (var s in systems)
                    {
                        checkedSystems++;
                        var (px, py) = plan.Position(s);
                        var (x, y) = fit.At(px, py);
                        var label = MapGeometry.NameBox(x, y, k, Wide(plan.Systems[s].Name, ts), cap);
                        foreach (var (what, box) in new[] { ("star", MapGeometry.RingBox(x, y, k)), ("name", label) })
                        {
                            if (box.Right > column.X) bad.Add($"{name}: the {what} of {plan.Systems[s].Id} lies under the plate by {box.Right - column.X:0}");
                            if (box.X < 0 || box.Bottom > h) bad.Add($"{name}: the {what} of {plan.Systems[s].Id} is off the stage");
                        }
                        var (_, r) = MapGeometry.HexAround(y, k, label);   // the picked star's hexagon
                        if (x + r * .866f > column.X) bad.Add($"{name}: the hexagon of {plan.Systems[s].Id} reaches under the plate by {x + r * .866f - column.X:0}");
                        if (x - r * .866f < 0) bad.Add($"{name}: the hexagon of {plan.Systems[s].Id} is off the stage");
                        var keep = new List<Box> { new Box(chips, 14, w - chips, tapMin), new Box(0, 0, 200, 52) };
                        var others = new List<(string, Box)>();
                        foreach (var o in systems)
                        {
                            var (qx, qy) = plan.Position(o);
                            var (ox, oy) = fit.At(qx, qy);
                            var ring = MapGeometry.RingBox(ox, oy, k);
                            var words = MapGeometry.NameBox(ox, oy, k, Wide(plan.Systems[o].Name, ts), cap);
                            keep.Add(ring); keep.Add(words);
                            if (o != s) { others.Add((plan.Systems[o].Id + "'s ring", ring)); others.Add((plan.Systems[o].Id + "'s name", words)); }
                        }
                        var (tw, th) = MapGeometry.FlagTag(true, big, tapMin, ts, Wide("x2", ts));   // the widest tag: with a count of two orders or more
                        var tag = MapGeometry.FlagSpotFor(x, y, k, tw, th, keep, new Box(0, 0, column.X, h));
                        foreach (var (what, box) in others) if (tag.Overlaps(box)) bad.Add($"{name}: the flag of {plan.Systems[s].Id} covers {what} by {tag.Shared(box):0}");
                        if (tag.X < 0 || tag.Y < 0 || tag.Right > w || tag.Bottom > h) bad.Add($"{name}: the flag of {plan.Systems[s].Id} is off the stage");
                    }
                }
            }
            Assert.That(checkedSystems, Is.EqualTo(3 * plan.Systems.Length));
            Assert.That(bad, Is.Empty, string.Join("\n", bad));
        }
    }
}
