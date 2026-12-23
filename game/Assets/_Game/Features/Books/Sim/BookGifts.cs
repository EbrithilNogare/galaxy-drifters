using System.Collections.Generic;
using GD.Core.Sim;

namespace GD.Features.Books.Sim
{
    /// <summary>The pieces a mission gives (<see cref="BookRace.GiftEvent"/>): its own system, because it must see an event said after <see cref="BooksSystem"/> ran.</summary>
    public sealed class BookGifts : ISystem
    {
        readonly IReadOnlyList<BookRace> races;

        public BookGifts(IReadOnlyList<BookRace> races) { this.races = races; }

        public void Tick(Simulation sim)
        {
            var pieces = sim.World.Find<BookPieces>();
            if (pieces == null) return;
            for (int i = 0, n = sim.Events.Count; i < n; i++)
            {
                var e = sim.Events.Items[i];
                for (int r = 0; r < races.Count; r++)
                    if (e.Type == races[r].GiftEvent && pieces.Has(e.Entity) && sim.World.Bodies.Has(e.Entity))
                        BooksSystem.Add(sim, pieces.Get(e.Entity), races[r], r, e.Entity, races[r].Gift, 0, sim.World.Bodies.Get(e.Entity).Pos);
            }
        }
    }
}
