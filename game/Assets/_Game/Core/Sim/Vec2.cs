using System;

namespace GD.Core.Sim
{
    /// <summary>A point or direction on the flat play plane (x right, y up the screen), in world units.</summary>
    public readonly struct Vec2 : IEquatable<Vec2>
    {
        public readonly float X, Y;

        public Vec2(float x, float y) { X = x; Y = y; }

        public static Vec2 Zero => default;
        public float Length => MathF.Sqrt(X * X + Y * Y);

        public static Vec2 operator +(Vec2 a, Vec2 b) => new Vec2(a.X + b.X, a.Y + b.Y);
        public static Vec2 operator -(Vec2 a, Vec2 b) => new Vec2(a.X - b.X, a.Y - b.Y);
        public static Vec2 operator *(Vec2 a, float k) => new Vec2(a.X * k, a.Y * k);
        public static bool operator ==(Vec2 a, Vec2 b) => a.Equals(b);
        public static bool operator !=(Vec2 a, Vec2 b) => !a.Equals(b);

        public bool Equals(Vec2 other) => X == other.X && Y == other.Y;
        public override bool Equals(object obj) => obj is Vec2 v && Equals(v);
        public override int GetHashCode() => HashCode.Combine(X, Y);
        public override string ToString() => FormattableString.Invariant($"({X}, {Y})");
    }
}
