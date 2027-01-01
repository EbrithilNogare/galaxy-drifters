using GD.Data;

namespace GD.Core.Sim
{
    /// <summary>A ship that flies itself (an NPC pilot): the Core component that tells every feature "this is somebody else's ship, of this class",
    /// so Combat can fight it without knowing which feature made it (Sol's pilots set it). Not a <see cref="Ship"/>: Flight flies those by commands.
    /// <see cref="Follow"/> is a request any feature may make: "fly after that entity instead of your own rounds, and stop <see cref="Keep"/> cells away"
    /// (Combat sets it when the ship is angry); the feature that flies the NPC does what it says, 0 = no request.
    /// A <see cref="Friendly"/> pilot is a human of your own side (decisions 2026-12-14): it can never be fought (no feature may target or hit it), the GUI draws it green
    /// with its <see cref="Name"/> and the rank of its <see cref="Level"/>, like another player of an online game.</summary>
    public struct Npc
    {
        public string Class;
        /// <summary>Which enemy of data/foes.json this is, when it is not the one named like its class (null: the foe of its <see cref="Class"/>; Combat fights, names and pays it by <see cref="FoeId"/>). In the hash and the state only when set.</summary>
        public string Foe;
        public int Follow;
        public float Keep;
        /// <summary>The pilot's call sign (null: none, the GUI names the ship by its kind).</summary>
        public string Name;
        /// <summary>The pilot's level, read as a rank like the player's (0: none).</summary>
        public int Level;
        /// <summary>Never fought: no targeting, no beam hits it.</summary>
        public bool Friendly;
        /// <summary>Asleep: an enemy that does not look, does not alert and does not attack (Combat) until it is hit by the player or the feature that flies it wakes it. In the hash and the state only when set.</summary>
        public bool Asleep;
        /// <summary>It guards a place: its sensors look for a ship, and it attacks what they see, whatever the zone's rule (Combat). In the hash and the state only when set.</summary>
        public bool Guard;
        /// <summary>Silent: asleep, and nothing may show it either (no label, no mark on a map, no warning) until it is hit; Combat clears it then. In the hash and the state only when set.</summary>
        public bool Silent;
        /// <summary>Shelled: something takes every hit for it (Lissa's silk), so no beam hurts it while this is set (Combat); it fights as ever. In the hash and the state only when set.</summary>
        public bool Shell;
        /// <summary>Shut: no beam hurts it while this is set, like <see cref="Shell"/>, but it is its own hide and not a web round it (the Hive with its mouth shut), so nothing is drawn round it. While it hunts, this time is no rest: its hull does not mend. In the hash and the state only when set.</summary>
        public bool Shut;
        /// <summary>It holds its fire: it hunts as ever, but no beam burns while this is set (Combat; the Listener while he listens). In the hash and the state only when set.</summary>
        public bool Holds;
        /// <summary>Let out by another ship in a fight (an Oolm carrier): it fights as ever, but leaves no wreck and its kill pays nothing (Combat), or the carrier would be a mine of lode. In the hash and the state only when set.</summary>
        public bool Bud;
        /// <summary>Ticks it still lies in pieces (0: whole). One that cannot be killed (the Hush) falls apart instead; Combat counts it down and then it is whole again. Until then it does nothing and nothing can aim at it. In the hash and the state only when set.</summary>
        public int Apart;

        /// <summary>A request for one tick that goes before <see cref="Follow"/>: fly exactly at <see cref="Course"/> (cells a second; zero: brake and stand still). Combat sets it while a ship's heavy shot is locked and while it rams; the feature that flies the ship does it by <see cref="Obey"/>. In the hash and the state only when set.</summary>
        public bool Steered;
        public Vec2 Course;

        /// <summary>Does what <see cref="Steered"/> asks: takes the course at once, or brakes hard (<paramref name="steer"/>: how fast the ship turns its velocity otherwise, a second).</summary>
        public readonly void Obey(ref Body b, float steer) =>
            b.Vel = Course.Length > 0f ? Course : b.Vel * System.Math.Max(0f, 1f - 4f * steer * Simulation.Dt);

        /// <summary>The id of its foe: <see cref="Foe"/>, else its class.</summary>
        public readonly string FoeId => Foe ?? Class;

        internal static ulong Hash(ulong h, in Npc n)
        {
            h = SimHash.Mix(SimHash.Mix(SimHash.Mix(SimHash.Text(SimHash.Text(h, n.Class), n.Name), (ulong)(uint)n.Follow), SimHash.Bits(n.Keep)), ((ulong)(uint)n.Level << 1) | (n.Friendly ? 1UL : 0UL));
            if (n.Foe != null) h = SimHash.Text(h, n.Foe);   // mixed only when set: a game whose foes are their classes hashes as before
            if (n.Guard || n.Silent) h = SimHash.Mix(h, 0x6A00UL | (n.Guard ? 1UL : 0UL) | (n.Silent ? 2UL : 0UL));
            if (n.Shell) h = SimHash.Mix(h, 0x5E11UL);
            if (n.Shut) h = SimHash.Mix(h, 0x5407UL);
            if (n.Holds) h = SimHash.Mix(h, 0x401DUL);
            if (n.Bud) h = SimHash.Mix(h, 0xB0DUL);
            if (n.Apart != 0) h = SimHash.Mix(h, 0xA9A4700000000UL | (uint)n.Apart);
            if (n.Steered) h = SimHash.Mix(SimHash.Mix(h, 0x57EE4UL), SimHash.Bits(n.Course));
            return n.Asleep ? SimHash.Mix(h, 0x51EEB5UL) : h;
        }

        internal static void State(in Npc n, Json e)
        {
            if (n.Foe != null) e.Add("foe", Json.Of(n.Foe));
            if (n.Follow != 0) e.Add("follow", Json.Of(n.Follow));
            if (n.Name != null) e.Add("name", Json.Of(n.Name)).Add("level", Json.Of(n.Level));
            if (n.Friendly) e.Add("friendly", Json.Of(true));
            if (n.Asleep) e.Add("asleep", Json.Of(true));
            if (n.Guard) e.Add("guard", Json.Of(true));
            if (n.Silent) e.Add("silent", Json.Of(true));
            if (n.Shell) e.Add("shell", Json.Of(true));
            if (n.Shut) e.Add("shut", Json.Of(true));
            if (n.Holds) e.Add("holds", Json.Of(true));
            if (n.Bud) e.Add("bud", Json.Of(true));
            if (n.Steered) e.Add("steered", Json.Of(true));
            if (n.Apart != 0) e.Add("apart", Json.Of(n.Apart));
        }
    }
}
