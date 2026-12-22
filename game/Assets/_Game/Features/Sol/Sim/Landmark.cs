using GD.Core.Sim;
using GD.Data;

namespace GD.Features.Sol.Sim
{
    /// <summary>A thing of the system that only stands there (the key "landmarks" of data/systems.json: the Sunlighter base in the Fence): its model (an id under Art/Models), where its middle is on the play plane
    /// and how many cells across it is drawn (docs/design/11-models.md: 200). It is no entity: no body, no collision, no dock, no cast; no rock is laid under it.
    /// A mission finds it by flying to its place (a find step of data/missions.json names the same x and y): once the mission <see cref="FoundBy"/> is done the Map marks it with its <see cref="Name"/>, before that not at all.</summary>
    public sealed class Landmark
    {
        public string Id { get; }
        public string Model { get; }
        public Vec2 At { get; }
        public float Cells { get; }
        public string Name { get; }
        /// <summary>The id of the mission that finds it. No link to the missions topic: a game without missions still loads this, and nothing is ever found.</summary>
        public string FoundBy { get; }

        internal Landmark(Fields f)
        {
            Id = f.String("id"); Model = f.String("model"); At = StarSystem.Point(f, "x", "y"); Cells = f.Float("cells");
            Name = f.String("name"); FoundBy = f.String("foundBy");
            if (Name.Length == 0 || Name.Length > 24) throw f.Bad("name", $"has {Name.Length} characters, must be 1 to 24");
            if (FoundBy.Length == 0 || FoundBy.Length > 32) throw f.Bad("foundBy", $"is \"{FoundBy}\", must be 1 to 32 characters");
            if (Id.Length == 0 || Id.Length > 32) throw f.Bad("id", $"is \"{Id}\", must be 1 to 32 characters");
            if (Model.Length == 0) throw f.Bad("model", $"is empty");
            if (!(Cells >= 10 && Cells <= 500)) throw f.Bad("cells", $"is {Cells}, must be 10 to 500");
        }
    }
}
