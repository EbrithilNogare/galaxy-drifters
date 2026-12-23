using GD.Core.Sim;

namespace GD.DevTools.Bot
{
    /// <summary>What the game gives a player beyond the state document, which the bot needs to fly between systems: the Map's course to a jump arc, and the next system once a jump is done.
    /// Whoever builds the Sim implements it (the Sim runner: it may know every feature, the bot may not). A bot without one stays where it starts.</summary>
    public interface IBotGalaxy
    {
        /// <summary>The system the Sim lays out (an id of data/systems.json).</summary>
        string Here { get; }

        /// <summary>Where to fly for a jump to that neighbour, or null when no arc of this system leads there.</summary>
        Vec2? Course(Simulation sim, int ship, string system);

        /// <summary>The ship is in the arc that leads to that neighbour.</summary>
        bool InArc(Simulation sim, int ship, string system);

        /// <summary>The Sim the game goes on in after the last tick's events (a finished jump, a ship lost far from its station), or null while it goes on in this one.
        /// <paramref name="played"/> is the whole time played, in ticks: the game's clock.</summary>
        Simulation Follow(Simulation sim, int ship, int played);
    }
}
