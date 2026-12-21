namespace GD.Features.Jump.View
{
    /// <summary>What a jump's look hands over to the next system's game (the scene is built again, so its canvas is lost): the look that covers the screen, its strength and heading. The old JumpView puts it down once the jump
    /// is done (<see cref="Cover"/>) and takes it back if no game follows (<see cref="Drop"/>); App says the game is being built again (<see cref="Go"/>); the new JumpView takes it once (<see cref="Take"/>) and clears the cover from its first frame.
    /// Without <see cref="Go"/> nothing is handed over.</summary>
    public static class JumpArrival
    {
        static string look;
        static float strength, heading;
        static bool going;

        public static void Cover(string name, float strengthNow, float headingNow) { look = name; strength = strengthNow; heading = headingNow; }

        public static void Drop() { look = null; going = false; }

        /// <summary>The covered screen is about to be built again.</summary>
        public static void Go() => going = look != null;

        /// <summary>The look to arrive from, once; null when no jump led here.</summary>
        public static bool Take(out string name, out float strengthOut, out float headingOut)
        {
            name = look; strengthOut = strength; headingOut = heading;
            var yes = going && look != null;
            look = null; going = false;
            return yes;
        }
    }
}
