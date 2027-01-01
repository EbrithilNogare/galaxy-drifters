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
        readonly int place, galaxy;

        public Charted(DataSet data, string system)
        {
            var before = new List<string>();
            foreach (var n in data.Get(StarNode.Topic())) if (!before.Contains(n.Galaxy)) before.Add(n.Galaxy);
            place = PlaceOf(data, system, out counter);
            galaxy = before.IndexOf(Travel.Galaxy(data, system)) + 1;
        }

        /// <summary>Where a system stands in the set of its galaxy, whose counter is <paramref name="counter"/>: how many systems of the galaxy come before it in data/starmap.json; -1 when the map does not chart it.</summary>
        public static int PlaceOf(DataSet data, string system, out string counter)
        {
            var home = Travel.Galaxy(data, system);
            counter = home + "stars";
            var before = 0;
            foreach (var n in data.Get(StarNode.Topic()))
            {
                if (n.Id == system) return before;
                if (n.Galaxy == home) before++;
            }
            return -1;
        }

        public void Tick(Simulation sim) { }

        public void Tally(Simulation sim, int player, ITallyBook book)
        {
            if (place < 0) return;
            book.Member(counter, place);
            book.Number("galaxies", galaxy);
        }
    }
}
