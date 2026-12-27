using GD.Core.Sim;
using GD.Data;

namespace GD.Features.Hush.Sim
{
    /// <summary>The burned-out stars of one system and what comes out of them, an entry of data/hush.json (docs/design/03-universe-zones.md → The Hollow). Places and lengths are cells, times seconds.</summary>
    public sealed class HushPlan : IEntry
    {
        public string Id { get; }
        public string System { get; }
        /// <summary>The model the stars are drawn as (an id under Art/Models).</summary>
        public string Model { get; }
        public BurntStar[] Stars { get; }
        /// <summary>The kinds of ships in one swarm.</summary>
        public HushMember[] Members { get; }
        /// <summary>How far round its star a swarm looks for a ship; who is further away is left alone.</summary>
        public float Reach { get; }
        /// <summary>How far round a star the good ore lies.</summary>
        public float Ore { get; }
        /// <summary>From the arrival to the first warning (at least 40: nobody is met at the door), the warning (at least 15), the search, and the calm after the last one is gone.</summary>
        public float FirstSeconds { get; }
        public float WarnSeconds { get; }
        public float HuntSeconds { get; }
        public float CalmSeconds { get; }

        public int Ships { get { var n = 0; foreach (var m in Members) n += m.Count; return n; } }

        public HushPlan(Fields f)
        {
            Id = f.String("id"); System = f.String("system"); Model = f.String("model");
            if (Model.Length == 0) throw f.Bad("model", $"is empty");
            Stars = f.Records("stars", s => new BurntStar(s));
            Members = f.Records("swarm", m => new HushMember(m));
            if (Stars.Length == 0) throw f.Bad("stars", $"is empty");
            if (Members.Length == 0 || Ships > 16) throw f.Bad("swarm", $"has {Ships} ships, must be 1 to 16");
            Reach = Range(f, "reach", 40f, 400f); Ore = Range(f, "ore", 20f, 200f);
            FirstSeconds = Range(f, "firstSeconds", 40f, 3600f); WarnSeconds = Range(f, "warnSeconds", 15f, 120f); HuntSeconds = Range(f, "huntSeconds", 10f, 600f); CalmSeconds = Range(f, "calmSeconds", 30f, 3600f);
            for (int i = 0; i < Stars.Length; i++)
                for (int j = 0; j < i; j++)
                    if ((Stars[i].At - Stars[j].At).Length < Reach) throw f.Bad("stars", $"\"{Stars[i].Name}\" and \"{Stars[j].Name}\" lie closer than the reach {Reach}: who flees one runs into the other");
        }

        /// <summary>The star nearest to a point.</summary>
        public int Nearest(Vec2 to)
        {
            var best = 0;
            for (int i = 1; i < Stars.Length; i++) if ((Stars[i].At - to).Length < (Stars[best].At - to).Length) best = i;
            return best;
        }

        internal static float Range(Fields f, string name, float min, float max)
        {
            var v = f.Float(name);
            return v >= min && v <= max ? v : throw f.Bad(name, $"is {v}, must be {min} to {max}");
        }

        internal static string Colour(Fields f, string name)
        {
            var c = f.String(name);
            return c.Length == 7 && c[0] == '#' && uint.TryParse(c.Substring(1), global::System.Globalization.NumberStyles.HexNumber, null, out _) ? c : throw f.Bad(name, $"is \"{c}\", must be #rrggbb");
        }

        public static Topic<HushPlan> Topic() => new Topic<HushPlan>("hush", f => new HushPlan(f));
    }

    /// <summary>A star that went out: its middle on the play plane, how many cells across it is drawn, and how far it is turned round the vertical (degrees), so that no two look alike.</summary>
    public sealed class BurntStar
    {
        public string Name { get; }
        public Vec2 At { get; }
        public float Cells { get; }
        public float Turn { get; }

        internal BurntStar(Fields f)
        {
            Name = f.String("name"); At = new Vec2(HushPlan.Range(f, "x", -100000f, 100000f), HushPlan.Range(f, "y", -100000f, 100000f));
            Cells = HushPlan.Range(f, "cells", 10f, 200f); Turn = HushPlan.Range(f, "turn", -40f, 40f);   // the model's torn side faces the camera
            if (Name.Length == 0 || Name.Length > 24) throw f.Bad("name", $"has {Name.Length} characters, must be 1 to 24");
        }
    }

    /// <summary>A kind of ship of a swarm: its foe (an id of data/foes.json), the class that foe flies (a test holds the two together), its model and how many there are.</summary>
    public sealed class HushMember
    {
        public string Foe { get; }
        public string Class { get; }
        public string Model { get; }
        public int Count { get; }

        internal HushMember(Fields f)
        {
            Foe = f.String("foe"); Class = f.String("class"); Model = f.String("model"); Count = f.Int("count");
            if (Foe.Length == 0) throw f.Bad("foe", $"is empty");
            if (Class.Length == 0) throw f.Bad("class", $"is empty");
            if (Model.Length == 0) throw f.Bad("model", $"is empty");
            if (Count < 1 || Count > 12) throw f.Bad("count", $"is {Count}, must be 1 to 12");
        }
    }

    /// <summary>How every swarm flies, data/hushtuning.json (one entry, "default"). Speeds are cells a second, distances cells, rates per second.</summary>
    public sealed class HushTuning : IEntry
    {
        public const string Default = "default";

