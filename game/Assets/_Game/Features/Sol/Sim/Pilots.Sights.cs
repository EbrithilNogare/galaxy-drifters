using System.Collections.Generic;
using GD.Core.Sim;

namespace GD.Features.Sol.Sim
{
    /// <summary>The system's landmarks for the rest of the game: where they stand, always (<see cref="IFootprints"/>: no rock is laid under one), and on the Map once the mission that finds one is done (<see cref="ISights"/>).</summary>
    public sealed partial class Pilots : ISights, IFootprints
    {
        public void Footprints(List<(Vec2 at, float radius)> into)
        {
            foreach (var l in system.Landmarks) into.Add((l.At, l.Cells / 2f));
        }

        /// <summary>The missions done are read from the game as its save would have them (Core's <see cref="GameSave"/>), so this knows no feature that gives missions: with none of them nothing is found.</summary>
        public void Sights(Simulation sim, int player, List<Sight> into)
        {
            if (system.Landmarks.Length == 0) return;
            var done = GameSave.Capture(sim, player, null, 0).Missions.Done;
            foreach (var l in system.Landmarks)
                if (done.Contains(l.FoundBy)) into.Add(new Sight(l.Id, l.Name, l.At));
        }
    }
}
