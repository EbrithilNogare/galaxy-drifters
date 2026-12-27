using System;
using GD.Core.Sim;
using GD.Data;

namespace GD.Features.Jump.Sim
{
    /// <summary>The jump drive (docs/design/05-energy-flight.md → Jumps between systems, 03-universe-zones.md → Hierarchy and jumps; decisions 2026-12-15, 2026-12-19): in the outer ring of a system (from <see cref="JumpTuning.RingStart"/> of
    /// the radius to the rim, Core's <see cref="Place"/>) an arc faces each neighbour (a <see cref="JumpGate"/>: centred on the direction the Map draws the line to it, in degrees from east toward north, north up). Inside one the player presses Jump (<see cref="Charge"/>: no pick, the arc says where), the drive charges for <see cref="JumpTuning.ChargeSeconds"/> and holds the helm (the ship brakes and faces the neighbour, Core's <see cref="Helm"/>), and a hit, leaving the arc or a second press cancels it; at the end one fuel cell
    /// (Core's <see cref="Cells"/>, the lab's store) is spent and <see cref="Done"/> says where to: the game is saved and built again in that system (App). The drive is the pilot's (<see cref="SaveData.JumpDrive"/>), owned once, in every ship. A pilot who was given the crossing and flies into the black hole of a system (<see cref="JumpHole"/>, from data/systems.json "hole") and has said Cross to the question the hole asks once per approach (<see cref="Confirm"/>, in a ring <see cref="JumpTuning.WarnFactor"/> radii wide) is carried for <see cref="JumpTuning.CrossSeconds"/> by a crossing that nothing stops, then <see cref="Done"/> (value <see cref="Hole"/>) names the hole's system.
    /// Which systems border this one is not this feature's to know (the star map and the systems are other features' data): the game's composition root gives the gates (App/Sim Travel). Its lines in App/Sim/FeatureList.cs are <see cref="Topics"/>
    /// and <see cref="Systems"/>; its View is JumpView.</summary>
    public static class JumpFeature
    {
        /// <summary>Press Jump: <c>jump.charge</c>, entity = the ship. Starts the charge when the drive is owned, the ship is in an arc and a cell is in the store; while charging it cancels.</summary>
        public const string Charge = "jump.charge";
        /// <summary>The player's answer to "Hole ahead: cross?" (the ship is in the warning ring of the black hole): <c>jump.confirmcross</c> arms the crossing for this approach, <c>jump.notnow</c> closes the question and arms nothing. Only an armed ship that flies into the hole crosses; the arm ends when the ship leaves the ring.</summary>
        public const string Confirm = "jump.confirmcross", NotNow = "jump.notnow";
        /// <summary>The same answer for the hole's way on (<see cref="JumpHole.On"/>), for a pilot who owns its technology and a fuel cell.</summary>
        public const string ConfirmOn = "jump.confirmon";
        /// <summary>The skill Earth and back (<see cref="BigPerk.EarthJump"/>): <c>jump.earth</c> starts the charge of a jump to Earth from anywhere, and at Earth of the one back to where that began (<see cref="JumpSystem.FarTarget"/>).</summary>
        public const string Earth = "jump.earth";
        /// <summary>Debug tool (the Debug menu's "Jump drive"): <c>debug.jumpdrive</c> gives the ship's pilot the drive.</summary>
        public const string DebugGrant = "debug.jumpdrive";
        /// <summary>A jump is done: entity = the ship, point = the direction of its arc from the star, value = the gate's index (<see cref="TargetOf"/> names the system). One cell is spent.</summary>
        public const string Done = "jump.done";
        /// <summary>A charge began: entity = the ship, value = the gate's index.</summary>
        public const string Charging = "jump.charging";
        /// <summary>A press did nothing, or a charge stopped: entity = the ship, value = why (<see cref="NoDrive"/> ...).</summary>
        public const string Refused = "jump.refused";

        /// <summary>Why a press did nothing or a charge stopped (the words: <see cref="JumpTuning.Reason"/>).</summary>
        public const int NoDrive = 1, NoArc = 2, NoCell = 3, WasHit = 4, LeftArc = 5, Stopped = 6, NoCrossing = 7, NoConfirm = 8;
        /// <summary>The value of a <see cref="Charging"/> and <see cref="Done"/> event of a black-hole crossing (no arc: a gate's index is never below 0).</summary>
        public const int Hole = -1;
        /// <summary>The same for a crossing by the hole's way on (<see cref="JumpHole.On"/>).</summary>
        public const int HoleOn = -3;
        /// <summary>Whether a <see cref="Charging"/> or <see cref="Done"/> event is a black-hole crossing, whichever way.</summary>
        public static bool Crossing(in Event e) => (int)e.Value == Hole || (int)e.Value == HoleOn;
        /// <summary>The value of a <see cref="Charging"/> and <see cref="Done"/> event of a jump to Earth or back from it.</summary>
        public const int Far = -2;