        public string Id { get; }
        /// <summary>The speed while they search, while they hunt, and on the way home; pieces drift home at <see cref="Drift"/>.</summary>
        public float Pace { get; }
        public float Chase { get; }
        public float Drift { get; }
        public float BackOff { get; }
        /// <summary>The share of its keep a hunter never comes closer than; how far round the prey it aims ahead of itself (degrees), so the swarm circles.</summary>
        public float Gap { get; }
        public float Circle { get; }
        public float Steer { get; }
        public float Approach { get; }
        public float Turn { get; }
        public float TurnFrom { get; }
        /// <summary>Two of them closer than this are moved apart by <see cref="Push"/> × the overlap a second.</summary>
        public float Apart { get; }
        public float Push { get; }
        /// <summary>One leaves the star every so many seconds.</summary>
        public float EverySeconds { get; }
        /// <summary>While they search they pass the ship between these two distances: near enough to be seen, too far to feel one that lies still.</summary>
        public float PassFrom { get; }
        public float PassTo { get; }
        /// <summary>At a searched place within this distance; then the next one.</summary>
        public float Arrive { get; }
        /// <summary>On the way home for longer than <see cref="HomeSeconds"/>, one that is further than <see cref="Unseen"/> from every player's ship is simply gone.</summary>
        public float HomeSeconds { get; }
        public float Unseen { get; }
        /// <summary>How it all looks; the Sim reads none of it.</summary>
        public HushLook Look { get; }

        public HushTuning(Fields f)
        {
            Id = f.String("id");
            Pace = HushPlan.Range(f, "pace", 0.5f, 60f); Chase = HushPlan.Range(f, "chase", 0.5f, 60f); Drift = HushPlan.Range(f, "drift", 0.5f, 60f);
            BackOff = HushPlan.Range(f, "backOff", 0f, 1f); Gap = HushPlan.Range(f, "gap", 0f, 1f); Circle = HushPlan.Range(f, "circle", 0f, 120f);
            Steer = HushPlan.Range(f, "steer", 0.05f, 29f); Approach = HushPlan.Range(f, "approach", 0.05f, 29f); Turn = HushPlan.Range(f, "turn", 0.05f, 29f); TurnFrom = HushPlan.Range(f, "turnFrom", 0f, 5f);
            Apart = HushPlan.Range(f, "apart", 0f, 40f); Push = HushPlan.Range(f, "push", 0f, 29f); EverySeconds = HushPlan.Range(f, "everySeconds", 0f, 10f);
            PassFrom = HushPlan.Range(f, "passFrom", 2f, 200f); PassTo = HushPlan.Range(f, "passTo", 2f, 200f); Arrive = HushPlan.Range(f, "arrive", 0.5f, 20f);
            if (PassTo < PassFrom) throw f.Bad("passTo", $"is {PassTo}, less than passFrom {PassFrom}");
            HomeSeconds = HushPlan.Range(f, "homeSeconds", 1f, 600f); Unseen = HushPlan.Range(f, "unseen", 20f, 400f);
            Look = f.Object("look", l => new HushLook(l));
        }

        public static Topic<HushTuning> Topic() => new Topic<HushTuning>("hushtuning", f => new HushTuning(f));

        public static HushTuning Of(DataSet data)
        {
            foreach (var e in data.Get(Topic())) if (e.Id == Default) return e;
            throw new DataException(new[] { $"hushtuning.json: no entry \"{Default}\"" });
        }
    }

    /// <summary>The look, <c>look</c> of data/hushtuning.json: only the View reads it.</summary>
    public sealed class HushLook
    {
        /// <summary>How far under the play plane the highest point of a star lies, and from how far (cells from its edge to the camera's middle) it is drawn.</summary>
        public float Deep { get; }
        public float Reach { get; }
        /// <summary>How light its shell is, times the model's own colour.</summary>
        public float Crust { get; }
        /// <summary>The light of the cracks and of the coal in the hole, times the model's own: asleep, and at the end of the warning.</summary>
        public float CrackIdle { get; }
        public float CrackAwake { get; }
        public float EmberIdle { get; }
        public float EmberAwake { get; }
        /// <summary>How much of a dark system's darkness a star that is awake burns away over itself (0 to 1), and how long its light takes to die down when the swarm is home.</summary>
        public float Through { get; }
        public float FadeSeconds { get; }
        /// <summary>The ripple over one that nobody sees: how far it spreads, how bright, its colour; it is whole beyond <see cref="RippleFrom"/> cells from the ship and gone <see cref="RippleFade"/> cells nearer.</summary>
        public float Ripple { get; }
        public float RippleLight { get; }
        public string RippleColour { get; }
        public float RippleFrom { get; }
        public float RippleFade { get; }
        /// <summary>How long a line at the top stays.</summary>
        public float LineSeconds { get; }

        internal HushLook(Fields f)
        {
            Deep = HushPlan.Range(f, "deep", 0f, 60f); Reach = HushPlan.Range(f, "reach", 20f, 1000f); Crust = HushPlan.Range(f, "crust", 0f, 2f);
            CrackIdle = HushPlan.Range(f, "crackIdle", 0f, 1f); CrackAwake = HushPlan.Range(f, "crackAwake", 0f, 20f); EmberIdle = HushPlan.Range(f, "emberIdle", 0f, 1f); EmberAwake = HushPlan.Range(f, "emberAwake", 0f, 20f);
            Through = HushPlan.Range(f, "through", 0f, 1f); FadeSeconds = HushPlan.Range(f, "fadeSeconds", 0.5f, 60f);
            Ripple = HushPlan.Range(f, "ripple", 2f, 60f); RippleLight = HushPlan.Range(f, "rippleLight", 0f, 2f); RippleColour = HushPlan.Colour(f, "rippleColour");
            RippleFrom = HushPlan.Range(f, "rippleFrom", 1f, 200f); RippleFade = HushPlan.Range(f, "rippleFade", 0.5f, 100f); LineSeconds = HushPlan.Range(f, "lineSeconds", 0f, 60f);
        }
    }
}
