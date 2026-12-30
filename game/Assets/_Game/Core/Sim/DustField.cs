using System;
using System.Collections.Generic;

namespace GD.Core.Sim
{
    /// <summary>One piece of dust: its place in Unity's world (y = -<see cref="Depth"/>), how wide it is in cells, its colour (brightness in it), and three numbers in 0..1 that turn a rock and one that picks its shape.</summary>
    public struct DustPiece
    {
        public float X, Depth, Z, Size, R, G, B, TurnX, TurnY, TurnZ, Shape;
    }

    /// <summary>The pieces of one dust kind (a data/layers.json entry of kind grit or debris) standing still in the world below the play plane, each at its own depth between
    /// <c>from</c> and <c>to</c>; everything about a piece (size, colour, light, and so how it drifts on the screen) follows from that depth alone, so no sheets can be seen.
    /// The volume holds fewer pieces the deeper (1 / distance^falloff, the distance from the start-zoom camera), so falloff 4 spreads the drift speeds evenly.
    /// The world is cut into square chunks whose content follows from their place and the seed alone. The camera sees a wider area the deeper it looks, so the depth range is
    /// cut into <see cref="Slabs"/> slabs with their own chunk size; the slabs share one continuous distribution and do not show. Engine-free: Core.View's Dust only draws.</summary>
    public sealed class DustField
    {
        public const int Slabs = 4;
        /// <summary>How many chunks of a slab lie across the screen at the start zoom.</summary>
        public const int ChunksAcross = 8;
        /// <summary>A rock deeper than this is a few pixels wide: it is drawn with 8 faces instead of 20.</summary>
        public const float SimpleFrom = 80f;
        const float Wide = 16f / 9f;

        /// <summary>Where each mesh of a kind begins among the slabs, and where the last ends: the specks are one mesh, the rocks three, so a rebuild stays small (four draw calls in all).</summary>
        public static int[] Meshes(bool rock) => rock ? new[] { 0, 1, 2, Slabs } : new[] { 0, Slabs };

        /// <summary>The vertices a piece costs in its mesh: a speck's square, or a rock's flat faces.</summary>
        public static int Vertices(in DustPiece piece, bool rock) => !rock ? 4 : piece.Depth > SimpleFrom ? 8 * 3 : 20 * 3;

        /// <summary>The chunks of one slab: <see cref="X0"/> up to <see cref="X1"/> (not included), and the same in z.</summary>
        public struct Span : IEquatable<Span>
        {
            public int X0, Z0, X1, Z1;
            public int Count => (X1 - X0) * (Z1 - Z0);
            public bool Equals(Span o) => X0 == o.X0 && Z0 == o.Z0 && X1 == o.X1 && Z1 == o.Z1;
        }

        struct Slab
        {
            public float From, To, Chunk, Density, A, B;   // A, B: distance^(1-falloff) at its two ends
        }

        readonly SpaceLayer kind;
        readonly Slab[] slabs = new Slab[Slabs];
        readonly int seed;
        readonly float eye, fromR, fromG, fromB, toR, toG, toB;

        public float From { get; }
        public float To { get; }
        /// <summary>The widest piece (cells).</summary>
        public float Widest { get; }

        /// <param name="zoom">The start zoom (camera.zoomMax): the data's density is counted on a Full HD screen there.</param>
        /// <param name="ceiling">No piece is nearer the play plane than this many cells (data/heights.json dust).</param>
        public DustField(SpaceLayer kind, float zoom, float ceiling, int seed)
        {
            this.kind = kind;
            this.seed = seed;
            eye = CameraRig.Height * zoom;
            From = Math.Max(ceiling, kind.From);
            To = Math.Max(From + 1f, kind.To);
            Widest = Math.Max(kind.SizeNear, kind.SizeFar) * 1.3f;
            Colour(kind.ColorNear, kind.LightNear, out fromR, out fromG, out fromB);
            Colour(kind.ColorFar, kind.LightFar, out toR, out toG, out toB);

            // screen count = volume density × the screen's area at that depth (which grows with the distance squared): N = C·F0/eye² · ∫ w^(2 - falloff) dw
            double k = kind.Falloff, near = eye + From, far = eye + To;
            var p = 3.0 - k;
            var integral = Math.Abs(p) < 1e-4 ? Math.Log(far / near) : (Math.Pow(far, p) - Math.Pow(near, p)) / p;
            var c = kind.PerScreen * (double)eye * eye / (CameraRig.Footprint(0f, zoom, Wide) * integral);
            var step = Math.Pow(far / near, 1.0 / Slabs);
            var w = near;
            for (int i = 0; i < Slabs; i++)
            {
                var next = i == Slabs - 1 ? far : w * step;
                var a = Math.Pow(w, 1 - k);
                var b = Math.Pow(next, 1 - k);
                var middle = (float)((w + next) / 2 - eye);
                var across = Math.Sqrt(CameraRig.Footprint(middle, zoom, Wide) * Wide);   // about the screen's width there
                slabs[i] = new Slab
                {
                    From = (float)(w - eye), To = (float)(next - eye), Chunk = (float)Math.Round(across / ChunksAcross),
                    Density = (float)(c * (a - b) / (k - 1)), A = (float)a, B = (float)b,
                };
                w = next;
            }
        }

