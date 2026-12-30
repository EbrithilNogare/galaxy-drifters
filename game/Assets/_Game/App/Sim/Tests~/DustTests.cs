using System;
using System.Collections.Generic;
using System.Linq;
using GD.Core.Sim;
using GD.Data;
using NUnit.Framework;

namespace GD.App.Sim.Tests
{
    /// <summary>The dust of data/layers.json (<see cref="DustField"/>): depths spread continuously through the range, the look follows the depth, the same every time,
    /// everything the camera sees is in the mesh, and what it costs a frame stays under the budget.</summary>
    public class DustTests
    {
        const float Wide = 16f / 9f, Wider = 21f / 9f;
        static DataSet Data => AppSimTests.RepoData();

        static DustField Field(DataSet data, string kind)
        {
            var layer = SpaceLayer.Find(data, kind);
            return new DustField(layer, CameraTuning.Of(data).ZoomMax, -HeightTuning.Of(data).Dust, DustField.SeedOf(layer.Id));
        }

        static float NanoZoom(DataSet data)
        {
            var nano = data.Get(Ships.Topic()).First(s => s.Id == "nano");
            return CameraTuning.Of(data).ZoomMinFor(nano.Length, HeightTuning.Of(data).Player, CameraRig.Fov, CameraRig.Height, CameraRig.Back);
        }

        /// <summary>The pieces in the mesh and the ones on the screen, the camera at <paramref name="zoom"/> over (x, z).</summary>
        static (List<DustPiece> mesh, List<DustPiece> seen) Frame(DustField field, float zoom, float aspect, float x, float z, float lift)
        {
            var eye = CameraRig.Eye(x, z, zoom, lift);
            var pieces = new List<DustPiece>();
            for (int s = 0; s < DustField.Slabs; s++)
            {
                var span = field.Seen(s, eye, aspect);
                for (int cz = span.Z0; cz < span.Z1; cz++)
                    for (int cx = span.X0; cx < span.X1; cx++) field.Fill(s, cx, cz, pieces);
            }
            var seen = pieces.Where(p =>
            {
                var at = CameraRig.Project(eye, p.X, -p.Depth, p.Z);
                return Math.Abs(at.x) <= aspect && Math.Abs(at.y) <= 1f;
            }).ToList();
            return (pieces, seen);
        }

        [TestCase("grit")]
        [TestCase("debris")]
        public void TheDepthsAreContinuousThroughTheRangeAndThinAwayWithDepth(string kind)
        {
            var data = Data;
            var field = Field(data, kind);
            var layer = SpaceLayer.Find(data, kind);
            var zoom = CameraTuning.Of(data).ZoomMax;
            var eye = CameraRig.Height * zoom;
            var lift = CameraRig.Lift(HeightTuning.Of(data).Player);
            var seen = new List<DustPiece>();
            for (int i = 0; i < 40; i++) seen.AddRange(Frame(field, zoom, Wide, i * 1000f, i * 700f, lift).seen);
            Assert.That(seen.Count / 40f, Is.EqualTo(layer.PerScreen).Within(layer.PerScreen * 0.08f), "about the data's count on a screen at the start zoom");
            Assert.That(seen.Min(p => p.Depth), Is.InRange(field.From, field.From + 3f));
            Assert.That(seen.Max(p => p.Depth), Is.InRange(field.To - 8f, field.To));

            // by drift speed (eye / (eye + depth)), twelve equal steps: none empty, none a jump from its neighbour, so there are no sheets
            float slow = eye / (eye + field.To), fast = eye / (eye + field.From);
            var steps = new int[12];
            foreach (var p in seen) steps[Math.Min(11, (int)((eye / (eye + p.Depth) - slow) / (fast - slow) * 12))]++;
            for (int i = 1; i < 12; i++)
                Assert.That(steps[i], Is.InRange(steps[i - 1] * 0.75f, steps[i - 1] * 1.3f), "drift steps " + string.Join(" ", steps));
        }