        public static Topic[] Topics() => new Topic[] { JumpTuning.Topic() };

        /// <summary>The system that gives the drive (<see cref="JumpTuning.GiveEvents"/>), which must run AFTER the feature that says those events: events live for one tick (the Sim clears them as a step begins) and the
        /// Jump system runs before Missions, so it would never see the one Missions emits in the tick a mission ends. Its own line in App/Sim/FeatureList.cs, after Missions; a game without that feature (or without this one) is whole.
        /// It runs in the same tick as the mission's end, so a save made right after that tick holds the drive (<see cref="SaveData.JumpDrive"/>); a loaded game gets the event again in its first tick (Missions says it for every mission done).</summary>
        public static ISystem[] Gift(DataSet data) => new ISystem[] { new JumpGiftSystem(data) };

        /// <param name="gates">The arcs of the system this Sim lays out (none: no neighbour the game has).</param>
        /// <param name="uncharted">Its neighbours on the map that no arc leads to yet (the Map card says so).</param>
        /// <param name="far">Which system this is and which one is Earth's (none: no skill jumps).</param>
        /// <param name="hole">The black hole in the middle of this system (none: nothing to cross).</param>
        public static ISystem[] Systems(DataSet data, JumpGate[] gates, string[] uncharted = null, JumpHole hole = default, JumpFar far = default) => new ISystem[] { new JumpSystem(data, gates, uncharted, hole, far) };

        /// <summary>The jump system of a Sim, or null when the game has no jumps.</summary>
        public static JumpSystem Of(Simulation sim)
        {
            foreach (var s in sim.Systems) if (s is JumpSystem j) return j;
            return null;
        }

        /// <summary>The drive of a ship, or null when nothing ever touched it (no drive, never pressed).</summary>
        public static JumpDrive? StateOf(World world, int ship)
        {
            var store = world.Find<JumpDrive>();
            return store != null && store.Has(ship) ? store.Get(ship) : (JumpDrive?)null;
        }

        /// <summary>The system a <see cref="Done"/> event leads to (a crossing: the hole's), or null.</summary>
        public static string TargetOf(Simulation sim, in Event done)
        {
            if (done.Type == Done && (int)done.Value == Hole) return Of(sim)?.Hole.Target;
            if (done.Type == Done && (int)done.Value == HoleOn) return Of(sim)?.Hole.On.Target;
            if (done.Type == Done && (int)done.Value == Far) return Of(sim)?.FarTarget(sim.World, done.Entity);
            var gates = Of(sim)?.Gates;
            var i = (int)done.Value;
            return done.Type == Done && gates != null && i >= 0 && i < gates.Length ? gates[i].Target : null;
        }

        /// <summary>The unit vector from the star toward <paramref name="degrees"/> (from east toward north; the Sim's y is north).</summary>
        public static Vec2 Direction(double degrees)
        {
            var a = degrees * Math.PI / 180.0;
            return new Vec2((float)Math.Cos(a), (float)Math.Sin(a));
        }

        /// <summary>Where a jump through an arc centred on <paramref name="degrees"/> arrives in the next system: in its arc that faces back (the same line on the map, the other way: + 180°), <see cref="JumpTuning.Arrive"/> of its radius from its star.</summary>
        public static Vec2 Arrival(JumpTuning t, Vec2 middle, float radius, double degrees) => middle + Direction(degrees + 180.0) * (t.Arrive * radius);

        /// <summary>The point of a gate's arc a ship at <paramref name="pos"/> flies to: the nearest one whose straight way keeps a fifth of the system's radius off the star, else the one that keeps the most.
        /// It stays 5 degrees inside the arc and half way across the ring.</summary>
        public static Vec2 CourseTo(JumpTuning t, in JumpGate gate, in Place place, Vec2 pos)
        {
            const int steps = 24;
            const float clear = .2f;
            double half = Math.Max(0.0, t.ArcDegrees / 2.0 - 5.0);
            var from = pos - place.Middle;
            Vec2 best = default;
            float bestFar = 0f, bestOff = -1f;
            for (var i = 0; i <= steps; i++)
            {
                var to = Direction(gate.Degrees + half * (2.0 * i / steps - 1.0)) * ((t.RingStart + 1f) / 2f * place.Radius);
                var way = to - from;
                var far = way.Length;
                var at = far > 0f ? Math.Max(0f, Math.Min(1f, -(from.X * way.X + from.Y * way.Y) / (far * far))) : 0f;
                var off = Math.Min((from + way * at).Length, clear * place.Radius);   // how near the star the way comes, no more than what is enough
                if (bestOff >= 0f && (off < bestOff || (off == bestOff && far >= bestFar))) continue;
                best = to; bestFar = far; bestOff = off;
            }
            return place.Middle + best;
        }

