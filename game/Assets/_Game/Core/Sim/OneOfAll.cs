namespace GD.Core.Sim
{
    /// <summary>The Debug menu's "One of everything" (the user, 2026-12-30): a command that asks every feature that keeps something for the pilot to add one piece of each. Core owns only the shared name: Trade gives the modules
    /// at every mark, a fuel cell and a module part, Garage the ships, Paints the paints, Mining the ores (as far as the hold has room) and Combat the salvage. Entity = the ship.</summary>
    public static class OneOfAll
    {
        public const string Name = "debug.everything";
    }
}