        [TestCase("grit")]
        [TestCase("debris")]
        public void SizeAndLightFollowTheDepthAloneAndAChunkComesBackTheSame(string kind)
        {
            var data = Data;
            var field = Field(data, kind);
            var layer = SpaceLayer.Find(data, kind);
            var near = new List<DustPiece>();
            var far = new List<DustPiece>();
            for (int i = 0; i < 60; i++) { field.Fill(0, i, 0, near); field.Fill(DustField.Slabs - 1, i, 0, far); }
            float Size(List<DustPiece> l) => l.Average(p => p.Size / (CameraRig.Height * 1.8f + p.Depth));   // on the screen
            float Light(List<DustPiece> l) => l.Average(p => p.R + p.G + p.B);
            Assert.That(Size(far), Is.LessThan(Size(near) * 0.75f), "far pieces are smaller on the screen");
            Assert.That(Light(far), Is.LessThan(Light(near) * 0.85f), "and dimmer");
            Assert.That(near.All(p => p.Depth >= field.From && p.Depth <= field.SlabTo(0)));
            Assert.That(far.All(p => p.Depth >= field.SlabFrom(DustField.Slabs - 1) && p.Depth <= field.To));
            foreach (var p in near.Concat(far))
            {
                var t = (p.Depth - field.From) / (field.To - field.From);
                Assert.That(p.Size / (layer.SizeNear + (layer.SizeFar - layer.SizeNear) * t), Is.InRange(0.69f, 1.31f));
            }
            var again = new List<DustPiece>();
            for (int i = 0; i < 60; i++) Field(data, kind).Fill(0, i, 0, again);
            Assert.That(again.Select(p => (p.X, p.Depth, p.Z, p.Size)), Is.EqualTo(near.Select(p => (p.X, p.Depth, p.Z, p.Size))));
        }

        [TestCase(Wide)]
        [TestCase(Wider)]
        public void EverythingOnTheScreenIsInTheMeshAtEveryZoom(float aspect)
        {
            var data = Data;
            var field = Field(data, "grit");
            var lift = CameraRig.Lift(HeightTuning.Of(data).Player);
            foreach (var zoom in new[] { NanoZoom(data), 0.6f, 1f, 1.8f })
                for (int i = 0; i < 12; i++)
                {
                    var eye = CameraRig.Eye(i * 37.7f, i * -23.3f, zoom, lift);
                    for (int s = 0; s < DustField.Slabs; s++)
                    {
                        var span = field.Seen(s, eye, aspect);
                        var chunk = field.Chunk(s);
                        foreach (var depth in new[] { field.SlabFrom(s), field.SlabTo(s) })
                            for (int k = 0; k < 4; k++)
                            {
                                var (x, z) = CameraRig.Hit(eye, aspect, k % 2 * 2 - 1, k / 2 * 2 - 1, depth);
                                Assert.That(x, Is.InRange(span.X0 * chunk + field.Widest, span.X1 * chunk - field.Widest), $"zoom {zoom} slab {s}");
                                Assert.That(z, Is.InRange(span.Z0 * chunk + field.Widest, span.Z1 * chunk - field.Widest), $"zoom {zoom} slab {s}");
                            }
                    }
                }
        }

