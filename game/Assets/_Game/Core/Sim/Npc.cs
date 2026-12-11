using GD.Data;

namespace GD.Core.Sim
{
    /// <summary>A ship that flies itself (an NPC pilot): the Core component that tells every feature "this is somebody else's ship, of this class",
    /// so Combat can fight it without knowing which feature made it (Sol's pilots set it). Not a <see cref="Ship"/>: Flight flies those by commands.
    /// <see cref="Follow"/> is a request any feature may make: "fly after that entity instead of your own rounds, and stop <see cref="Keep"/> cells away"
    /// (Combat sets it when the ship is angry); the feature that flies the NPC does what it says, 0 = no request.</summary>
    public struct Npc
    {
        public string Class;
        public int Follow;
        public float Keep;

        internal static ulong Hash(ulong h, in Npc n) => SimHash.Mix(SimHash.Mix(SimHash.Text(h, n.Class), (ulong)(uint)n.Follow), SimHash.Bits(n.Keep));

        internal static void State(in Npc n, Json e)
        {
            if (n.Follow != 0) e.Add("follow", Json.Of(n.Follow));
        }
    }
}
