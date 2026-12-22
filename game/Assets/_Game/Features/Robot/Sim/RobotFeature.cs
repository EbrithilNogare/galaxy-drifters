using GD.Core.Sim;
using GD.Data;

namespace GD.Features.Robot.Sim
{
    /// <summary>The mining robot (docs/design/08-progress.md → Skills, the big Mining skill): a module that comes with the skill. While it is on (it is, until the player switches it off) its robot flies out to
    /// the nearest rock round the ship, takes the ore into the hold as the ship itself would (Core's <see cref="Pickups.Reached"/>) and goes on to the next; with none in reach, or a full hold, it comes home.
    /// Rocks only, never wrecks. Not saved: a loaded game starts with it on.</summary>
    public static class RobotFeature
    {
        /// <summary>The player's order: off, or on again.</summary>
        public const string Switch = "robot.switch";

        public static Topic[] Topics() => new Topic[] { RobotTuning.Topic() };

        public static ISystem[] Systems(DataSet data) => new ISystem[] { new RobotSystem(data) };

        /// <summary>The ship has a robot it may use: the module fitted and the skill known.</summary>
        public static bool Has(World world, int ship) => Perks.Has(world, ship, BigPerk.Robot) && world.Stats.Has(ship) && world.Stats.Get(ship).Robot > 0f;
    }

    /// <summary>What the robot does now.</summary>
    public enum RobotDoes { Docked, FliesOut, Grabs, FliesHome }

    /// <summary>A ship's mining robot: where it is and what it is after.</summary>
    public struct MiningBot
    {
        public bool Off;
        public RobotDoes Does;
        public Vec2 Pos, Before;
        /// <summary>The rock it flies to or breaks up.</summary>
        public int Target;
        /// <summary>The ticks the break-up still takes.</summary>
        public int Left;
        /// <summary>A rock that gave nothing (nobody may take it): it is left alone.</summary>
        public int Skip;

        internal static ulong Hash(ulong h, in MiningBot b)
        {
            h = SimHash.Mix(SimHash.Mix(h, ((ulong)(uint)b.Target << 8) | ((ulong)b.Does << 1) | (b.Off ? 1ul : 0ul)), ((ulong)(uint)b.Skip << 32) | (uint)b.Left);
            return SimHash.Mix(h, (SimHash.Bits(b.Pos.X) << 32) | SimHash.Bits(b.Pos.Y));
        }

        internal static void State(in MiningBot b, Json e) => e.Add("robot", Json.Of(b.Off ? "off" : b.Does.ToString()));
    }

    /// <summary>data/robot.json: how far from the ship it looks for rocks (cells) and how fast it flies (cells per second; faster than its ship when that flies away).</summary>
    public sealed class RobotTuning : IEntry
    {
        public string Id { get; }
        public float Reach { get; }
        public float Speed { get; }

        public RobotTuning(Fields f)
        {
            Id = f.String("id"); Reach = f.Float("reach"); Speed = f.Float("speed");
            if (!(Reach >= 5 && Reach <= 300)) throw f.Bad("reach", $"is {Reach}, must be 5 to 300 cells");
            if (!(Speed >= 1 && Speed <= 200)) throw f.Bad("speed", $"is {Speed}, must be 1 to 200 cells per second");
        }

        public static Topic<RobotTuning> Topic() => new Topic<RobotTuning>("robot", f => new RobotTuning(f));

        public static RobotTuning Of(DataSet data)
        {
            foreach (var e in data.Get(Topic())) if (e.Id == "default") return e;
            throw new DataException(new[] { "robot.json: no entry \"default\"" });
        }
    }
}
