using GD.Core.Sim;
using GD.Data;

namespace GD.Features.Combat.Sim
{
    /// <summary>How a laser beam and its impact look, data/beam.json (one entry, "default"; docs/design/04-combat-death.md → Weapons). Only the View reads it (the Sim's own numbers for a beam are in
    /// <see cref="CombatTuning"/>). Colours are #rrggbb; lengths are cells, times seconds, rates per second per beam. A beam is a thin bright <c>core</c> (the beam's colour mixed
    /// <c>coreShare</c> of the way to white) inside a soft glow, both flickering a little; it swells in over <c>startSeconds</c>.
    /// A hit that lands on the shield rings the shield (a patch of cells every <c>shieldRefreshSeconds</c>, a flare at the point, cyan sparks); one that lands on the hull burns it (orange sparks, a pale flash
    /// every <c>hullFlashSeconds</c>, small bits of debris).</summary>
    public sealed class BeamLook : IEntry
    {
        public const string Default = "default";

        public string Id { get; }
        public string Yours { get; }
        public string Theirs { get; }
        public string Core { get; }
        public float CoreShare { get; }
        public float GlowWidth { get; }
        public float CoreWidth { get; }
        public float FlickerHz { get; }
        public float FlickerDepth { get; }
        public float StartSeconds { get; }
        /// <summary>A beam with more than its normal damage, in steps: from how many times the damage on, how many times as wide it is and its colour.</summary>
        public float[] BoostTimes { get; }
        public float[] BoostWidths { get; }
        public string[] BoostColors { get; }
        public string Shield { get; }
        public float ShieldRefreshSeconds { get; }
        public float ShieldFlare { get; }
        public Burst ShieldSparks { get; }
        /// <summary>The lit cap of the shield ball on a hit: the cosine of its half angle (lower = a larger cap), how bright its hexagon lines are, how much the cells between them fill (0 to 1),
        /// and how bright the bubble's whole outline shows while the patch lasts.</summary>
        public float ShieldCap { get; }
        public float ShieldPatch { get; }
        public float ShieldFill { get; }
        public float ShieldRim { get; }
        public string Hull { get; }
        public string HullFlash { get; }
        public float HullFlare { get; }
        public float HullFlashSeconds { get; }
        public Burst HullSparks { get; }
        public string Debris { get; }
        /// <summary>The colour of the marker round a clicked ship, by who it is (decisions 2026-12-13): neutral (passive), hostile, and fighting you (you fire at it or it at you). An ally's green is the GUI's (Palette.Ally).</summary>
        public string MarkNeutral { get; }
        public string MarkHostile { get; }
        public string MarkAttack { get; }
        public Burst DebrisBits { get; }
        /// <summary>Seconds the line "Weapons locked" stays at the top after a press on Fire was refused (a station's safe zone; docs/design/03-universe-zones.md → Stations); an Alert enemy's mark blinks <c>alertBlinkHz</c> times a second.</summary>
        public float LockedSeconds { get; }
        public float AlertBlinkHz { get; }

        /// <summary>A stream of small bits from the impact: how many a second, how long each lives, how fast it flies out and how big it is.</summary>
        public readonly struct Burst
        {
            public readonly float Rate, Life, Speed, Size;
            public Burst(float rate, float life, float speed, float size) { Rate = rate; Life = life; Speed = speed; Size = size; }
        }

        public BeamLook(Fields f)
        {
            Id = f.String("id");
            Yours = Colour(f, "yours"); Theirs = Colour(f, "theirs"); Core = Colour(f, "core"); Shield = Colour(f, "shield"); Hull = Colour(f, "hull"); HullFlash = Colour(f, "hullFlash"); Debris = Colour(f, "debris");
            MarkNeutral = Colour(f, "markNeutral"); MarkHostile = Colour(f, "markHostile"); MarkAttack = Colour(f, "markAttack");
            BoostTimes = f.Floats("boostTimes"); BoostWidths = f.Floats("boostWidths"); BoostColors = f.Strings("boostColors");
            if (BoostWidths.Length != BoostTimes.Length || BoostColors.Length != BoostTimes.Length) throw f.Bad("boostTimes", $"has {BoostTimes.Length} steps, boostWidths {BoostWidths.Length}, boostColors {BoostColors.Length}: must be as many");
            for (var i = 0; i < BoostTimes.Length; i++)
            {
                if (!(BoostTimes[i] > (i == 0 ? 1f : BoostTimes[i - 1]) && BoostTimes[i] <= 10f)) throw f.Bad("boostTimes", $"step {i} is {BoostTimes[i]}, must be above 1, above the one before and at most 10");
                if (!(BoostWidths[i] >= 1f && BoostWidths[i] <= 5f)) throw f.Bad("boostWidths", $"step {i} is {BoostWidths[i]}, must be 1 to 5");
                Hex(f, "boostColors", BoostColors[i]);
            }
            CoreShare = Range(f, "coreShare", 0, 1); GlowWidth = Range(f, "glowWidth", 0.1f, 20); CoreWidth = Range(f, "coreWidth", 0.05f, 10);
            FlickerHz = Range(f, "flickerHz", 0, 120); FlickerDepth = Range(f, "flickerDepth", 0, 1); StartSeconds = Range(f, "startSeconds", 0, 2);
            ShieldRefreshSeconds = Range(f, "shieldRefreshSeconds", 0.05f, 5); ShieldFlare = Range(f, "shieldFlare", 0, 30);
            ShieldCap = Range(f, "shieldCap", -0.9f, 0.95f); ShieldPatch = Range(f, "shieldPatch", 0, 4); ShieldFill = Range(f, "shieldFill", 0, 1); ShieldRim = Range(f, "shieldRim", 0, 4);
            HullFlare = Range(f, "hullFlare", 0, 30); HullFlashSeconds = Range(f, "hullFlashSeconds", 0.03f, 5);
            LockedSeconds = Range(f, "lockedSeconds", 0.2f, 30); AlertBlinkHz = Range(f, "alertBlinkHz", 0, 30);
            ShieldSparks = Bits(f, "shieldSpark"); HullSparks = Bits(f, "hullSpark"); DebrisBits = Bits(f, "debris");
            if (CoreWidth > GlowWidth) throw f.Bad("coreWidth", $"is {CoreWidth}, wider than glowWidth {GlowWidth}");
        }

        static Burst Bits(Fields f, string name) =>
            new Burst(Range(f, name + "Rate", 0, 300), Range(f, name + "Life", 0.05f, 5), Range(f, name + "Speed", 0, 60), Range(f, name + "Size", 0.05f, 5));

        static string Colour(Fields f, string name) => Hex(f, name, f.String(name));

        static string Hex(Fields f, string name, string c)
        {
            if (c.Length != 7 || c[0] != '#') throw f.Bad(name, $"is \"{c}\", must be #rrggbb");
            foreach (var ch in c.Substring(1)) if (!System.Uri.IsHexDigit(ch)) throw f.Bad(name, $"is \"{c}\", must be #rrggbb");
            return c;
        }

        static float Range(Fields f, string name, float min, float max)
        {
            var v = f.Float(name);
            return v >= min && v <= max ? v : throw f.Bad(name, $"is {v}, must be {min} to {max}");
        }

        public static Topic<BeamLook> Topic() => new Topic<BeamLook>("beam", f => new BeamLook(f));

        public static BeamLook Of(DataSet data)
        {
            foreach (var e in data.Get(Topic())) if (e.Id == Default) return e;
            throw new DataException(new[] { $"beam.json: no entry \"{Default}\"" });
        }
    }
}
