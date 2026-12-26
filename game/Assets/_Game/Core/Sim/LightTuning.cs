using System.Collections.Generic;
using GD.Data;

namespace GD.Core.Sim
{
    /// <summary>How the world is lit and graded, data/light.json (one entry, "default"; docs/design/06-art-style.md → Camera and light): the painted light (<see cref="Paint"/>) and no other, so no shadow pass, probe or
    /// reflection in flight. The finish of each model material (metal, smoothness, glow) is tuned here too, by the material's name (art.materials in design/gdd-data.js) and, rarely, its brightness (shade).
    /// The grade: tone mapping, exposure (stops), contrast and saturation (−100 to 100), a soft bloom on what glows. The Sim never reads it; Core's because every View draws under the same light.</summary>
    public sealed class LightTuning : IEntry
    {
        public const string Default = "default";

        public sealed class Finish
        {
            public string[] Materials { get; }
            /// <summary>Below 0: keep the model's own value.</summary>
            public float Metal { get; }
            public float Smooth { get; }
            /// <summary>Times the model's own glow (1 = as built).</summary>
            public float Glow { get; }
            /// <summary>Times the model's own colour (1 = as built): a pale material that the light would burn white keeps its shading.</summary>
            public float Shade { get; }

            public Finish(Fields f)
            {
                Materials = f.Strings("materials");
                Metal = f.Has("metal") ? Unit(f, "metal") : -1f;
                Smooth = f.Has("smooth") ? Unit(f, "smooth") : -1f;
                Glow = f.Has("glow") ? Range(f, "glow", 0f, 8f) : 1f;
                Shade = f.Has("shade") ? Range(f, "shade", 0.1f, 2f) : 1f;
                if (Materials.Length == 0) throw f.Bad("materials", $"is empty");
            }
        }

        /// <summary>The baked ambient occlusion in the models' vertex colours (glTF COLOR_0, white = open). Blender bakes it from <see cref="Distance"/>, <see cref="Min"/> and <see cref="Samples"/> (art/kit.py);
        /// the painted light draws it as its deepest step; <see cref="Power"/> is used only by the art checks (art/zfight.py).</summary>
        public sealed class Occlusion
        {
            /// <summary>Cells the bake looks out for something in the way.</summary>
            public float Distance { get; }
            /// <summary>The darkest value the bake keeps.</summary>
            public float Min { get; }
            public int Samples { get; }
            /// <summary>The game's exponent on the baked value (1 = as baked); data/light.json is the only home of the number.</summary>
            public float Power { get; }

            public Occlusion(Fields f)
            {
                Distance = Range(f, "distance", 0.05f, 10f);
                Min = Unit(f, "min");
                Samples = f.Int("samples");
                if (Samples < 1 || Samples > 1024) throw f.Bad("samples", $"is {Samples}, must be 1 to 1024");
                Power = Range(f, "power", 0.5f, 6f);
            }
        }

        public string Id { get; }
        /// <summary>The tone mapping: "aces", "neutral" or "none".</summary>
        public string Tonemap { get; }
        public float Exposure { get; }
        public float Contrast { get; }
        public float Saturation { get; }
        /// <summary>Where the picture's brightness starts to bend softly toward white (0 to 1, of the screen's white).</summary>
        public float Shoulder { get; }
        /// <summary>How dark the corners get, and how softly (URP's vignette).</summary>
        public float Vignette { get; }
        public float VignetteSmooth { get; }
        public float Bloom { get; }
        public float BloomThreshold { get; }
        /// <summary>The finish of a material that no entry of <see cref="Finishes"/> names: metal and smoothness (below 0: as built).</summary>
        public float Metal { get; }
        public float Smooth { get; }
        public Finish[] Finishes { get; }
        public Occlusion Ao { get; }
        /// <summary>The painted light of the models.</summary>
        public PaintTuning Paint { get; }

        public LightTuning(Fields f)
        {
            Id = f.String("id");
            Tonemap = f.String("tonemap");
            if (Tonemap != "aces" && Tonemap != "neutral" && Tonemap != "none") throw f.Bad("tonemap", $"is \"{Tonemap}\", must be aces, neutral or none");
            Exposure = Range(f, "exposure", -3f, 3f); Contrast = Range(f, "contrast", -100f, 100f); Saturation = Range(f, "saturation", -100f, 100f);
            Shoulder = Range(f, "shoulder", 0.1f, 0.95f); Vignette = Unit(f, "vignette"); VignetteSmooth = Range(f, "vignetteSmooth", 0.01f, 1f);
            Bloom = Range(f, "bloom", 0f, 4f); BloomThreshold = Range(f, "bloomThreshold", 0f, 8f);
            Metal = f.Has("metal") ? Unit(f, "metal") : -1f;
            Smooth = f.Has("smooth") ? Unit(f, "smooth") : -1f;
            Ao = f.Object("ao", r => new Occlusion(r));
            Paint = f.Object("paint", r => new PaintTuning(r));
            Finishes = f.Records("finishes", r => new Finish(r));
        }

        /// <summary>The finish for a material of that name: the first entry that names it, else null.</summary>
        public Finish Of(string material)
        {
            foreach (var e in Finishes)
                foreach (var m in e.Materials) if (m == material) return e;
            return null;
        }

        internal static float Unit(Fields f, string name) => Range(f, name, 0f, 1f);

        internal static float Range(Fields f, string name, float min, float max)
        {
            var v = f.Float(name);
            return v >= min && v <= max ? v : throw f.Bad(name, $"is {v}, must be {min} to {max}");
        }

        internal static string Colour(Fields f, string name)
        {
            var c = f.String(name);
            return IsColour(c) ? c : throw f.Bad(name, $"is \"{c}\", must be #rrggbb");
        }

        internal static bool IsColour(string c)
        {
            if (c.Length != 7 || c[0] != '#') return false;
            for (int i = 1; i < 7; i++) if (!System.Uri.IsHexDigit(c[i])) return false;
            return true;
        }

        public static Topic<LightTuning> Topic() => new Topic<LightTuning>("light", f => new LightTuning(f));

        public static LightTuning Of(DataSet data)
        {
            foreach (var e in data.Get(Topic())) if (e.Id == Default) return e;
            throw new DataException(new List<string> { $"light.json: no entry \"{Default}\"" });
        }
    }
}
