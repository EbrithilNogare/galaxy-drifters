using System;
using GD.Core.Sim;
using GD.Data;

namespace GD.Features.IceField.Sim
{
    /// <summary>One ice rock of a ring: where it lies (cells), how many cells across it is, which of the three stones it is drawn as and how far it is turned (degrees).</summary>
    public readonly struct IceRock
    {
        public readonly Vec2 At;
        public readonly float Size;
        public readonly int Shape;
        public readonly float Turn;

        public IceRock(Vec2 at, float size, int shape, float turn) { At = at; Size = size; Shape = shape; Turn = turn; }

        public float Radius => Size / 2f;
    }

    /// <summary>An ice ring, one entry of data/icefields.json (docs/design/03-universe-zones.md → The Narrows): a thin closed ring of ice rocks round a star. The rocks are made from the entry alone (<see cref="Rocks"/>:
    /// <see cref="Count"/> of them, one in each equal arc of the ring, at a random place across it, <see cref="SizeMin"/> to <see cref="SizeMax"/> cells across; their own random stream, started from <see cref="Seed"/>, so
    /// nothing else in the game moves), so the Sim and the View lay the same ring out and no rock is an entity. Each rock lies so near the one before it that a ship cannot pass between them without touching one: every way through
    /// the ring costs a slowdown. A ship that touches a rock (its middle within the rock's radius and <see cref="Touch"/> cells) is slowed to <see cref="Slow"/> of its top speed, eased in at <see cref="Grip"/> a second
    /// (<see cref="IceSystem"/>). It is ice: it holds no ore and cannot be picked up.</summary>
    public sealed class IceRing : IEntry
    {
        /// <summary>The share of its own arc a rock may lie in (the middle half): two neighbours are never more than 1.5 arcs apart.</summary>
        const float Jitter = 0.5f;
        /// <summary>The share of two rocks' joined reach that lies between them at most: their touch circles always overlap a little.</summary>
        const float Overlap = 0.95f;
        /// <summary>Every point of every system is within this many cells of the centre (the same bound as data/systems.json).</summary>
        const float Far = 100000f;

        public string Id { get; }
        /// <summary>The system it lies in (an id of data/systems.json: only that system is built with it).</summary>
        public string System { get; }
        public Vec2 Middle { get; }
        /// <summary>From the middle to the ring's middle line, in cells.</summary>
        public float Radius { get; }
        /// <summary>How wide the band is that the rocks' middles lie in, in cells.</summary>
        public float Width { get; }
        public int Count { get; }
        public float SizeMin { get; }
        public float SizeMax { get; }
        public int Seed { get; }
        /// <summary>The share of its top speed a ship keeps while it touches ice (data/icefields.json, e.g. 0.3).</summary>
        public float Slow { get; }
        /// <summary>How fast the speed goes down to that cap, per second (the excess shrinks by 1 / (1 + grip × dt) a tick).</summary>
        public float Grip { get; }
        /// <summary>The ship's own size for a touch: cells added to a rock's radius.</summary>
        public float Touch { get; }
        /// <summary>The look the View gives the stones: a #rrggbb tint and the share of it that glows.</summary>
        public string Tint { get; }
        public float Glow { get; }

        readonly int near;   // how many arcs to either side of a point a rock that touches it can lie in
        IceRock[] rocks;

        public IceRing(Fields f)
        {
            Id = f.String("id"); System = f.String("system");
            Middle = new Vec2(Range(f, "x", -Far, Far), Range(f, "y", -Far, Far));
            Radius = Range(f, "radius", 50f, 10000f); Width = Range(f, "width", 1f, 200f); Count = (int)Range(f, "count", 1f, 5000f);
            SizeMin = Range(f, "sizeMin", 1f, 10f); SizeMax = Range(f, "sizeMax", 1f, 10f);
            Seed = (int)Range(f, "seed", 0f, 1000000f);
            Slow = Range(f, "slow", 0.05f, 0.95f); Grip = Range(f, "grip", 0.5f, 30f); Touch = Range(f, "touch", 0f, 10f);
            Tint = f.String("tint"); Glow = Range(f, "glow", 0f, 1f);
            if (SizeMax < SizeMin) throw f.Bad("sizeMax", $"is {SizeMax}, less than sizeMin {SizeMin}");
            if (Width > Radius / 2f) throw f.Bad("width", $"is {Width}, more than half the radius {Radius}");
            var least = (int)Math.Ceiling(Math.PI * 2.0 * Outer * (1f + Jitter) / (0.9f * (SizeMin + 2f * Touch)));
            if (Count < least) throw f.Bad("count", $"is {Count}, must be at least {least}: fewer rocks leave gaps in the ring");
            if (Tint.Length != 7 || Tint[0] != '#') throw f.Bad("tint", $"is \"{Tint}\", must be #rrggbb");
            for (int i = 1; i < 7; i++) if (!Uri.IsHexDigit(Tint[i])) throw f.Bad("tint", $"is \"{Tint}\", must be #rrggbb");
            near = (int)(Math.Asin(Reach / (Radius - Width / 2f)) * Count / (Math.PI * 2.0)) + 2;
        }

