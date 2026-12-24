using System;
using System.Linq;
using GD.App.Sim.Tests;
using GD.Core.Sim;
using GD.Data;
using GD.Features.Sol.Sim;
using NUnit.Framework;

namespace GD.Features.Sol.Tests
{
    /// <summary>The sky pushed far away (data/layers.json planets push, <see cref="SkyPlace.Pushed"/>): the same picture at the start zoom, as still as the stars when zooming and flying, drawn behind the dust and inside the far plane.</summary>
    public class SkyPushTests
    {
        const long Noon = 1_800_000_000L;

        static readonly DataSet Data = AppSimTests.RepoData();
        static float ZoomMax => CameraTuning.Of(Data).ZoomMax;
        static float Player => HeightTuning.Of(Data).Player;
        static SpaceLayer Layer(Backdrop b) => SpaceLayer.Find(Data, b.Layer);

        static float NanoZoom => CameraTuning.Of(Data).ZoomMinFor(Data.Get(Ships.Topic()).First(s => s.Id == "nano").Length, Player, CameraRig.Fov, CameraRig.Height, CameraRig.Back);

        /// <summary>The picture as data/systems.json gives it, and as the layer pushes it.</summary>
        static (SkyPlace given, SkyPlace pushed) Places(StarSystem system, Backdrop b)
        {
            var at = b.At;
            if (b.Orbits) at = Sky.Place(system, Sky.Days(Noon), CameraRig.Height)[b.Id];
            var given = new SkyPlace(at, b.Depth, b.Size, Layer(b).Parallax);
            return (given, given.Pushed(Layer(b).Push, ZoomMax, Player));
        }

        static float Squeeze(StarSystem system, Backdrop b) => SkyPlace.Squeeze(system.Backdrop.Where(o => o.Layer == b.Layer).Select(o => Places(system, o).pushed), Layer(b).Nearest);

        /// <summary>Where the picture's middle shows (1080p pixels from the screen's middle) and how wide it is there, the camera looking at (x, z).</summary>
        static (float x, float y, float size) Seen(SkyPlace p, float zoom, float x, float z, float squeeze = 1f)
        {
            var eye = CameraRig.Eye(x, z, zoom, CameraRig.Lift(Player));
            var (px, py, pz) = p.Drawn(x, z, eye, squeeze);
            var at = CameraRig.Project(eye, px, py, pz);
            var size = p.Size * squeeze / 2f / (at.depth * (float)Math.Tan(CameraRig.Fov * Math.PI / 360.0));
            return (at.x * 540f, at.y * 540f, size * 1080f);
        }

        static float Moved((float x, float y, float size) a, (float x, float y, float size) b) =>
            (float)Math.Sqrt((a.x - b.x) * (a.x - b.x) + (a.y - b.y) * (a.y - b.y));

        [TestCase("sol", "sun")]
        [TestCase("sol", "earth")]
        [TestCase("narrows", "rime")]
        [TestCase("narrows", "cinder")]
        [TestCase("fence", "stile")]
        public void TheSkyLooksAsGivenFullyOutAndStaysAsStillAsTheStars(string id, string body)
        {
            var system = StarSystem.Find(Data, id);
            var b = system.Backdrop.First(o => o.Id == body);
            var (given, pushed) = Places(system, b);
            var squeeze = Squeeze(system, b);
            var a = Seen(given, ZoomMax, 0f, 0f);
            var home = Seen(pushed, ZoomMax, 0f, 0f, squeeze);
            Assert.That(Moved(a, home), Is.LessThan(0.5f), $"{body}'s place fully out");
            Assert.That(home.size, Is.EqualTo(a.size).Within(0.5f), $"{body}'s size fully out");

            var near = Seen(pushed, NanoZoom, 0f, 0f, squeeze);
            var far = Seen(pushed, ZoomMax, -160f, 120f, squeeze);   // 200 cells away
            TestContext.Progress.WriteLine($"sky {id} {body}: out ({home.x:0},{home.y:0}) {home.size:0}px | zoomed in moved {Moved(home, near):0.0}px, grew {near.size / home.size - 1:P1} | 200 cells on moved {Moved(home, far):0.0}px, grew {far.size / home.size - 1:P1}");
            Assert.That(Moved(home, near), Is.LessThan(8f), "zooming in hardly moves it");
            Assert.That(near.size / home.size, Is.EqualTo(1f).Within(0.01f), "zooming in hardly makes it bigger");
            Assert.That(Moved(home, far), Is.LessThan(12f), "flying hardly moves it");
            Assert.That(far.size / home.size, Is.EqualTo(1f).Within(0.01f), "nor makes it bigger");
        }

