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

        const float K = 1.5f, Ts = 1.6f, Cap = 7f * Ts, TapMin = 56f;

        /// <summary>The words of the Galaxy level on a low stage as the screen lays them out, and what is wrong with them.</summary>
        static int Lay(MapPlan plan, Galaxy g, float w, float h, float keys, int here, int picked, ICollection<int> flagged, List<string> bad, string what)
        {
            float chips = flagged.Count > 0 ? w - keys - 28 - 420 : w;   // the five order chips at the top, left of the level keys
            var column = MapGeometry.PlateColumn(w, h, keys);
            var fit = GalaxyFit.Of(plan, g.Id, MapGeometry.GalaxyRoom(w, h, true, keys, chips));
            var systems = plan.SystemsOf(g.Id);
            var stars = new MapLabels.Star[systems.Length];
            var pick = -1;
            for (var i = 0; i < systems.Length; i++)
            {
                var s = systems[i];
                var (px, py) = plan.Position(s);
                var (x, y) = fit.At(px, py);
                stars[i] = new MapLabels.Star { X = x, Y = y, Name = Wide(plan.Systems[s].Name, Ts), Here = s == here ? Wide("You are here", Ts * .9f) : 0f, Tag = flagged.Contains(s) ? MapGeometry.FlagTag(true, true, TapMin, Ts, Wide("x2", Ts)).w : 0f };
                if (s == picked) pick = i;
            }
            var th = MapGeometry.FlagTag(true, true, TapMin, Ts, 0f).h;
            var fixedWords = new List<Box> { new Box(0, 0, 24 + Wide(g.Name, 2.4f), 34) };
            if (flagged.Count > 0) fixedWords.Add(new Box(chips, 14, w - chips, TapMin));
            var stage = new Box(0, 0, column.X, h);
            var laid = MapLabels.Place(stars, pick, K, Cap, th, fixedWords, stage, fit.Used.MidX, fit.Used.MidY);

            var words = new List<(string, Box)>();
            for (var i = 0; i < fixedWords.Count; i++) words.Add((i == 0 ? "the title" : "the chips", fixedWords[i]));
            var names = 0;
            for (var i = 0; i < systems.Length; i++)
            {
                var id = plan.Systems[systems[i]].Id;
                var ring = MapGeometry.RingBox(stars[i].X, stars[i].Y, K);
                if (ring.Right > column.X) bad.Add($"{what}: the star {id} lies under the plate");
                if (ring.X < 0 || ring.Bottom > h) bad.Add($"{what}: the star {id} is off the stage");
                var must = i == pick || stars[i].Here > 0f;
                if (laid.Words[i] is Box name)
                {
                    names++;
                    words.Add(("the name of " + id, name));
                    if (!MapLabels.Own(stars, i, name)) { if (must) forced++; else bad.Add($"{what}: the name of {id} stands nearer to another star"); }
                    if (name.X < 0 || name.Right > column.X || name.Y < 0 || name.Bottom > h) bad.Add($"{what}: the name of {id} leaves the stage");
                }
                else if (must) bad.Add($"{what}: the name of {id} is not drawn");
                if (stars[i].Tag > 0f)
                {
                    if (!(laid.Tags[i] is Box tag)) { bad.Add($"{what}: {id} has no flag"); continue; }
                    words.Add(("the flag of " + id, tag));
                    if (tag.X < 0 || tag.Y < 0 || tag.Right > w || tag.Bottom > h) bad.Add($"{what}: the flag of {id} is off the stage");
                    for (var o = 0; o < systems.Length; o++)
                        if (o != i && tag.Overlaps(MapGeometry.RingBox(stars[o].X, stars[o].Y, K))) bad.Add($"{what}: the flag of {id} covers the star {plan.Systems[systems[o]].Id}");
                }
            }
            if (pick >= 0)
            {
                var star = stars[pick];
                var (_, r) = MapGeometry.HexAround(star.X, star.Y, K, laid.Words[pick] ?? default);
                if (star.X + r * .866f > column.X + 1f) bad.Add($"{what}: the picked hexagon reaches under the plate by {star.X + r * .866f - column.X:0}");
            }
            for (var i = 0; i < words.Count; i++)
                for (var j = i + 1; j < words.Count; j++)
                    if (words[i].Item2.Overlaps(words[j].Item2) && !(words[i].Item1 == "the title" && words[j].Item1 == "the chips")) bad.Add($"{what}: {words[i].Item1} lies on {words[j].Item1}");
            return names;
        }

        static int forced;

        static readonly (string name, float w, float h, float keys)[] Phones = { ("2532x1170", 1202, 475, 56), ("2340x1080", 1106, 430, 56), ("844x390", 780, 280, 56) };

        [Test]
        public void OnAPhoneNoTwoWordsLieOnEachOtherAndTheNamesThatMatterAreDrawn()
        {
            var (plan, _) = Game();
            var bad = new List<string>();
            var laid = 0;
            foreach (var (name, w, h, keys) in Phones)
            {
                Assert.That(MapGeometry.Low(w, h, true), Is.True, name);
                foreach (var g in plan.Galaxies)
                {
                    var systems = plan.SystemsOf(g.Id);
                    var n = systems.Length;
                    // orders in no system, or in three of them: every third of the way round
                    var orders = new List<int[]> { new int[0] };
                    for (var shift = 0; shift < (n + 2) / 3; shift++) orders.Add(new[] { systems[shift], systems[(shift + n / 3) % n], systems[(shift + 2 * n / 3) % n] });
                    if (g.Id == "milky") orders.Add(new[] { plan.SystemIndex("sol"), plan.SystemIndex("fence"), plan.SystemIndex("sieve") });
                    foreach (var flagged in orders)
                        for (var here = -1; here < n; here++)
                            for (var picked = -1; picked < n; picked++)
                            {
                                Lay(plan, g, w, h, keys, here < 0 ? -1 : systems[here], picked < 0 ? -1 : systems[picked], flagged, bad,
                                    $"{name} {g.Id} here {(here < 0 ? "-" : plan.Systems[systems[here]].Id)} picked {(picked < 0 ? "-" : plan.Systems[systems[picked]].Id)} orders {flagged.Length}:{(flagged.Length > 0 ? plan.Systems[flagged[0]].Id : "")}");
                                laid++;
                            }
                }
            }
            Assert.That(laid, Is.GreaterThan(3000));
            TestContext.Progress.WriteLine($"names that must be drawn and found no place by their own star: {forced} in {laid} layouts");
            Assert.That(bad, Is.Empty, bad.Count + " wrong of " + laid + "\n" + string.Join("\n", bad.GetRange(0, System.Math.Min(40, bad.Count))));
        }

        [Test]
        public void HowManyNamesAPhoneDraws()
        {
            var (plan, _) = Game();
            var sol = plan.SystemIndex("sol");
            var orders = new[] { sol, plan.SystemIndex("fence"), plan.SystemIndex("sieve") };
            foreach (var (name, w, h, keys) in Phones)
                foreach (var g in plan.Galaxies)
                {
                    var bad = new List<string>();
                    var total = plan.SystemsOf(g.Id).Length;
                    var none = Lay(plan, g, w, h, keys, sol, -1, new int[0], bad, name);
                    var withOrders = Lay(plan, g, w, h, keys, sol, -1, g.Id == "milky" ? orders : new int[0], bad, name);
                    TestContext.Progress.WriteLine($"{name} {g.Id}: {none} of {total} names, {withOrders} with orders");
                    Assert.That(none, Is.GreaterThanOrEqualTo(h < 400 ? total / 3 : total * 2 / 3), name + " " + g.Id);
                }
        }

        [Test]
        public void ASmallWindowOfFourToThreeIsNotAPhoneStage()
        {
            Assert.That(MapGeometry.Low(736, 372, false), Is.True);
            Assert.That(MapGeometry.Low(576, 402, false), Is.False, "too narrow for a column of its own");
            Assert.That(MapGeometry.Low(1307, 693, false), Is.False);
        }
    }
}