        static float Range(Fields f, string name, float min, float max)
        {
            var v = f.Float(name);
            return v >= min && v <= max ? v : throw f.Bad(name, $"is {v}, must be {min} to {max}");
        }

        float Outer => Radius + Width / 2f;

        /// <summary>How far from its middle the biggest rock is touched.</summary>
        float Reach => SizeMax / 2f + Touch;

        /// <summary>The ring's rocks in the order of their angle (from east toward north), rock i in arc i of <see cref="Count"/>; made once.</summary>
        public IceRock[] Rocks => rocks ??= Lay();

        IceRock[] Lay()
        {
            var made = new IceRock[Count];
            var rng = new Rng((ulong)(uint)Seed * 2654435761UL + 0x1CE1CEUL);
            var arc = Math.PI * 2.0 / Count;
            var leastStep = Step(SizeMin + 2f * Touch, arc * (1f + Jitter));
            float half = Width / 2f, first = 0f, side = 0f, size = 0f;
            var angle = 0.0;
            for (int i = 0; i < made.Length; i++)
            {
                var nextAngle = (i + 0.5f + (rng.NextFloat() - 0.5f) * Jitter) * arc;
                var wanted = (rng.NextFloat() * 2f - 1f) * half;
                var nextSize = rng.Range(SizeMin, SizeMax);
                if (i == 0) first = wanted;
                else
                {
                    var step = Step((size + nextSize) / 2f + 2f * Touch, nextAngle - angle);
                    wanted = Math.Clamp(wanted, side - step, side + step);        // it overlaps the rock before it
                    var left = (Count - i) * leastStep;
                    wanted = Math.Clamp(wanted, first - left, first + left);      // and the last one meets the first
                }
                angle = nextAngle; side = wanted; size = nextSize;
                var away = Radius + side;
                made[i] = new IceRock(Middle + new Vec2((float)Math.Cos(angle), (float)Math.Sin(angle)) * away, size, rng.Next(3), rng.Range(0f, 360f));
            }
            return made;
        }

        /// <summary>How far in or out a rock may lie from its neighbour <paramref name="turn"/> radians on, so that their circles, <paramref name="reach"/> together, still overlap.</summary>
        float Step(float reach, double turn)
        {
            double along = turn * Outer, most = reach * Overlap;
            return (float)Math.Sqrt(Math.Max(0.0, most * most - along * along));
        }

        /// <summary>The distance from a point to the ring's middle line.</summary>
        public float DistanceTo(Vec2 p) => Math.Abs((p - Middle).Length - Radius);

        /// <summary>Whether a ship whose middle is at <paramref name="p"/> touches a rock of the ring. Only the rocks of the arcs beside the point are looked at.</summary>
        public bool Touches(Vec2 p)
        {
            if (DistanceTo(p) > Width / 2f + Reach) return false;   // off the band: no rock to look at
            var all = Rocks;
            var o = p - Middle;
            var at = (int)Math.Floor(Math.Atan2(o.Y, o.X) / (Math.PI * 2.0) * Count);
            for (int i = at - near; i <= at + near; i++)
            {
                ref readonly var r = ref all[((i % Count) + Count) % Count];
                var reach = r.Radius + Touch;
                var d = p - r.At;
                if (d.X * d.X + d.Y * d.Y <= reach * reach) return true;
            }
            return false;
        }

        public static Topic<IceRing> Topic() => new Topic<IceRing>("icefields", f => new IceRing(f));
    }
}
