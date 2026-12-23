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
            ("phone 2532x1170", 1202, 475, true, 56), ("phone 2340x1080", 1106, 430, true, 56), ("phone 844x390", 780, 280, true, 56), ("phone 667x375", 603, 265, true, 56),
        };

        static (MapPlan plan, MapTuning tune) Game()
        {
            var data = AppSimTests.RepoData();
            return (new MapPlan(data), MapTuning.Of(data));
        }

        // a name is never wider than this in the game's font (the widest of the star names is under 6.4 a letter at size 1)
        static float Wide(string words, float size) => 6.5f * words.Length * size;

        const float K = 1.5f, Ts = 1.6f, Cap = 7f * Ts, TapMin = 56f;

        /// <summary>The words of a galaxy on a low stage as the screen lays them out, and what is wrong with them: nothing leaves the galaxy's part of the canvas, no word lies on another, and with a plate open the picked star, its name and its flag are on the stage beside the plate's column
        /// (the rest may be off it: a galaxy is bigger than a phone, and the canvas drags).</summary>
        static int Lay(MapPlan plan, MapTuning tune, Galaxy g, float w, float h, float keys, int here, int picked, ICollection<int> flagged, List<string> bad, string what)
        {
            var column = MapGeometry.PlateColumn(w, h, keys);
            var map = new UniverseMap(plan, tune, w, h, true, keys);
            var at = plan.GalaxyIndex(g.Id);
            var cell = map.Cell(at);
            var picture = map.Picture(at);
            var (ox, oy) = picked >= 0 ? map.Beside(picked, at) : map.Frame(at);
            float left = ox + cell.X, top = oy + cell.Y;   // the galaxy's part of the canvas on the stage
            var systems = plan.SystemsOf(g.Id);
            var stars = new MapLabels.Star[systems.Length];
            var pick = -1;
            for (var i = 0; i < systems.Length; i++)
            {
                var s = systems[i];
                var (x, y) = map.At(s);
                stars[i] = new MapLabels.Star { X = x - cell.X, Y = y - cell.Y, Name = Wide(plan.Systems[s].Name, Ts), Here = s == here ? Wide("You are here", Ts * .9f) : 0f, Tag = flagged.Contains(s) ? MapGeometry.FlagTag(true, true, TapMin, Ts, Wide("x2", Ts)).w : 0f };
                if (s == picked) pick = i;
            }
            var th = MapGeometry.FlagTag(true, true, TapMin, Ts, 0f).h;
            var name0 = map.Name(at, Wide(g.Name, 2.4f), 7f * 2.4f);
            var fixedWords = new List<Box> { new Box(name0.X - cell.X, name0.Y - cell.Y, name0.W, name0.H) };
            var stage = new Box(0, 0, cell.W, cell.H);
            var laid = MapLabels.Place(stars, pick, K, Cap, th, fixedWords, stage, picture.MidX - cell.X, picture.MidY - cell.Y);

            var words = new List<(string, Box)>();
            for (var i = 0; i < fixedWords.Count; i++) words.Add(("the title", fixedWords[i]));
            var names = 0;
            for (var i = 0; i < systems.Length; i++)
            {
                var id = plan.Systems[systems[i]].Id;
                var ring = MapGeometry.RingBox(left + stars[i].X, top + stars[i].Y, K);
                if (i == pick && ring.Right > column.X) bad.Add($"{what}: the star {id} lies under the plate");
                if (i == pick && (ring.X < -.5f || ring.Y < -.5f || ring.Bottom > h + .5f)) bad.Add($"{what}: the star {id} is off the stage");
                if (stars[i].X < 0f || stars[i].X > cell.W || stars[i].Y < 0f || stars[i].Y > cell.H) bad.Add($"{what}: the star {id} leaves its galaxy's part");
                var must = i == pick || stars[i].Here > 0f;
                if (laid.Words[i] is Box name)
                {
                    names++;
                    words.Add(("the name of " + id, name));
                    if (!MapLabels.Own(stars, i, name)) { if (must) forced++; else bad.Add($"{what}: the name of {id} stands nearer to another star"); }
                    if (name.X < -.5f || name.Right > cell.W + .5f || name.Y < -.5f || name.Bottom > cell.H + .5f) bad.Add($"{what}: the name of {id} leaves its galaxy's part");
                    if (i == pick && (left + name.X < -.5f || left + name.Right > column.X + .5f || top + name.Y < -.5f || top + name.Bottom > h + .5f)) bad.Add($"{what}: the name of {id} is off the stage or under the plate");
                }
                else if (must) bad.Add($"{what}: the name of {id} is not drawn");
                if (stars[i].Tag > 0f)
                {
                    if (!(laid.Tags[i] is Box tag)) { bad.Add($"{what}: {id} has no flag"); continue; }
                    words.Add(("the flag of " + id, tag));
                    if (tag.X < -.5f || tag.Y < -.5f || tag.Right > cell.W + .5f || tag.Bottom > cell.H + .5f) bad.Add($"{what}: the flag of {id} leaves its galaxy's part");
                    if (i == pick && (left + tag.X < -.5f || top + tag.Y < -.5f || left + tag.Right > w || top + tag.Bottom > h + .5f)) bad.Add($"{what}: the flag of {id} is off the stage");
                    for (var o = 0; o < systems.Length; o++)
                        if (o != i && tag.Overlaps(MapGeometry.RingBox(stars[o].X, stars[o].Y, K))) bad.Add($"{what}: the flag of {id} covers the star {plan.Systems[systems[o]].Id}");
                }
            }
            if (pick >= 0)
            {
                var star = stars[pick];
                var (_, r) = MapGeometry.HexAround(star.X, star.Y, K, laid.Words[pick] ?? default);
                if (left + star.X + r * .866f > column.X + 1f) bad.Add($"{what}: the picked hexagon reaches under the plate by {left + star.X + r * .866f - column.X:0}");
            }
            for (var i = 0; i < words.Count; i++)
                for (var j = i + 1; j < words.Count; j++)
                    if (words[i].Item2.Overlaps(words[j].Item2)) bad.Add($"{what}: {words[i].Item1} lies on {words[j].Item1}");
            return names;
        }

        static int forced;

        static readonly (string name, float w, float h, float keys)[] Phones = { ("2532x1170", 1202, 475, 56), ("2340x1080", 1106, 430, 56), ("844x390", 780, 280, 56), ("667x375", 603, 265, 56) };

        [Test]
        public void OnAPhoneNoTwoWordsLieOnEachOtherAndTheNamesThatMatterAreDrawn()
        {
            var (plan, tune) = Game();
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
                                Lay(plan, tune, g, w, h, keys, here < 0 ? -1 : systems[here], picked < 0 ? -1 : systems[picked], flagged, bad,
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
            var (plan, tune) = Game();
            var sol = plan.SystemIndex("sol");
            var orders = new[] { sol, plan.SystemIndex("fence"), plan.SystemIndex("sieve") };
            foreach (var (name, w, h, keys) in Phones)
                foreach (var g in plan.Galaxies)
                {
                    var bad = new List<string>();
                    var total = plan.SystemsOf(g.Id).Length;
                    var none = Lay(plan, tune, g, w, h, keys, sol, -1, new int[0], bad, name);
                    var withOrders = Lay(plan, tune, g, w, h, keys, sol, -1, g.Id == "milky" ? orders : new int[0], bad, name);
                    TestContext.Progress.WriteLine($"{name} {g.Id}: {none} of {total} names, {withOrders} with orders");
                    Assert.That(none, Is.GreaterThanOrEqualTo(total - 1), name + " " + g.Id);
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