        public float SlabFrom(int slab) => slabs[slab].From;
        public float SlabTo(int slab) => slabs[slab].To;
        public float Chunk(int slab) => slabs[slab].Chunk;
        /// <summary>Pieces per square cell of the slab (all its depth together).</summary>
        public float Density(int slab) => slabs[slab].Density;

        /// <summary>The chunks of a slab a camera at <paramref name="at"/> (Unity's x, y, z) with that screen aspect can see.</summary>
        public Span Seen(int slab, (float x, float y, float z) at, float aspect)
        {
            var s = slabs[slab];
            float minX = float.MaxValue, minZ = float.MaxValue, maxX = -float.MaxValue, maxZ = -float.MaxValue;
            for (int k = 0; k < 8; k++)   // the four corner rays at the slab's top and bottom
            {
                var (x, z) = CameraRig.Hit(at, aspect, (k & 1) == 0 ? -1 : 1, (k & 2) == 0 ? -1 : 1, (k & 4) == 0 ? s.From : s.To);
                minX = Math.Min(minX, x); maxX = Math.Max(maxX, x); minZ = Math.Min(minZ, z); maxZ = Math.Max(maxZ, z);
            }
            var margin = Widest + 2f;   // the mesh is written in the frame it is drawn, so only a piece's own width is needed
            return new Span
            {
                X0 = (int)Math.Floor((minX - margin) / s.Chunk), Z0 = (int)Math.Floor((minZ - margin) / s.Chunk),
                X1 = (int)Math.Floor((maxX + margin) / s.Chunk) + 1, Z1 = (int)Math.Floor((maxZ + margin) / s.Chunk) + 1,
            };
        }

        /// <summary>How many of the pieces there are: 1 is the data's density. With more the pieces of 1 stay where they are and others come between them.</summary>
        public float Share { get; set; } = 1f;

        /// <summary>Adds the pieces of one chunk of a slab: the same every time.</summary>
        public void Fill(int slab, int cx, int cz, List<DustPiece> into)
        {
            var s = slabs[slab];
            var h = Seed(seed + slab * 7919, cx, cz);
            var n = (int)(s.Density * Share * s.Chunk * s.Chunk + Next(ref h));
            var inv = 1.0 / (1.0 - kind.Falloff);
            for (int i = 0; i < n; i++)
            {
                var piece = new DustPiece();
                piece.X = (cx + Next(ref h)) * s.Chunk;
                piece.Z = (cz + Next(ref h)) * s.Chunk;
                var depth = (float)Math.Pow(s.A + (s.B - s.A) * (double)Next(ref h), inv) - eye;   // the same curve in every slab
                piece.Depth = Math.Min(Math.Max(depth, s.From), s.To);
                var t = (piece.Depth - From) / (To - From);
                var shade = 0.75f + 0.35f * Next(ref h);
                piece.R = (fromR + (toR - fromR) * t) * shade;
                piece.G = (fromG + (toG - fromG) * t) * shade;
                piece.B = (fromB + (toB - fromB) * t) * shade;
                piece.Size = (kind.SizeNear + (kind.SizeFar - kind.SizeNear) * t) * (0.7f + 0.6f * Next(ref h));
                piece.TurnX = Next(ref h); piece.TurnY = Next(ref h); piece.TurnZ = Next(ref h); piece.Shape = Next(ref h);
                into.Add(piece);
            }
        }

        static void Colour(string hex, float light, out float r, out float g, out float b)
        {
            var rgb = Convert.ToInt32(hex.Substring(1), 16);
            r = (rgb >> 16) / 255f * light; g = ((rgb >> 8) & 255) / 255f * light; b = (rgb & 255) / 255f * light;
        }

        /// <summary>A number made of a kind's id, the same on every run, so two kinds never share their random places.</summary>
        public static int SeedOf(string id)
        {
            var h = 17;
            foreach (var c in id) h = h * 31 + c;
            return h;
        }

        /// <summary>A number in 0..1 from a running hash (xorshift): the same seed, the same field every run.</summary>
        public static float Next(ref uint h)
        {
            h ^= h << 13; h ^= h >> 17; h ^= h << 5;
            return (h & 0xFFFFFF) / 16777216f;
        }

        /// <summary>The seed of one chunk: its place mixed with the field's own number.</summary>
        public static uint Seed(int field, int cx, int cz)
        {
            unchecked
            {
                var h = (uint)field * 0x9E3779B9u ^ (uint)cx * 0x85EBCA6Bu ^ (uint)cz * 0xC2B2AE35u;
                h ^= h >> 16; h *= 0x7FEB352Du; h ^= h >> 15; h *= 0x846CA68Bu; h ^= h >> 16;
                return h == 0 ? 1u : h;
            }
        }
    }
}