        /// <summary>Averaged over many places: the vertices of all the dust meshes at the closest zoom, at 1 and fully out stay within what the dust may cost there.</summary>
        [TestCase(Wide, 3000, 6200, 10500)]
        [TestCase(Wider, 3600, 7600, 13200)]
        public void AFrameCostsNoMoreThanTheBudget(float aspect, int closest, int one, int fullyOut)
        {
            var data = Data;
            var lift = CameraRig.Lift(HeightTuning.Of(data).Player);
            foreach (var (zoom, budget) in new[] { (NanoZoom(data), closest), (1f, one), (CameraTuning.Of(data).ZoomMax, fullyOut) })
            {
                var vertices = 0f;
                var line = "";
                foreach (var kind in new[] { "grit", "debris" })
                {
                    var field = Field(data, kind);
                    float mesh = 0f, seen = 0f;
                    const int places = 64;
                    for (int i = 0; i < places; i++)
                    {
                        var (m, s) = Frame(field, zoom, aspect, i % 8 * 13.1f + i * 500f, i / 8 * 11.3f - i * 300f, lift);
                        mesh += m.Count; seen += s.Count;
                        foreach (var p in m) vertices += DustField.Vertices(p, kind == "debris") / (float)places;
                    }
                    line += $" {kind}: {seen / places:0} on screen, {mesh / places:0} in the mesh;";
                }
                TestContext.Progress.WriteLine($"dust zoom {zoom:0.00} aspect {aspect:0.00}:{line} {vertices:0} vertices");
                Assert.That(vertices, Is.LessThan(budget), $"zoom {zoom}");
            }
        }

        /// <summary>Flying 3000 cells fully out: how often a mesh is written again stays near one a two cells, no rebuild is big, and all of them together stay within the budget.</summary>
        [Test]
        public void RebuildingWhileFlyingStaysSmall()
        {
            var data = Data;
            var zoom = CameraTuning.Of(data).ZoomMax;
            var lift = CameraRig.Lift(HeightTuning.Of(data).Player);
            float total = 0f, biggest = 0f;
            var rebuilds = 0;
            foreach (var kind in new[] { "grit", "debris" })
            {
                var field = Field(data, kind);
                var rock = kind == "debris";
                var cuts = DustField.Meshes(rock);
                var chunkCost = new float[DustField.Slabs];   // the mean vertices of one chunk of each slab
                for (int s = 0; s < DustField.Slabs; s++)
                {
                    var some = new List<DustPiece>();
                    for (int i = 0; i < 400; i++) field.Fill(s, i, 5, some);
                    foreach (var p in some) chunkCost[s] += DustField.Vertices(p, rock) / 400f;
                }
                for (int m = 0; m + 1 < cuts.Length; m++)
                {
                    var drawn = new DustField.Span[DustField.Slabs];
                    for (float way = 0f; way < 3000f; way += 0.5f)
                    {
                        var eye = CameraRig.Eye(way * 0.8f, way * 0.6f, zoom, lift);
                        var changed = false;
                        var cost = 0f;
                        for (int s = cuts[m]; s < cuts[m + 1]; s++)
                        {
                            var seen = field.Seen(s, eye, Wide);
                            changed |= !seen.Equals(drawn[s]);
                            drawn[s] = seen;
                            cost += seen.Count * chunkCost[s];
                        }
                        if (!changed) continue;
                        rebuilds++; total += cost; biggest = Math.Max(biggest, cost);
                    }
                }
            }
            TestContext.Progress.WriteLine($"dust flying 3000 cells: {rebuilds} rebuilds, {total / 1000f:0}k vertices written, the biggest {biggest:0}");
            Assert.That(rebuilds, Is.LessThan(1700));
            Assert.That(total, Is.LessThan(3_700_000f));
            Assert.That(biggest, Is.LessThan(4300f));
        }

        [Test]
        public void MoreDustKeepsEveryPieceWhereItIsAndNoneIsNone()
        {
            var field = Field(Data, "grit");
            List<DustPiece> At(float share) { var into = new List<DustPiece>(); field.Share = share; for (var x = 0; x < 6; x++) for (var z = 0; z < 6; z++) field.Fill(2, x, z, into); return into; }
            var normal = At(1f); var more = At(2f);
            Assert.That(more.Count, Is.InRange(normal.Count * 1.7f, normal.Count * 2.3f));
            foreach (var p in normal) Assert.That(more.Any(q => q.X == p.X && q.Z == p.Z && q.Depth == p.Depth), "a piece moved");
            Assert.That(At(0f), Is.Empty);
        }
    }
}