        /// <summary>Shrunk toward the eye (<see cref="SkyPlace.Squeeze"/>) every picture of every system shows where and as big as it would at its real distance, at every zoom and place.</summary>
        [Test]
        public void DrawnNearItLooksAsFarAsItIs()
        {
            foreach (var system in Data.Get(StarSystem.Topic()))
                foreach (var b in system.Backdrop)
                {
                    var pushed = Places(system, b).pushed;
                    var squeeze = Squeeze(system, b);
                    Assert.That(squeeze, Layer(b).Push > 1f ? Is.LessThan(0.1f) : Is.EqualTo(1f), $"{system.Id} {b.Id}");
                    foreach (var zoom in new[] { ZoomMax, NanoZoom })
                        foreach (var (x, z) in new[] { (0f, 0f), (300f, -170f), (-650f, 420f) })
                        {
                            var real = Seen(pushed, zoom, x, z);
                            var drawn = Seen(pushed, zoom, x, z, squeeze);
                            if (Math.Abs(real.x) > 2000f || Math.Abs(real.y) > 2000f) continue;   // off the screen
                            Assert.That(Moved(real, drawn), Is.LessThan(0.1f), $"{system.Id} {b.Id} at zoom {zoom}, {x},{z}");
                            Assert.That(drawn.size, Is.EqualTo(real.size).Within(0.05f), $"{system.Id} {b.Id}");
                        }
                }
        }

        /// <summary>The black hole is not pushed: it stands still in the world on the Sim's crossing circle, as wide as it, at every zoom and wherever the ship is, and only the few specks between it and the play plane lie over it.</summary>
        [Test]
        public void TheHoleKeepsItsSizeAndPlaceAndLittleDustLiesOverIt()
        {
            var system = StarSystem.Find(Data, "drain");
            var b = system.Backdrop.Single(x => x.Model == "hole_black");
            var old = new SkyPlace(b.At, 6f, 105f, 1f);
            var (_, hole) = Places(system, b);
            Assert.That(hole.Position(100f, -40f), Is.EqualTo((b.At.X, b.At.Y)), "a ship that flies away leaves it behind");
            foreach (var zoom in new[] { ZoomMax, 1f, 0.6f, NanoZoom })
                foreach (var (x, z) in new[] { (0f, 0f), (31f, 9f), (-300f, 200f) })
                {
                    var a = Seen(old, zoom, x, z);
                    var now = Seen(hole, zoom, x, z);
                    Assert.That((now.x, now.y, now.size), Is.EqualTo((a.x, a.y, a.size)), $"at zoom {zoom}, {x},{z}");
                }

            var fields = Data.Get(SpaceLayer.Topic()).Where(l => l.IsDust)
                .Select(l => new DustField(l, ZoomMax, -HeightTuning.Of(Data).Dust, DustField.SeedOf(l.Id))).ToList();
            foreach (var zoom in new[] { ZoomMax, 0.6f, NanoZoom })
            {
                var most = new int[fields.Count];
                var sum = new int[fields.Count];
                for (int i = -6; i <= 6; i++)
                    for (int j = -6; j <= 6; j++)   // the ship anywhere within 30 cells of the middle
                        for (int f = 0; f < fields.Count; f++)
                        {
                            var n = Over(fields[f], hole, zoom, i * 5f, j * 5f);
                            most[f] = Math.Max(most[f], n);
                            sum[f] += n;
                        }
                var kinds = Data.Get(SpaceLayer.Topic()).Where(l => l.IsDust).Select((l, f) => $"{l.Id} at most {most[f]}, on average {sum[f] / 169f:0.0}");
                TestContext.Progress.WriteLine($"dust over the hole at zoom {zoom:0.00}: {string.Join("; ", kinds)}");
                Assert.That(most.Sum(), Is.LessThan(16), "the hole stays dark");
            }
        }

