using GD.Core.Sim;
using GD.Data;

namespace GD.Features.Missions.Sim
{
    /// <summary>Where a delivery goes (the "to" of a mission): a star system (an id of data/systems.json and its name, which this feature does not look up: the game's composition root says which system it plays), a point of its play plane
    /// and a radius in cells, and who waits there ("the miners").</summary>
    public sealed class Destination
    {
        public string SystemId { get; }
        public string Where { get; }
        public Vec2 At { get; }
        public float Radius { get; }
        public string Who { get; }

        internal Destination(Fields f)
        {
            SystemId = f.String("system"); Where = f.String("where"); At = new Vec2(f.Float("x"), f.Float("y")); Radius = f.Float("radius"); Who = f.String("who");
            if (SystemId.Length == 0 || SystemId.Length > 32) throw f.Bad("system", $"is \"{SystemId}\", must be 1 to 32 characters");
            if (Where.Length == 0 || Where.Length > 24) throw f.Bad("where", $"has {Where.Length} characters, must be 1 to 24");
            if (Who.Length == 0 || Who.Length > 32) throw f.Bad("who", $"has {Who.Length} characters, must be 1 to 32");
            if (!(Radius >= 5 && Radius <= 500)) throw f.Bad("radius", $"is {Radius}, must be 5 to 500 cells");
            if (!(System.Math.Abs(At.X) <= 100000 && System.Math.Abs(At.Y) <= 100000)) throw f.Bad("x", $"{At.X}, {At.Y} is not a place on the play plane");
        }

        Destination(Destination like, Vec2 at) { SystemId = like.SystemId; Where = like.Where; Radius = like.Radius; Who = like.Who; At = at; }

        /// <summary>The same place somewhere else in its system (the next mark of a trail).</summary>
        internal Destination Moved(Vec2 at) => new Destination(this, at);

        /// <summary>Whether a ship at <paramref name="pos"/> is inside the place.</summary>
        public bool Holds(Vec2 pos) => (pos - At).Length <= Radius;
    }
}
