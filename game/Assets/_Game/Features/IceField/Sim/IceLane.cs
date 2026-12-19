using System;
using GD.Core.Sim;
using GD.Data;

namespace GD.Features.IceField.Sim
{
    /// <summary>One ice rock of a lane: where it lies (cells), how many cells across it is, which of the three stones it is drawn as and how far it is turned (degrees).</summary>
    public readonly struct IceRock
    {
        public readonly Vec2 At;
        public readonly float Size;
        public readonly int Shape;
        public readonly float Turn;

        public IceRock(Vec2 at, float size, int shape, float turn) { At = at; Size = size; Shape = shape; Turn = turn; }

        public float Radius => Size / 2f;
    }

    /// <summary>An ice lane, one entry of data/icefields.json (docs/design/03-universe-zones.md → System features): a narrow band of ice rocks from one point of a system to another. The rocks are made from the
    /// entry alone (<see cref="Rocks"/>: <see cref="Count"/> of them, one in each equal stretch of the lane, at a random place across it, <see cref="SizeMin"/> to <see cref="SizeMax"/> cells across; their own
    /// random stream, started from <see cref="Seed"/>, so nothing else in the game moves), so the Sim and the View lay the same lane out and no rock is an entity. A ship that touches a rock (its middle within the rock's
    /// radius and <see cref="Touch"/> cells) is slowed to <see cref="Slow"/> of its top speed, eased in at <see cref="Grip"/> a second (<see cref="IceSystem"/>). It is ice: it holds no ore and cannot be picked up.</summary>
    public sealed class IceLane : IEntry
    {
        public string Id { get; }
        /// <summary>The system it lies in (an id of data/systems.json: only that system is built with it).</summary>
        public string System { get; }
        public Vec2 From { get; }
        public Vec2 To { get; }
        /// <summary>How wide the band is, in cells.</summary>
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

        IceRock[] rocks;

        public IceLane(Fields f)
        {
            Id = f.String("id"); System = f.String("system");
            From = new Vec2(Cells(f, "fromX"), Cells(f, "fromY")); To = new Vec2(Cells(f, "toX"), Cells(f, "toY"));
            Width = Range(f, "width", 4f, 200f); Count = (int)Range(f, "count", 1f, 400f);
            SizeMin = Range(f, "sizeMin", 1f, 10f); SizeMax = Range(f, "sizeMax", 1f, 10f);
            Seed = (int)Range(f, "seed", 0f, 1000000f);
            Slow = Range(f, "slow", 0.05f, 0.95f); Grip = Range(f, "grip", 0.5f, 30f); Touch = Range(f, "touch", 0f, 10f);
            Tint = f.String("tint"); Glow = Range(f, "glow", 0f, 1f);
            if (SizeMax < SizeMin) throw f.Bad("sizeMax", $"is {SizeMax}, less than sizeMin {SizeMin}");
            if (Length < 20f) throw f.Bad("toX", $"the lane is {Length:0} cells long, must be at least 20");
            if (Tint.Length != 7 || Tint[0] != '#') throw f.Bad("tint", $"is \"{Tint}\", must be #rrggbb");
            for (int i = 1; i < 7; i++) if (!Uri.IsHexDigit(Tint[i])) throw f.Bad("tint", $"is \"{Tint}\", must be #rrggbb");
        }

        static float Cells(Fields f, string name) => Range(f, name, -StarSystemFar, StarSystemFar);

        /// <summary>Every point of every system is within this many cells of the centre (the same bound as data/systems.json).</summary>
        const float StarSystemFar = 100000f;

        static float Range(Fields f, string name, float min, float max)
        {
            var v = f.Float(name);
            return v >= min && v <= max ? v : throw f.Bad(name, $"is {v}, must be {min} to {max}");
        }

        public float Length => (To - From).Length;

        /// <summary>The lane's rocks, made once.</summary>
        public IceRock[] Rocks
        {
            get
            {
                if (rocks != null) return rocks;
                var made = new IceRock[Count];
                var rng = new Rng((ulong)(uint)Seed * 2654435761UL + 0x1CE1CEUL);
                var along = (To - From) * (1f / Length);
                var across = new Vec2(-along.Y, along.X);
                for (int i = 0; i < made.Length; i++)
                {
                    var t = (i + rng.NextFloat()) / Count;
                    var side = (rng.NextFloat() * 2f - 1f) * Width / 2f;
                    var at = From + (To - From) * t + across * side;
                    made[i] = new IceRock(at, rng.Range(SizeMin, SizeMax), rng.Next(3), rng.Range(0f, 360f));
                }
                return rocks = made;
            }
        }

        /// <summary>The distance from a point to the lane's middle line (a segment).</summary>
        public float DistanceTo(Vec2 p)
        {
            var d = To - From;
            var u = ((p.X - From.X) * d.X + (p.Y - From.Y) * d.Y) / (d.X * d.X + d.Y * d.Y);
            u = u < 0f ? 0f : u > 1f ? 1f : u;
            return (p - (From + d * u)).Length;
        }

        /// <summary>Whether a ship whose middle is at <paramref name="p"/> touches a rock of the lane.</summary>
        public bool Touches(Vec2 p)
        {
            if (DistanceTo(p) > Width / 2f + SizeMax / 2f + Touch) return false;   // far from the band: no rock to look at
            foreach (var r in Rocks)
            {
                var reach = r.Radius + Touch;
                var o = p - r.At;
                if (o.X * o.X + o.Y * o.Y <= reach * reach) return true;
            }
            return false;
        }

        public static Topic<IceLane> Topic() => new Topic<IceLane>("icefields", f => new IceLane(f));
    }
}
