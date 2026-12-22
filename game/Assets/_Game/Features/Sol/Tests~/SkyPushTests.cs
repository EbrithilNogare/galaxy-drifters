using System;
using System.Linq;
using GD.App.Sim.Tests;
using GD.Core.Sim;
using GD.Data;
using GD.Features.Sol.Sim;
using NUnit.Framework;

namespace GD.Features.Sol.Tests
{
    /// <summary>The sky pushed further down (data/layers.json planets push, <see cref="SkyPlace.Pushed"/>): the same picture at the start zoom, far less change when zooming, always behind the dust.</summary>
    public class SkyPushTests
    {
        const long Noon = 1_800_000_000L;

        static readonly DataSet Data = AppSimTests.RepoData();
        static float ZoomMax => CameraTuning.Of(Data).ZoomMax;
        static float Player => HeightTuning.Of(Data).Player;
        static SpaceLayer Layer(Backdrop b) => SpaceLayer.Find(Data, b.Layer);

        static float NanoZoom => CameraTuning.Of(Data).ZoomMinFor(Data.Get(Ships.Topic()).First(s => s.Id == "nano").Length, Player, CameraRig.Fov, CameraRig.Height, CameraRig.Back);

        static (SkyPlace before, SkyPlace after) Places(StarSystem system, Backdrop b)
        {
            var at = b.At;
            if (b.Orbits) at = Sky.Place(system, Sky.Days(Noon), CameraRig.Height)[b.Id];
            var before = new SkyPlace(at, b.Depth, b.Size, Layer(b).Parallax);
            return (before, before.Pushed(Layer(b).Push, Layer(b).Nearest, ZoomMax, Player));
        }

        /// <summary>Where the picture's middle shows (1080p pixels from the screen's middle) and how wide it is there, the camera looking at (x, z).</summary>
        static (float x, float y, float size) Seen(SkyPlace p, float zoom, float x, float z)
        {
            var eye = CameraRig.Eye(x, z, zoom, CameraRig.Lift(Player));
            var (px, pz) = p.Position(x, z);
            var at = CameraRig.Project(eye, px, -p.Depth, pz);
            var size = p.Size / 2f / (at.depth * (float)Math.Tan(CameraRig.Fov * Math.PI / 360.0));
            return (at.x * 540f, at.y * 540f, size * 1080f);
        }

        static float Moved((float x, float y, float size) a, (float x, float y, float size) b) =>
            (float)Math.Sqrt((a.x - b.x) * (a.x - b.x) + (a.y - b.y) * (a.y - b.y));

        [TestCase("sol", "sun")]
        [TestCase("sol", "earth")]
        [TestCase("narrows", "rime")]
        [TestCase("narrows", "cinder")]
        public void TheSkyLooksTheSameFullyOutAndHardlyChangesZoomingIn(string id, string body)
        {
            var system = StarSystem.Find(Data, id);
            var (before, after) = Places(system, system.Backdrop.First(b => b.Id == body));
            foreach (var (x, z) in new[] { (0f, 0f), (300f, -170f), (-650f, 420f) })   // standing and flying: the drift is the same too
            {
                var a = Seen(before, ZoomMax, x, z);
                var b = Seen(after, ZoomMax, x, z);
                Assert.That(b.x, Is.EqualTo(a.x).Within(0.5f), $"{body} x fully out at {x},{z}");
                Assert.That(b.y, Is.EqualTo(a.y).Within(0.5f), $"{body} y fully out at {x},{z}");
                Assert.That(b.size, Is.EqualTo(a.size).Within(0.5f), $"{body} size fully out");
            }
            var zoom = NanoZoom;
            var outB = Seen(before, ZoomMax, 0f, 0f);
            var inB = Seen(before, zoom, 0f, 0f);
            var outA = Seen(after, ZoomMax, 0f, 0f);
            var inA = Seen(after, zoom, 0f, 0f);
            TestContext.Progress.WriteLine($"sky {id} {body}: out ({outB.x:0},{outB.y:0}) {outB.size:0}px | in before ({inB.x:0},{inB.y:0}) {inB.size:0}px, moved {Moved(outB, inB):0}px, grew {inB.size / outB.size - 1:P0}" +
                $" | in after ({inA.x:0},{inA.y:0}) {inA.size:0}px, moved {Moved(outA, inA):0}px, grew {inA.size / outA.size - 1:P0}");
            Assert.That(Moved(outA, inA), Is.LessThan(Moved(outB, inB) * 0.34f), "moves about a third as much");
            Assert.That(inA.size - outA.size, Is.LessThan((inB.size - outB.size) * 0.34f), "grows about a third as much");
        }

        /// <summary>The black hole is not pushed: it stands still in the world on the Sim's crossing circle, as wide as it, at every zoom and wherever the ship is, and only the few specks between it and the play plane lie over it.</summary>
        [Test]
        public void TheHoleKeepsItsSizeAndPlaceAndLittleDustLiesOverIt()
        {
            var system = StarSystem.Find(Data, "drain");
            var b = system.Backdrop.Single(x => x.Model == "hole_black");
            var old = new SkyPlace(b.At, 6f, 30f, 1f);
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

        /// <summary>Every pushed sky picture of every system lies behind the deepest dust (a model is at most as deep as it is wide) and every picture in front of the far plane, from anywhere in its system.</summary>
        [Test]
        public void EveryPictureLiesBehindTheDustAndInsideTheFarPlane()
        {
            var dust = Data.Get(SpaceLayer.Topic()).Where(l => l.IsDust).Max(l => l.To);
            foreach (var system in Data.Get(StarSystem.Topic()))
            {
                var radius = Chart.Radius(Data, system);
                foreach (var b in system.Backdrop)
                {
                    var (_, after) = Places(system, b);
                    if (Layer(b).Push > 1f) Assert.That(after.Depth - after.Size / 2f, Is.GreaterThan(dust), $"{system.Id} {b.Id}: in front of the dust");
                    foreach (var (dx, dz) in new[] { (-1f, 0f), (1f, 0f), (0f, -1f), (0f, 1f) })
                    {
                        float x = system.Middle.X + dx * radius, z = system.Middle.Y + dz * radius;
                        var eye = CameraRig.Eye(x, z, ZoomMax, CameraRig.Lift(Player));
                        var (px, pz) = after.Position(x, z);
                        var at = CameraRig.Project(eye, px, -after.Depth, pz);
                        Assert.That(at.depth + after.Size / 2f, Is.LessThan(CameraRig.Far), $"{system.Id} {b.Id}: past the far plane");
                    }
                }
            }
        }
    }
}
