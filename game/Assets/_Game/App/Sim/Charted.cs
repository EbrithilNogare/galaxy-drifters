using System.Collections.Generic;
using GD.Core.Sim;
using GD.Data;
using GD.Features.Map.Sim;

namespace GD.App.Sim
{
    /// <summary>Says for the player's record (<see cref="ITallies"/>) which star system this is, one set for each galaxy (counter "milkystars"), and how far out the galaxy lies (1 the Milky Way). Neither the map nor the systems
    /// know each other, so it stands here beside <see cref="Travel"/>.</summary>
    public sealed class Charted : ISystem, ITallies
    {
        readonly string counter;
        readonly int place = -1, galaxy;

        public Charted(DataSet data, string system)
        {
            var home = Travel.Galaxy(data, system);
            var before = new List<string>();
            foreach (var n in data.Get(StarNode.Topic()))
            {
                if (!before.Contains(n.Galaxy)) before.Add(n.Galaxy);
                if (n.Galaxy != home || place >= 0) continue;
                if (n.Id == system) place = seen;
                seen++;
            }
            counter = home + "stars";
            galaxy = before.IndexOf(home) + 1;
        }

        readonly int seen;   // the systems of its galaxy that stand before it in data/starmap.json

        public void Tick(Simulation sim) { }

        public void Tally(Simulation sim, int player, ITallyBook book)
        {
            if (place < 0) return;
            book.Member(counter, place);
            book.Number("galaxies", galaxy);
        }
    }
}
