using GD.Core.Sim;
using GD.Data;

namespace GD.Features.Lairs.Sim
{
    /// <summary>A lair now, on an entity of its own with no body (its places are in it): who of it lives, its mines and how long its boss stays away. The View draws the mines and the storm from it.</summary>
    public struct Lair
    {
        /// <summary>Its entry of data/lairs.json (and its place among the lairs of the system), its middle, and the radius of its storm now (0: no storm, or the boss is dead).</summary>
        public string Id;
        public int Plan;
        public Vec2 At;
        public float Storm;
        /// <summary>The entity of the boss (0: dead or not back yet), of each escort (0: lost) and of each drone out (0: a free place).</summary>
        public int Boss;
        public int[] Escort, Drones;
        /// <summary>Ticks of calm until each lost escort is back.</summary>
        public int[] EscortBack;
        /// <summary>Where the mines lie, and each one's fuse: 0 it lies there, above 0 it blinks (ticks until it goes off), <see cref="Gone"/> it went off, or the boss is dead.</summary>
        public Vec2[] Mines;
        public int[] Fuse;
        /// <summary>Mines gone off so far in this game.</summary>
        public int Blown;
        /// <summary>The drones left aboard, and ticks until the next one leaves.</summary>
        public int Stock, NextDrone;
        /// <summary>A boss that shouts: ticks until it listens again (while it fights), ticks until the shout (above 0: it listens now), ticks it stays lost after it heard nobody.</summary>
        public int NextShout, Listening, Lost;
        /// <summary>A boss that breathes in: what its mouth does, and the ticks until it does the next thing.</summary>
        public MawPhase Mouth;
        public int MouthLeft;
        /// <summary>Somebody of the lair hunts: the whole lair was told.</summary>
        public bool Alarmed;
        /// <summary>The unix second the boss died (Core's <see cref="WallClock"/>), -1 while it lives: noted once, saved as it is.</summary>
        public long Died;
        /// <summary>Ticks of the boss's absence that are left (0 while it lives; at 0 without a boss it comes as soon as no player is near), and how many times it has come.</summary>
        public int Back, Lives;

        /// <summary>The spires that stand, by their place round the boss (0: broken); empty for a lair without.</summary>
        public int[] Spires;

        public const int Gone = -1;

        public readonly int Lying => CountFuse(0);
        public readonly int Blinking { get { var n = 0; foreach (var f in Fuse) if (f > 0) n++; return n; } }
        public readonly int DronesOut { get { var n = 0; foreach (var d in Drones) if (d != 0) n++; return n; } }
        public readonly int Escorts { get { var n = 0; foreach (var e in Escort) if (e != 0) n++; return n; } }

        public readonly int SpiresUp { get { var n = 0; foreach (var s in Spires) if (s != 0) n++; return n; } }

        readonly int CountFuse(int value) { var n = 0; foreach (var f in Fuse) if (f == value) n++; return n; }

        internal static ulong Hash(ulong h, in Lair l)
        {
            h = SimHash.Mix(SimHash.Mix(SimHash.Text(h, l.Id), SimHash.Bits(l.At)), (SimHash.Bits(l.Storm) << 32) | (uint)l.Boss);
            for (int i = 0; i < l.Escort.Length; i++) h = SimHash.Mix(h, ((ulong)(uint)l.Escort[i] << 32) | (uint)l.EscortBack[i]);
            foreach (var d in l.Drones) h = SimHash.Mix(h, (uint)d);
            foreach (var s in l.Spires) h = SimHash.Mix(h, (uint)s);
            for (int i = 0; i < l.Mines.Length; i++) h = SimHash.Mix(SimHash.Mix(h, SimHash.Bits(l.Mines[i])), (uint)l.Fuse[i]);
            h = SimHash.Mix(SimHash.Mix(h, ((ulong)(uint)l.Blown << 32) | (uint)l.Stock), ((ulong)(uint)l.NextDrone << 1) | (l.Alarmed ? 1UL : 0UL));
            if (l.NextShout != 0 || l.Listening != 0 || l.Lost != 0) h = SimHash.Mix(SimHash.Mix(h, ((ulong)(uint)l.NextShout << 32) | (uint)l.Listening), (uint)l.Lost);
            if (l.Mouth != 0 || l.MouthLeft != 0) h = SimHash.Mix(h, 0x3A3000000000UL | ((ulong)l.Mouth << 32) | (uint)l.MouthLeft);
            return SimHash.Mix(SimHash.Mix(h, ((ulong)(uint)l.Back << 32) | (uint)l.Lives), (ulong)l.Died);
        }

        internal static void State(in Lair l, Json e) =>
            e.Add("lair", Json.Of(l.Id)).Add("boss", Json.Of(l.Boss)).Add("back", Json.Of(l.Back)).Add("lives", Json.Of(l.Lives)).Add("alarmed", Json.Of(l.Alarmed)).Add("escorts", Json.Of(l.Escorts)).Add("drones", Json.Of(l.DronesOut))
                .Add("stock", Json.Of(l.Stock)).Add("mines", Json.Of(l.Lying)).Add("blinking", Json.Of(l.Blinking)).Add("blown", Json.Of(l.Blown)).Add("storm", SimHash.ToJson(l.Storm)).Add("listening", Json.Of(l.Listening)).Add("mouth", Json.Of((int)l.Mouth));
    }

    /// <summary>The mouth of a boss that breathes in (<see cref="Maw"/>): shut, open as a warning, breathing in.</summary>
    public enum MawPhase : byte { Shut, Opens, Breathes }

    public enum LairRole : byte { Boss, Escort, Drone, Spire }

    /// <summary>A ship of a lair (beside Core's <see cref="Body"/> and <see cref="Npc"/>): the lair's entity, what it is there, where it flies when it hunts nobody and where its nose points (radians from east toward north, and one tick earlier,
    /// for the View to blend).</summary>
    public struct LairShip
    {
        public int Lair, Slot;
        public LairRole Role;
        /// <summary>Just made: it is told of the hunt that is on (a drone).</summary>
        public bool Fresh;
        public Vec2 Target;
        public int Wait;
        public float Heading, PrevHeading;
        public ulong Seed;

        internal static ulong Hash(ulong h, in LairShip s) =>
            SimHash.Mix(SimHash.Mix(SimHash.Mix(SimHash.Mix(h, ((ulong)(uint)s.Lair << 32) | ((ulong)(uint)s.Slot << 8) | ((ulong)s.Role << 1) | (s.Fresh ? 1UL : 0UL)), SimHash.Bits(s.Target)),
                (SimHash.Bits(s.Heading) << 32) | SimHash.Bits(s.PrevHeading)), s.Seed ^ (ulong)(uint)s.Wait);

        internal static void State(in LairShip s, Json e) =>
            e.Add("lairShip", Json.Of(s.Role == LairRole.Boss ? "boss" : s.Role == LairRole.Escort ? "escort" : s.Role == LairRole.Spire ? "spire" : "drone")).Add("heading", SimHash.ToJson(s.Heading));
    }

    /// <summary>The bosses that were away when the game was loaded, on the player's ship: the lair and the unix second its boss died. The lairs of this system take theirs over when they are laid out (the second tick); the others wait here for the next save.</summary>
    public struct LairClock
    {
        public string[] Lairs;
        public long[] Died;

        internal static ulong Hash(ulong h, in LairClock c)
        {
            for (int i = 0; i < c.Lairs.Length; i++) h = SimHash.Mix(SimHash.Text(h, c.Lairs[i]), (ulong)c.Died[i]);
            return h;
        }
    }
}
