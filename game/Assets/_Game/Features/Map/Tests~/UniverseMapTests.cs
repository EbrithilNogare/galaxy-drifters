using System;
using GD.App.Sim.Tests;
using GD.Features.Map.Sim;
using NUnit.Framework;

namespace GD.Features.Map.Tests
{
    /// <summary>The Universe: one canvas of the four galaxies, each as large as it fits the stage, where the zoom out of a system lands and how far the canvas drags.</summary>
    public class UniverseMapTests
    {
        // the screen's content in GUI units (see MapGeometryTests) and the level keys' width
        static readonly (string name, float w, float h, bool big, float keys)[] Stages =
        {
            ("16:9 1920x1080", 1307, 693, false, 40), ("16:9 1280x720", 1216, 642, false, 40),
            ("4:3 1600x1200", 1079, 779, false, 40), ("4:3 1024x768", 960, 690, false, 40), ("GitHub's 640x480", 576, 402, false, 40),
            ("phone 2532x1170", 1202, 475, true, 56), ("phone 2340x1080", 1106, 430, true, 56), ("phone 844x390", 780, 280, true, 56), ("phone 667x375", 603, 265, true, 56),
        };

        static (MapPlan plan, MapTuning tune) Game()
        {
            var data = AppSimTests.RepoData();
            return (new MapPlan(data), MapTuning.Of(data));
        }

        static void Each(Action<MapPlan, UniverseMap, float, float, bool, float, string> check)
        {
            var (plan, tune) = Game();
            foreach (var (name, w, h, big, keys) in Stages) check(plan, new UniverseMap(plan, tune, w, h, big, keys), w - 2, h - 2, big, keys, name);
        }

        [Test]
        public void EveryGalaxyIsAsLargeAsItFitsTheStageBiggerOnAPhoneAndNoTwoSharePartOfTheCanvas() => Each((plan, map, ww, wh, big, keys, what) =>
        {
            var (_, tune) = Game();
            for (var g = 0; g < plan.Galaxies.Length; g++)
            {
                var id = plan.Galaxies[g].Id;
                var grow = MapGeometry.Low(ww + 2, wh + 2, big) ? tune.PhoneGrow : 1f;
                var fit = GalaxyFit.Of(plan, id, Box.Round(map.Room.MidX, map.Room.MidY, map.Room.W * grow, map.Room.H * grow));
                Assert.That((map.Picture(g).W, map.Picture(g).H), Is.EqualTo((fit.Used.W, fit.Used.H)), what + " " + id);
                var systems = plan.SystemsOf(id);
                var (ax, ay) = plan.Position(systems[0]);
                var first = fit.At(ax, ay);
                var cell = map.Cell(g);
                foreach (var s in systems)
                {
                    var (ux, uy) = plan.Position(s);
                    var own = fit.At(ux, uy);
                    var (x, y) = map.At(s);
                    Assert.That(x - map.At(systems[0]).x, Is.EqualTo(own.x - first.x).Within(.01f), what + " " + plan.Systems[s].Id);
                    Assert.That(y - map.At(systems[0]).y, Is.EqualTo(own.y - first.y).Within(.01f), what + " " + plan.Systems[s].Id);
                    Assert.That(x > cell.X && x < cell.Right && y > cell.Y && y < cell.Bottom, what + " " + plan.Systems[s].Id + " is in its galaxy's part");
                }
                for (var o = 0; o < g; o++) Assert.That(cell.Overlaps(map.Cell(o)), Is.False, what + ": " + id + " and " + plan.Galaxies[o].Id);
            }
        });

        [Test]
        public void TheZoomOutOfASystemLandsOnItsWholeGalaxyAndOnAPhoneNearTheSystem() => Each((plan, map, ww, wh, big, keys, what) =>
        {
            for (var s = 0; s < plan.Systems.Length; s++)
            {
                var g = plan.GalaxyIndex(plan.Systems[s].Galaxy);
                var (ox, oy) = map.Land(s, g);
                if (MapGeometry.Low(ww + 2, wh + 2, big))
                {
                    var (x, y) = map.At(s);
                    Assert.That(ox + x, Is.InRange(.15f * ww, .85f * ww), what + " " + plan.Systems[s].Id + ": the system is well inside the stage");
                    Assert.That(oy + y, Is.InRange(.1f * wh, .85f * wh), what + " " + plan.Systems[s].Id);
                }
                else Assert.That((ox, oy), Is.EqualTo(map.Frame(g)), what + " " + plan.Systems[s].Id);
                Assert.That(map.Limit(ox, oy), Is.EqualTo((ox, oy)), "the drag allows it");
                Assert.That((ox, oy), Is.EqualTo(((float)Math.Round(ox), (float)Math.Round(oy))), "whole units");
            }
        });

