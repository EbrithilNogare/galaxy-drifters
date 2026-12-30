using GD.Core.Sim;
using GD.Data;

namespace GD.Features.Rim.Sim
{
    /// <summary>The soft border of a system, data/rim.json (one entry, "default"; docs/design/03-universe-zones.md → The rim). Beyond the circle of the system (Core's <see cref="Place"/>) stray asteroids fall on the ship:
    /// a rock every <see cref="HitEvery"/> seconds, each flying in for <see cref="FlightSeconds"/> from up to <see cref="SpreadDegrees"/> either side of straight out from the star, at most <see cref="MaxRocks"/> at once.
    /// A rock does as much as the storm does in <see cref="HitEvery"/> seconds, and the storm does a share of the ship's own points (its hull plus its fitted shield, so a big ship has the same proportional fate): percent of those
    /// points a second = <see cref="PctBase"/> + <see cref="PctPerCell"/> × how many cells beyond the rim (decisions 2026-12-19: by distance, not by time out and not by a share of the radius, so a wider system does not change it). The rim starts <see cref="Edge"/> cells past the circle (a dead zone:
    /// the point Core's <see cref="Place.Inside"/> gives for a spot outside is on the circle, and a float bit either way must not count as beyond it). Back inside, the count of seconds outside (it only delays the first rock of a fresh crossing) runs back to 0 after <see cref="GraceSeconds"/>. <see cref="WarnCells"/> (cells inside the rim, so a wider system has the same warning) is where the View starts to warn.
    /// <see cref="Look"/> is for the View only.</summary>
    public sealed class RimTuning : IEntry
    {
        public const string Default = "default";

        public string Id { get; }
        public float WarnCells { get; }
        public float GraceSeconds { get; }
        public float HitEvery { get; }
        public float FlightSeconds { get; }
        public float SpreadDegrees { get; }
        public int MaxRocks { get; }
        public float PctBase { get; }
        public float PctPerCell { get; }
        public float Edge { get; }
        /// <summary>How far past the rim a flight counts as far out (<see cref="RimFeature.Survived"/>), in cells.</summary>
        public float FarCells { get; }
        /// <summary>A step no engine makes in a tick (cells): the ship was put somewhere else (lost, called home), it did not fly back.</summary>
        public const float Leap = 5f;
        public RimLook Look { get; }

        public RimTuning(Fields f)
        {
            Id = f.String("id");
            WarnCells = Range(f, "warnCells", 1f, 500f); GraceSeconds = Range(f, "graceSeconds", 0f, 120f); HitEvery = Range(f, "hitEvery", 0.1f, 10f);
            FlightSeconds = Range(f, "flightSeconds", 0.1f, 5f); SpreadDegrees = Range(f, "spreadDegrees", 0f, 180f);
            MaxRocks = f.Int("maxRocks");
            if (MaxRocks < 1 || MaxRocks > MostRocks) throw f.Bad("maxRocks", $"is {MaxRocks}, must be 1 to {MostRocks}");
            if (MaxRocks * HitEvery < FlightSeconds) throw f.Bad("maxRocks", $"is {MaxRocks}: too few for a rock every {HitEvery} s that flies {FlightSeconds} s");
            PctBase = Range(f, "pctBase", 0f, 100f); PctPerCell = Range(f, "pctPerCell", 0f, 100f); Edge = Range(f, "edge", 0f, 10f); FarCells = Range(f, "farCells", 1f, 1000f);
            Look = f.Object("look", l => new RimLook(l));
        }

        /// <summary>The most rocks in the air at once (the size of the array a ship's storm keeps).</summary>
        public const int MostRocks = 16;

        static float Range(Fields f, string name, float min, float max)
        {
            var v = f.Float(name);
            return v >= min && v <= max ? v : throw f.Bad(name, $"is {v}, must be {min} to {max}");
        }

        /// <summary>The damage a second of the storm does to a ship of <paramref name="points"/> (hull plus shield) that has been outside for <paramref name="secondsOut"/> and is <paramref name="beyond"/> of the radius past the rim.</summary>
        public float Dps(float points, float cellsBeyond) => points * (PctBase + PctPerCell * cellsBeyond) / 100f;

        public static Topic<RimTuning> Topic() => new Topic<RimTuning>("rim", f => new RimTuning(f));

        public static RimTuning Of(DataSet data)
        {
            foreach (var e in data.Get(Topic())) if (e.Id == Default) return e;
            throw new DataException(new[] { $"rim.json: no entry \"{Default}\"" });
        }
    }

    /// <summary>How the storm looks (the <c>look</c> of data/rim.json; only the View reads it): a rock starts <see cref="Launch"/> cells from the ship, is <see cref="RockSize"/> cells across, drags a streak
    /// <see cref="Trail"/> cells long, and bursts into <see cref="Chips"/> chips over <see cref="BurstSeconds"/>. The drifting field beyond the rim: one candidate rock in each square of <see cref="FieldCell"/> cells,
    /// at most <see cref="FieldPool"/> drawn (those within <see cref="FieldReach"/> cells of the ship), none at the rim and a square holds one with the chance <see cref="FieldMax"/> from <see cref="FieldFull"/> cells beyond it; up to
    /// <see cref="FieldSize"/> cells across, wandering <see cref="FieldDrift"/> cells in a loop of <see cref="FieldPeriod"/> seconds. Colours are #rrggbb.</summary>
    public sealed class RimLook
    {
        public float Launch { get; }
        public float RockSize { get; }
        public float Trail { get; }
        public float BurstSeconds { get; }
        public int Chips { get; }
        public float FieldCell { get; }
        public int FieldPool { get; }
        public float FieldReach { get; }
        public float FieldFull { get; }
        public float FieldMax { get; }
        public float FieldSize { get; }
        public float FieldDrift { get; }
        public float FieldPeriod { get; }
        public string Shield { get; }
        public string Hull { get; }
        public string Rock { get; }

        public RimLook(Fields f)
        {
            Launch = Range(f, "launch", 5f, 200f); RockSize = Range(f, "rockSize", 0.2f, 20f); Trail = Range(f, "trail", 0f, 60f); BurstSeconds = Range(f, "burstSeconds", 0.1f, 5f);
            Chips = f.Int("chips");
            if (Chips < 0 || Chips > 32) throw f.Bad("chips", $"is {Chips}, must be 0 to 32");
            FieldCell = Range(f, "fieldCell", 2f, 100f); FieldReach = Range(f, "fieldReach", 10f, 300f); FieldFull = Range(f, "fieldFull", 1f, 500f); FieldMax = Range(f, "fieldMax", 0f, 1f);
            FieldPool = f.Int("fieldPool");
            if (FieldPool < 0 || FieldPool > 256) throw f.Bad("fieldPool", $"is {FieldPool}, must be 0 to 256");
            FieldSize = Range(f, "fieldSize", 0.2f, 40f); FieldDrift = Range(f, "fieldDrift", 0f, 30f); FieldPeriod = Range(f, "fieldPeriod", 1f, 600f);
            Shield = Colour(f, "shield"); Hull = Colour(f, "hull"); Rock = Colour(f, "rock");
        }

        static float Range(Fields f, string name, float min, float max)
        {
            var v = f.Float(name);
            return v >= min && v <= max ? v : throw f.Bad(name, $"is {v}, must be {min} to {max}");
        }

        static string Colour(Fields f, string name)
        {
            var c = f.String(name);
            return c.Length == 7 && c[0] == '#' ? c : throw f.Bad(name, $"is \"{c}\", must be #rrggbb");
        }
    }
}
