using System.Collections.Generic;
using GD.Data;

namespace GD.Core.Sim
{
    /// <summary>What the painted light does with a material (data/light.json → paint.kinds; every other material is <see cref="Painted"/>). The numbers are the shader's (Art/Shaders/GDPaint.hlsl).</summary>
    public enum PaintKind { Painted = 0, Glass = 1, Rock = 2, Planet = 3, Vein = 4, Air = 5 }

    /// <summary>One shared picture of tone and wear (data/light.json → paint.pictures, painted by art/matpics.py): the cells one tile covers, how strongly it changes the colour and the shine, and the materials that carry it.</summary>
    public sealed class PaintPicture
    {
        public string Id { get; }
        public float Tile { get; }
        public float Gain { get; }
        public float Shine { get; }
        public string[] Materials { get; }
        /// <summary>How many solar cells one tile is across: they run square to every panel's edges (art/edges.py lay). 0: no solar picture.</summary>
        public int Cells { get; }
        /// <summary>With <see cref="Cells"/>: the clean metal frame round every panel, how wide (in units) and its colour. A framed panel has no chipped paint.</summary>
        public float Frame { get; }
        public string FrameColour { get; }

        /// <summary>A picture with lines (deck plates): how many plates one tile is high. The models carry it only on faces where whole plates fit (art/edges.py lay). 0: a grain that goes anywhere.</summary>
        public int Lines { get; }

        public PaintPicture(Fields f)
        {
            Id = f.String("id"); Materials = f.Strings("materials");
            Tile = LightTuning.Range(f, "tile", 0.5f, 64f); Gain = LightTuning.Range(f, "gain", 0f, 4f); Shine = LightTuning.Range(f, "shine", 0f, 8f);
            if (f.Has("lines")) { Lines = f.Int("lines"); if (Lines < 1 || Lines > 16) throw f.Bad("lines", $"is {Lines}, must be 1 to 16"); }
            if (!f.Has("cells")) return;
            Cells = f.Int("cells");
            if (Cells < 1 || Cells > 64) throw f.Bad("cells", $"is {Cells}, must be 1 to 64");
            Frame = LightTuning.Range(f, "frame", 0f, 1f); FrameColour = LightTuning.Colour(f, "frameColour");
        }
    }

    /// <summary>The painted light, data/light.json → paint (docs/design/06-art-style.md → Camera and light): four soft steps (deep, shadow, middle, key), a rim, a small shine, the air round a planet, the brush and the light
    /// edges. The colours are under a white star; <see cref="Star"/> of the system's own star is mixed into the key light, the shine, the edges and the rim.</summary>
    public sealed class PaintTuning
    {
        /// <summary>The way toward the key light and toward the rim light: right, up, north.</summary>
        public float[] From { get; }
        public float[] RimFrom { get; }
        public string Key { get; }
        public float KeyGain { get; }
        public string Middle { get; }
        public string Shadow { get; }
        public string Deep { get; }
        public string Rim { get; }
        public float RimGain { get; }
        public string Shine { get; }
        public float ShinePaint { get; }
        public float ShineMetal { get; }
        /// <summary>A metal shines in its own colour, this many times as bright, at most in the light's: dark metal stays dark.</summary>
        public float ShineOwn { get; }
        public string Air { get; }
        public float AirGain { get; }
        /// <summary>How much of the star's colour the light takes, and the shares of that for the key light (with shine and edges) and for the rim.</summary>
        public float Star { get; }
        public float StarKey { get; }
        public float StarRim { get; }
        /// <summary>The colour of a black hole's light: its inner disc.</summary>
        public string Hole { get; }
        public float Brush { get; }
        /// <summary>The slow change from warm to cool.</summary>
        public float Drift { get; }
        public float Chips { get; }
        /// <summary>How much lighter the higher parts of a model are.</summary>
        public float Height { get; }
        /// <summary>How far each material's lightness moves toward a middle grey.</summary>
        public float Calm { get; }
        /// <summary>What lamps and windows keep of their brightness (ore veins keep all).</summary>
        public float Glow { get; }
        public string Edge { get; }
        public float EdgeGain { get; }
        /// <summary>In cells; never thinner than a pixel.</summary>
        public float EdgeWidth { get; }
        /// <summary>The light of the menus' 3D rooms.</summary>
        public StageTuning Stage { get; }
        /// <summary>The shared pictures, in the order they stand in the game's picture file, at most <see cref="MostPictures"/> (the shader's list).</summary>
        public PaintPicture[] Pictures { get; }
        public const int MostPictures = 8;
        /// <summary>The looks of the planets, gas giants and moons.</summary>
        public PlanetTuning[] Planets { get; }
        readonly Dictionary<string, PaintKind> kinds;
        readonly Dictionary<string, int> pictured = new Dictionary<string, int>();