        /// <summary>The pieces on a 16:9 screen nearer than the hole's picture along the camera's ray: the ray meets the disc (15 cells out, tilted 18° toward the camera, as art/space.py builds it) behind them.</summary>
        static int Over(DustField field, SkyPlace hole, float zoom, float x, float z)
        {
            var eye = CameraRig.Eye(x, z, zoom, CameraRig.Lift(Player));
            var (hx, hz) = hole.Position(x, z);
            var tilt = (float)Math.Tan(18.0 * Math.PI / 180.0);
            var pieces = new System.Collections.Generic.List<DustPiece>();
            for (int s = 0; s < DustField.Slabs && field.SlabFrom(s) < hole.Depth + hole.Size; s++)
            {
                var span = field.Seen(s, eye, 16f / 9f);
                for (int cz = span.Z0; cz < span.Z1; cz++)
                    for (int cx = span.X0; cx < span.X1; cx++) field.Fill(s, cx, cz, pieces);
            }
            return pieces.Count(p =>
            {
                var at = CameraRig.Project(eye, p.X, -p.Depth, p.Z);
                if (Math.Abs(at.x) > 16f / 9f || Math.Abs(at.y) > 1f) return false;
                // the ray eye → piece, met with the disc's plane y = -depth + (z - hz) · tilt
                float dx = p.X - eye.x, dy = -p.Depth - eye.y, dz = p.Z - eye.z;
                var along = (-hole.Depth + (eye.z - hz) * tilt - eye.y) / (dy - dz * tilt);
                if (along <= 1f) return false;   // the disc is in front of the piece
                float px = eye.x + dx * along - hx, pz = eye.z + dz * along - hz;
                return px * px + pz * pz <= hole.Size * hole.Size / 4f;
            });
        }

        /// <summary>Every pushed sky picture of every system is drawn below the deepest dust (a model is at most as deep as it is wide) and every picture in front of the far plane, from anywhere in its system, at every zoom.</summary>
        [Test]
        public void EveryPictureIsDrawnBehindTheDustAndInsideTheFarPlane()
        {
            var dust = Data.Get(SpaceLayer.Topic()).Where(l => l.IsDust).Max(l => l.To);
            var furthest = 0f;
            foreach (var system in Data.Get(StarSystem.Topic()))
            {
                var radius = Chart.Radius(Data, system);
                foreach (var b in system.Backdrop)
                {
                    var pushed = Places(system, b).pushed;
                    var squeeze = Squeeze(system, b);
                    foreach (var zoom in new[] { ZoomMax, NanoZoom })
                        foreach (var (dx, dz) in new[] { (0f, 0f), (-1f, 0f), (1f, 0f), (0f, -1f), (0f, 1f) })
                        {
                            float x = system.Middle.X + dx * radius, z = system.Middle.Y + dz * radius;
                            var eye = CameraRig.Eye(x, z, zoom, CameraRig.Lift(Player));
                            var (px, py, pz) = pushed.Drawn(x, z, eye, squeeze);
                            if (Layer(b).Push > 1f) Assert.That(-py - pushed.Size * squeeze / 2f, Is.GreaterThan(dust), $"{system.Id} {b.Id}: in front of the dust");
                            furthest = Math.Max(furthest, CameraRig.Project(eye, px, py, pz).depth + pushed.Size * squeeze / 2f);
                        }
                }
            }
            TestContext.Progress.WriteLine($"the furthest sky picture is drawn {furthest:0} cells from the camera");
            Assert.That(furthest, Is.LessThan(CameraRig.Far), "past the far plane");
        }
    }
}
