namespace GD.Core.Sim
{
    /// <summary>Takes the numbers a system says (<see cref="ITallies"/>), by the id of a counter in data/achcounts.json; an id nobody counts is ignored.</summary>
    public interface ITallyBook
    {
        /// <summary>How many there are now; the book keeps the most it was told.</summary>
        void Number(string counter, int n);
        /// <summary>One thing of a set, by its place (0 to 29): the book remembers which ones it has seen.</summary>
        void Member(string counter, int place);
    }

    /// <summary>A system that owns something the player's record counts (ships, chapters, systems seen) says it here, about once a second. So whoever keeps the record (Achievements) knows no other feature, and what an old save
    /// holds counts at once.</summary>
    public interface ITallies
    {
        void Tally(Simulation sim, int player, ITallyBook book);
    }
}