        /// <summary>The point of a gate's arc nearest to <paramref name="pos"/> (by distance from the star and by direction), <paramref name="cells"/> inside the ring and <paramref name="degrees"/> inside the arc; <paramref name="pos"/> itself when it is there already.</summary>
        public static Vec2 Within(JumpTuning t, in JumpGate gate, in Place place, Vec2 pos, float cells, float degrees)
        {
            var off = pos - place.Middle;
            var far = off.Length;
            var angle = Math.Atan2(off.Y, off.X) * 180.0 / Math.PI;
            var half = t.ArcDegrees / 2.0 - degrees;
            var turn = Between(angle, gate.Degrees);
            var to = Math.Max(t.RingStart * place.Radius + cells, Math.Min(place.Radius - cells, far));
            if (to == far && Math.Abs(turn) <= half) return pos;
            return place.Middle + Direction(gate.Degrees + Math.Max(-half, Math.Min(half, turn))) * to;
        }

        /// <summary>The angle between two directions in degrees, -180 to 180.</summary>
        public static double Between(double a, double b)
        {
            var diff = a - b;
            return diff - 360.0 * Math.Floor((diff + 180.0) / 360.0);
        }

        /// <summary>The gate whose arc holds <paramref name="pos"/> (an index of <paramref name="gates"/>), or -1: outside the jump ring, between arcs, or a system with no circle.</summary>
        public static int GateAt(JumpTuning t, JumpGate[] gates, in Place place, Vec2 pos)
        {
            if (gates == null || gates.Length == 0 || !(place.Radius > 0f)) return -1;
            var off = pos - place.Middle;
            var d = off.Length;
            if (d < t.RingStart * place.Radius || d > place.Radius) return -1;
            var angle = Math.Atan2(off.Y, off.X) * 180.0 / Math.PI;
            for (int i = 0; i < gates.Length; i++)
            {
                if (Math.Abs(Between(angle, gates[i].Degrees)) <= t.ArcDegrees / 2.0) return i;
            }
            return -1;
        }
    }

    /// <summary>An arc of the jump ring: the system it leads to (an id of data/systems.json), its name as the map says it, and where its middle faces: the direction of the map's line to it, degrees from east toward north (0 to 360).</summary>
    public readonly struct JumpGate
    {
        public readonly string Target, Name;
        public readonly float Degrees;
        /// <summary>The Lode a jump through it costs beside the cell (0: none).</summary>
        public readonly int Toll;

        public JumpGate(string target, string name, double degrees, int toll = 0)
        {
            if (toll < 0) throw new ArgumentOutOfRangeException(nameof(toll), $"the toll of a jump arc must be 0 or more, not {toll}");
            if (!(Math.Abs(degrees) < 1e6)) throw new ArgumentOutOfRangeException(nameof(degrees), $"the direction of a jump arc must be a number of degrees, not {degrees}");
            Target = target; Name = name; Toll = toll; Degrees = (float)(degrees - 360.0 * Math.Floor(degrees / 360.0));
        }
    }

    /// <summary>The black hole of the system this Sim lays out (docs/design/05-energy-flight.md → Jumps between systems): where its middle is on the plane, how far from it a ship is in it (cells), the system it leads to (an id of data/systems.json) and its name as the map says it.
    /// A default one (radius 0) is no hole.</summary>
    public readonly struct JumpHole
    {
        public readonly Vec2 Middle;
        public readonly float Radius;
        public readonly string Target, Name;
        /// <summary>Crossing it costs no fuel cell.</summary>
        public readonly bool Free;
        /// <summary>The second way, on to the next galaxy (a default one: none).</summary>
        public readonly JumpOn On;

        public JumpHole(Vec2 middle, float radius, string target, string name, bool free = false, JumpOn on = default) { Middle = middle; Radius = radius; Target = target; Name = name; Free = free; On = on; }

        public bool Exists => Radius > 0f;
        public bool Holds(Vec2 pos) => Exists && (pos - Middle).Length <= Radius;
        /// <summary>Whether <paramref name="pos"/> is within <paramref name="radius"/> of the middle (the warning ring is a wider one than the hole).</summary>
        public bool Within(Vec2 pos, float radius) => Exists && (pos - Middle).Length <= radius;
    }