        [Test]
        public void TheDragStopsBeforeTheGalaxiesAreLost() => Each((plan, map, ww, wh, big, keys, what) =>
        {
            var (hiX, hiY) = map.Limit(1e6f, 1e6f);
            var (loX, loY) = map.Limit(-1e6f, -1e6f);
            Assert.That(ww / 2f - hiX, Is.EqualTo(0f).Within(.5f), what + ": the middle of the stage stops at the canvas's left edge");
            Assert.That(ww / 2f - loX, Is.EqualTo(map.W).Within(.5f), what + ": and at its right");
            Assert.That(wh / 2f - hiY, Is.EqualTo(0f).Within(.5f), what);
            Assert.That(wh / 2f - loY, Is.EqualTo(map.H).Within(.5f), what);
            const int steps = 60;
            // a phone's galaxies are bigger than its stage: between two of them the next star may be up to a fifth of a stage past the edge
            float past = MapGeometry.Low(ww + 2, wh + 2, big) ? .2f : 0f, px = past * ww, py = past * wh;
            for (var i = 0; i <= steps; i++)
                for (var j = 0; j <= steps; j++)
                {
                    var (ox, oy) = map.Limit(loX + (hiX - loX) * i / steps, loY + (hiY - loY) * j / steps);
                    var seen = false;
                    for (var s = 0; s < plan.Systems.Length && !seen; s++)
                    {
                        var (x, y) = map.At(s);
                        seen = ox + x >= -px && ox + x <= ww + px && oy + y >= -py && oy + y <= wh + py;
                    }
                    Assert.That(seen, $"{what}: no star on or near the stage at {ox}, {oy}");
                }
        });

        [Test]
        public void WithAPlateOpenTheWholeGalaxyIsOnTheStageAndOnAPhoneTheStarIsLeftOfThePlate() => Each((plan, map, ww, wh, big, keys, what) =>
        {
            for (var g = 0; g < plan.Galaxies.Length; g++)
            {
                var low = MapGeometry.Low(ww + 2, wh + 2, big);
                foreach (var s in plan.SystemsOf(plan.Galaxies[g].Id))
                {
                    var (ox, oy) = low ? map.Beside(s, g) : map.Frame(g);
                    var (x, y) = map.At(s);
                    Assert.That(ox + x, Is.InRange(0f, ww), what + " " + plan.Systems[s].Id);
                    Assert.That(oy + y, Is.InRange(0f, wh), what + " " + plan.Systems[s].Id);
                    Assert.That(map.Covered(s, ox), Is.False, what + " " + plan.Systems[s].Id);
                    if (low) Assert.That(ox + x, Is.LessThan(MapGeometry.PlateColumn(ww + 2, wh + 2, keys).X), what + " " + plan.Systems[s].Id);
                }
            }
        });

        [TestCase(.4f)] [TestCase(.75f)] [TestCase(1.6f)] [TestCase(2.5f)]
        public void AZoomMakesTheGalaxiesLargerRoundThePointUnderThePointerAndKeepsThemOnTheStage(float zoom)
        {
            var (plan, tune) = Game();
            foreach (var (name, w, h, big, keys) in Stages)
            {
                UniverseMap one = new UniverseMap(plan, tune, w, h, big, keys), map = new UniverseMap(plan, tune, w, h, big, keys, zoom);
                for (var g = 0; g < plan.Galaxies.Length; g++)
                {
                    Assert.That(map.Picture(g).W, Is.EqualTo(one.Picture(g).W * zoom).Within(.01f), name);
                    for (var o = 0; o < g; o++) Assert.That(map.Cell(g).Overlaps(map.Cell(o)), Is.False, name);
                    var said = map.Name(g, 100f, 14f);
                    Assert.That(said.Bottom, Is.LessThan(map.Picture(g).Y), name + ": the name stands over the picture");
                }
                // the wheel over a star in the middle of the stage: it stays under the pointer when the level is laid out again
                float mx = (w - 2) / 2f, my = (h - 2) / 2f;
                for (var s = 0; s < plan.Systems.Length; s++)
                {
                    var (x, y) = one.At(s);
                    var (ox, oy) = one.Limit(mx - x, my - y);
                    float px = ox + x, py = oy + y, sx = px - x * zoom, sy = py - y * zoom;   // stretched round the star
                    var (nx, ny) = map.After(one, sx, sy);
                    var (ax, ay) = map.At(s);
                    if (zoom > 1f && MathF.Abs(px - mx) < 1f && MathF.Abs(py - my) < 1f)
                    {
                        Assert.That(nx + ax, Is.EqualTo(px).Within(1f), name + " " + plan.Systems[s].Id);
                        Assert.That(ny + ay, Is.EqualTo(py).Within(1f), name + " " + plan.Systems[s].Id);
                    }
                    Assert.That(map.Limit(nx, ny), Is.EqualTo((nx, ny)), "the drag allows it");
                }
            }
        }

        [Test]
        public void FarOutAllFourGalaxiesAreInView() => Each((plan, one, ww, wh, big, keys, what) =>
        {
            var (_, tune) = Game();
            var map = new UniverseMap(plan, tune, ww + 2, wh + 2, big, keys, tune.ZoomFar / UniverseMap.Grown(tune, ww + 2, wh + 2, big));
            float x0 = float.MaxValue, x1 = float.MinValue, y0 = float.MaxValue, y1 = float.MinValue;
            for (var g = 0; g < plan.Galaxies.Length; g++)
            {
                var p = map.Picture(g);
                x0 = Math.Min(x0, p.X); x1 = Math.Max(x1, p.Right); y0 = Math.Min(y0, p.Y); y1 = Math.Max(y1, p.Bottom);
            }
            TestContext.Out.WriteLine($"{what}: {x1 - x0:0} x {y1 - y0:0} of {ww} x {wh}");
            Assert.That(x1 - x0, Is.LessThanOrEqualTo(ww), what); Assert.That(y1 - y0, Is.LessThanOrEqualTo(wh), what);
        });
    }
}
