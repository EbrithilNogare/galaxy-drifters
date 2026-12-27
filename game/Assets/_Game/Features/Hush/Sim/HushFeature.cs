using GD.Core.Sim;
using GD.Data;

namespace GD.Features.Hush.Sim
{
    /// <summary>The burned-out stars and the Hush that swarm out of them (docs/design/03-universe-zones.md → The Hollow; data/hush.json, one entry per system, hushtuning.json): on a timer one star wakes, warns, sends its swarm out to look for the player, and takes it back.
    /// It makes and flies the ships; how they fight, hide, find a ship and fall apart is their foe's entry in data/foes.json (Combat), and the two meet only in Core: <see cref="Npc"/>, <see cref="Cloaked"/>, <see cref="ShipEvents.FellApart"/>.
    /// Its lines in App/Sim/FeatureList.cs are <see cref="Topics"/> and <see cref="Systems"/>; its View is HushView. Nothing of it is saved: a game loaded beside a star begins with the quiet time of an arrival.</summary>
    public static class HushFeature
    {
        /// <summary>In the first tick, for each star: point = its middle, value = how far round it the good ore lies, cells. An ore field may keep rocks there (data/orefield.json sites).</summary>
        public const string Star = "hush.star";
        /// <summary>A star begins to wake, its swarm comes out, the swarm turns home, the last of it is gone: entity = the swarm, other = the star's place in <see cref="HushPlan.Stars"/> plus one, point = the star.</summary>
        public const string Waking = "hush.waking", Out = "hush.out", Home = "hush.home", Gone = "hush.gone";

        public static Topic[] Topics() => new Topic[] { HushPlan.Topic(), HushTuning.Topic() };

        /// <summary>After whoever fights (a lost ship ends the swarm in the same tick) and Sol (whose ships keep their numbers), before Mining, which lays its rocks round the stars.</summary>
        public static ISystem[] Systems(DataSet data, string system, bool scenery = true) => new ISystem[] { new HushSystem(data, scenery ? system : null) };

        /// <summary>The burned-out stars of a system, or null.</summary>
        public static HushPlan Of(DataSet data, string system)
        {
            foreach (var p in data.Get(HushPlan.Topic())) if (p.System == system) return p;
            return null;
        }
    }

    public enum HushPhase : byte
    {
        /// <summary>Nobody is out.</summary>
        Calm,
        /// <summary>One star's cracks brighten.</summary>
        Waking,
        /// <summary>Its swarm looks for the player.</summary>
        Out,
        /// <summary>They fly back into the nearest star.</summary>
        Home
    }

    /// <summary>The swarm of a system now, on an entity of its own with no body: what it does, for how many more ticks, which star it came from and who of it is out.</summary>
    public struct HushSwarm
    {
        public string Id;
        public HushPhase Phase;
        /// <summary>Ticks this phase lasts still (<see cref="HushPhase.Home"/>: until those nobody sees are gone too).</summary>
        public int Left;
        /// <summary>The star that wakes or woke last, its place in <see cref="HushPlan.Stars"/>.</summary>
        public int Star;
        /// <summary>How many swarms have come out so far.</summary>
        public int Swarms;
        /// <summary>The entity of each ship out (0: not out yet, or gone home), and how many still wait inside the star.</summary>
        public int[] Members;
        public int Inside;

        public readonly int Alive { get { var n = 0; foreach (var m in Members) if (m != 0) n++; return n; } }

        internal static ulong Hash(ulong h, in HushSwarm s)
        {
            h = SimHash.Mix(SimHash.Mix(SimHash.Text(h, s.Id), ((ulong)(uint)s.Left << 8) | (byte)s.Phase), ((ulong)(uint)s.Swarms << 32) | ((ulong)(uint)s.Star << 16) | (uint)s.Inside);
            foreach (var m in s.Members) h = SimHash.Mix(h, (uint)m);
            return h;
        }

        internal static void State(in HushSwarm s, Json e) =>
            e.Add("hush", Json.Of(s.Id)).Add("phase", Json.Of(s.Phase == HushPhase.Calm ? "calm" : s.Phase == HushPhase.Waking ? "waking" : s.Phase == HushPhase.Out ? "out" : "home")).Add("left", Json.Of(s.Left)).Add("star", Json.Of(s.Star))
                .Add("swarms", Json.Of(s.Swarms)).Add("out", Json.Of(s.Alive));
    }

    /// <summary>One of the swarm (beside Core's <see cref="Body"/> and <see cref="Npc"/>): what kind (its place in <see cref="HushPlan.Members"/>), where it searches next, and where its nose points (radians from east toward north, and one tick earlier, for the View to blend).</summary>
    public struct HushShip
    {
        public int Kind, Slot;
        /// <summary>It has not yet left the star it came out of.</summary>
        public bool Coming;
        public Vec2 Target;
        public float Heading, PrevHeading;
        public ulong Seed;

        internal static ulong Hash(ulong h, in HushShip s) =>
            SimHash.Mix(SimHash.Mix(SimHash.Mix(SimHash.Mix(h, ((ulong)(uint)s.Kind << 32) | ((ulong)(uint)s.Slot << 1) | (s.Coming ? 1UL : 0UL)), SimHash.Bits(s.Target)), (SimHash.Bits(s.Heading) << 32) | SimHash.Bits(s.PrevHeading)), s.Seed);

        internal static void State(in HushShip s, Json e) => e.Add("hushShip", Json.Of(s.Slot)).Add("heading", SimHash.ToJson(s.Heading));
    }
}