    /// <summary>A black hole's way on: the system it leads to, its name and the technology a pilot needs for it. It costs a fuel cell.</summary>
    public readonly struct JumpOn
    {
        public readonly string Target, Name, Technology;

        public JumpOn(string target, string name, string technology) { Target = target; Name = name; Technology = technology; }
    }

    /// <summary>What the skill Earth and back needs to know (the composition root tells it): the system this Sim lays out, Earth's, and the name of a system the game can lay out (null: it cannot). A default one is none.</summary>
    public readonly struct JumpFar
    {
        public readonly string Here, Earth;
        readonly Func<string, string> name;
        readonly Func<string, int> toll;

        public JumpFar(string here, string earth, Func<string, string> name, Func<string, int> toll = null) { Here = here; Earth = earth; this.name = name; this.toll = toll; }

        /// <summary>The Lode a jump from here to that system costs beside the cell.</summary>
        public int TollTo(string system) => string.IsNullOrEmpty(system) || toll == null ? 0 : toll(system);

        public string NameOf(string system) => string.IsNullOrEmpty(system) ? null : name?.Invoke(system);
    }

    /// <summary>A ship's jump drive: whether its pilot owns it (saved), the charge running (ticks done, toward which gate), and for the View the refusals so far with the last reason and the jumps done in this game (not saved).
    /// A ship nothing touched has none, and the default hashes as nothing.</summary>
    public struct JumpDrive
    {
        public bool Owned, Charging;
        /// <summary>The pilot may cross black holes (not saved: the mission that gives it is, and says so again in the first tick of a loaded game), the ship's middle was inside the hole last tick, and the charge running is a crossing.</summary>
        public bool Crosses, Inside, Holing;
        /// <summary>The black hole's question (not saved, per approach: they end when the ship leaves the warning ring): it is open, it was asked, the pilot agreed to cross.</summary>
        public bool Asking, Asked, Armed;
        /// <summary>The pilot chose the hole's way on (<see cref="JumpHole.On"/>), not the first one.</summary>
        public bool On;
        public int Charge, Gate, Notices, Notice, Jumps;
        /// <summary>The charge running is a jump to Earth or back; and (saved) where the last one to Earth began: the way back.</summary>
        public bool Far;
        public string Back;
        public Vec2 BackAt;
        /// <summary>The toll the last jump done in this game asked, in Lode, and what the pilot had for it (not saved).</summary>
        public int Toll, Paid;

        public readonly bool IsDefault => Toll == 0 && Paid == 0 && !Owned && !Charging && !Crosses && !Inside && !Holing && !Asking && !Asked && !Armed && !On && Charge == 0 && Gate == 0 && Notices == 0 && Notice == 0 && Jumps == 0 && !Far && Back == null;

        internal static ulong Hash(ulong h, in JumpDrive d)
        {
            if (d.IsDefault) return h;
            h = SimHash.Mix(h, 0x4A554D50ul);
            h = SimHash.Mix(SimHash.Mix(h, (d.Owned ? 1ul : 0ul) | (d.Charging ? 2ul : 0ul) | (d.Crosses ? 4ul : 0ul) | (d.Inside ? 8ul : 0ul) | (d.Holing ? 16ul : 0ul) | (d.Asking ? 32ul : 0ul) | (d.Asked ? 64ul : 0ul) | (d.Armed ? 128ul : 0ul) | (d.On ? 256ul : 0ul)), ((ulong)(uint)d.Charge << 32) | (uint)d.Gate);
            if (d.Far) h = SimHash.Mix(h, 0x464152ul);
            if (d.Toll != 0) h = SimHash.Mix(h, ((ulong)(uint)d.Toll << 32) | (uint)d.Paid);
            if (d.Back != null) h = SimHash.Mix(SimHash.Text(h, d.Back), (SimHash.Bits(d.BackAt.X) << 32) | SimHash.Bits(d.BackAt.Y));
            return SimHash.Mix(SimHash.Mix(h, ((ulong)(uint)d.Notices << 32) | (uint)d.Notice), (ulong)(uint)d.Jumps);
        }

        internal static void State(in JumpDrive d, Json e) => e.Add("jump", Json.Obj().Add("owned", Json.Of(d.Owned)).Add("charging", Json.Of(d.Charging)).Add("crosses", Json.Of(d.Crosses)).Add("holing", Json.Of(d.Holing)).Add("asking", Json.Of(d.Asking)).Add("armed", Json.Of(d.Armed)).Add("charge", Json.Of(d.Charge))
            .Add("gate", Json.Of(d.Gate)).Add("notice", Json.Of(d.Notice)).Add("jumps", Json.Of(d.Jumps)).Add("toll", Json.Of(d.Toll)).Add("paid", Json.Of(d.Paid)).Add("back", Json.Of(d.Back ?? "")));
    }
}