        public PaintTuning(Fields f)
        {
            From = Way(f, "from"); RimFrom = Way(f, "rimFrom");
            Key = LightTuning.Colour(f, "key"); KeyGain = LightTuning.Range(f, "keyGain", 0f, 8f);
            Middle = LightTuning.Colour(f, "middle"); Shadow = LightTuning.Colour(f, "shadow"); Deep = LightTuning.Colour(f, "deep");
            Rim = LightTuning.Colour(f, "rim"); RimGain = LightTuning.Range(f, "rimGain", 0f, 4f);
            Shine = LightTuning.Colour(f, "shine"); ShinePaint = LightTuning.Range(f, "shinePaint", 0f, 4f); ShineMetal = LightTuning.Range(f, "shineMetal", 0f, 4f); ShineOwn = LightTuning.Range(f, "shineOwn", 0f, 100f);
            Air = LightTuning.Colour(f, "air"); AirGain = LightTuning.Range(f, "airGain", 0f, 4f);
            Star = LightTuning.Unit(f, "star"); StarKey = LightTuning.Unit(f, "starKey"); StarRim = LightTuning.Unit(f, "starRim"); Hole = LightTuning.Colour(f, "hole");
            Brush = LightTuning.Unit(f, "brush"); Drift = LightTuning.Unit(f, "drift"); Chips = LightTuning.Unit(f, "chips"); Height = LightTuning.Unit(f, "height");
            Calm = LightTuning.Unit(f, "calm"); Glow = LightTuning.Range(f, "glow", 0f, 4f);
            Edge = LightTuning.Colour(f, "edge"); EdgeGain = LightTuning.Unit(f, "edgeGain"); EdgeWidth = LightTuning.Range(f, "edgeWidth", 0f, 1f);
            kinds = f.Object("kinds", Kinds); Stage = f.Object("stage", s => new StageTuning(s));
            Planets = f.Records("planets", p => new PlanetTuning(p));
            var dressed = new HashSet<string>();
            foreach (var planet in Planets) foreach (var model in planet.Models) if (!dressed.Add(model)) throw f.Bad("planets", $"names \"{model}\" twice");
            Pictures = f.Records("pictures", p => new PaintPicture(p));
            if (Pictures.Length > MostPictures) throw f.Bad("pictures", $"has {Pictures.Length}, the shader holds {MostPictures}");
            for (var i = 0; i < Pictures.Length; i++)
                foreach (var material in Pictures[i].Materials)
                    if (!pictured.TryAdd(material, i + 1)) throw f.Bad("pictures", $"names \"{material}\" twice");
        }

        /// <summary>The kind of the material of that name.</summary>
        public PaintKind Of(string material) => material != null && kinds.TryGetValue(material, out var kind) ? kind : PaintKind.Painted;

        /// <summary>Which picture the material of that name carries: 1 for the first of <see cref="Pictures"/>, 0 for none.</summary>
        public int PictureOf(string material) => material != null && pictured.TryGetValue(material, out var picture) ? picture : 0;

        static Dictionary<string, PaintKind> Kinds(Fields f)
        {
            var all = new Dictionary<string, PaintKind>();
            foreach (var (name, kind) in new[] { ("glass", PaintKind.Glass), ("rock", PaintKind.Rock), ("planet", PaintKind.Planet), ("vein", PaintKind.Vein), ("air", PaintKind.Air) })
                foreach (var material in f.Strings(name))
                    if (!all.TryAdd(material, kind)) throw f.Bad(name, $"names \"{material}\" twice");
            return all;
        }

        internal static float[] Way(Fields f, string name)
        {
            var way = f.Floats(name);
            if (way.Length != 3 || way[0] * way[0] + way[1] * way[1] + way[2] * way[2] < 0.01f) throw f.Bad(name, $"must be three numbers: right, up, north");
            foreach (var part in way) if (!(part >= -1f && part <= 1f)) throw f.Bad(name, $"has {part}, must be -1 to 1");
            return way;
        }
    }
}
