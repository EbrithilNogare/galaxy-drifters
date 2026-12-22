using System.Collections.Generic;

namespace GD.Core.Sim
{
    /// <summary>A place of the system that the player has come to know and the Map marks, with its name (the Sunlighter base once it is found). The feature that knows it says it (<see cref="ISights"/>); the Map draws it and never hears of that feature.</summary>
    public readonly struct Sight
    {
        public readonly string Id, Name;
        public readonly Vec2 At;

        public Sight(string id, string name, Vec2 at) { Id = id; Name = name; At = at; }
    }

    /// <summary>A system that has sights: it adds the ones the player knows now. Asked by a View when it draws (it may allocate), never by a tick.</summary>
    public interface ISights
    {
        void Sights(Simulation sim, int player, List<Sight> into);
    }

    /// <summary>A system whose world has things on the play plane that are no entity (a landmark): their discs (middle and radius in cells), known from the start, so that nothing is laid under them.</summary>
    public interface IFootprints
    {
        void Footprints(List<(Vec2 at, float radius)> into);
    }
}
