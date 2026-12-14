using GD.Data;

namespace GD.Features.Map.Sim
{
    /// <summary>How the Map screen behaves, data/maptuning.json (one entry, "default"): how long a zoom between the three levels takes, how many specks of light the dust of a galaxy has, how far (cells) the "around you" disc sees,
    /// and the two sentences that are honest about what is not built: the jump (no travel before M6) and a galaxy without charts.</summary>
    public sealed class MapTuning : IEntry
    {
        public const string Default = "default";
        public string Id { get; }
        public float ZoomSeconds { get; }
        public int Dust { get; }
        public float AroundCells { get; }
        /// <summary>The System level turns round its star when dragged (decisions 2026-12-14): the angle it first shows (degrees, counter-clockwise) and how much it turns for the angle the finger goes round the star (1: it follows the finger).</summary>
        public float SpinStart { get; }
        public float SpinGain { get; }
        /// <summary>How the arms of a spiral or barred galaxy curl on the map: the first star of an arm is <see cref="ArmStart"/> hexagon units from the black hole, each jump further adds <see cref="ArmStep"/> and turns the arm on by <see cref="Twist"/> radians;
        /// a barred galaxy's arms run straight for <see cref="BarDepth"/> jumps (the bar) before they turn.</summary>
        public float ArmStart { get; }
        public float ArmStep { get; }
        public float Twist { get; }
        public int BarDepth { get; }
        /// <summary>The Universe level's canvas in GUI units (the galaxies stay at their places of data/galaxies.json on it at every screen size; the player drags it) and the box one galaxy's picture fills on it.</summary>
        public float UniverseW { get; }
        public float UniverseH { get; }
        public float GalaxyW { get; }
        public float GalaxyH { get; }
        public string JumpNote { get; }
        public string UnchartedNote { get; }

        public MapTuning(Fields f)
        {
            Id = f.String("id"); ZoomSeconds = f.Float("zoomSeconds"); Dust = f.Int("dust"); AroundCells = f.Float("aroundCells");
            SpinStart = f.Float("spinStart"); SpinGain = f.Float("spinGain");
            if (!(SpinStart >= -360f && SpinStart <= 360f)) throw f.Bad("spinStart", $"is {SpinStart}, must be -360 to 360 degrees");
            if (!(SpinGain >= 0f && SpinGain <= 4f)) throw f.Bad("spinGain", $"is {SpinGain}, must be 0 to 4");
            ArmStart = f.Float("armStart"); ArmStep = f.Float("armStep"); Twist = f.Float("twist"); BarDepth = f.Int("barDepth");
            var u = f.Floats("universe"); var g = f.Floats("galaxyBox");
            if (u.Length != 2 || !(u[0] >= 400f && u[0] <= 4000f && u[1] >= 300f && u[1] <= 4000f)) throw f.Bad("universe", $"must be [width, height], 400 to 4000 by 300 to 4000 units");
            if (g.Length != 2 || !(g[0] >= 100f && g[0] <= u[0] && g[1] >= 80f && g[1] <= u[1])) throw f.Bad("galaxyBox", $"must be [width, height], at least 100 by 80 units and inside the universe");
            UniverseW = u[0]; UniverseH = u[1]; GalaxyW = g[0]; GalaxyH = g[1];
            JumpNote = f.String("jumpNote"); UnchartedNote = f.String("unchartedNote");
            if (!(ZoomSeconds >= 0f && ZoomSeconds <= 3f)) throw f.Bad("zoomSeconds", $"is {ZoomSeconds}, must be 0 to 3");
            if (!(ArmStart >= 0.5f && ArmStart <= 3f)) throw f.Bad("armStart", $"is {ArmStart}, must be 0.5 to 3");
            if (!(ArmStep >= 0.5f && ArmStep <= 3f)) throw f.Bad("armStep", $"is {ArmStep}, must be 0.5 to 3");
            if (!(Twist >= 0f && Twist <= 1.6f)) throw f.Bad("twist", $"is {Twist}, must be 0 to 1.6 radians");
            if (BarDepth < 0 || BarDepth > 4) throw f.Bad("barDepth", $"is {BarDepth}, must be 0 to 4");
            if (Dust < 200 || Dust > 8000) throw f.Bad("dust", $"is {Dust}, must be 200 to 8000");
            if (!(AroundCells >= 50f && AroundCells <= 5000f)) throw f.Bad("aroundCells", $"is {AroundCells}, must be 50 to 5000");
        }

        public static Topic<MapTuning> Topic() => new Topic<MapTuning>("maptuning", f => new MapTuning(f));

        public static MapTuning Of(DataSet data)
        {
            foreach (var e in data.Get(Topic())) if (e.Id == Default) return e;
            throw new DataException(new[] { "maptuning.json: no entry \"default\"" });
        }
    }
}
