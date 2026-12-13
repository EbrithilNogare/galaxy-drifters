using System.Collections.Generic;
using GD.Data;

namespace GD.Core.Sim
{
    /// <summary>How the world is lit and graded, data/light.json (one entry, "default"; docs/design/06-art-style.md → Camera and light). No shadow pass anywhere
    /// (decisions 2026-12-13): the sun is a key light without shadows that gives <see cref="SunShare"/> of the <see cref="Brightness"/>, the rest is a gradient ambient
    /// (sky above, equator at the sides, ground below), so tops read lighter than flanks without a shadow map. Metal and glass reflect a dark made-up sky
    /// (<see cref="Reflection"/> above, <see cref="Horizon"/> at the sides). The finish of each model material (metal, smoothness, glow) is tuned here too, by the material's name
    /// (art.materials in design/gdd-data.js) and, rarely, its brightness (shade). The grade: tone mapping, exposure (stops), contrast and saturation (−100 to 100), a soft bloom on what glows.
    /// The Sim never reads it; Core's because every View draws under the same light.</summary>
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

        public string Id { get; }
        public string Sun { get; }
        public float SunShare { get; }
        public float Brightness { get; }
        /// <summary>Degrees down from the horizon, and turned from north (negative: from the west), of the key light.</summary>
        public float SunPitch { get; }
        public float SunYaw { get; }
        public string Sky { get; }
        public string Equator { get; }
        public string Ground { get; }
        public string Reflection { get; }
        public string Horizon { get; }
        /// <summary>How strongly metal and glass mirror that sky (0 to 1).</summary>
        public float Reflect { get; }
        /// <summary>The tone mapping: "aces", "neutral" or "none".</summary>
        public string Tonemap { get; }
        public float Exposure { get; }
        public float Contrast { get; }
        public float Saturation { get; }
        public float Bloom { get; }
        public float BloomThreshold { get; }
        /// <summary>The finish of a material that no entry of <see cref="Finishes"/> names: metal and smoothness (below 0: as built).</summary>
        public float Metal { get; }
        public float Smooth { get; }
        public Finish[] Finishes { get; }

        public LightTuning(Fields f)
        {
            Id = f.String("id");
            Sun = Colour(f, "sun"); SunShare = Unit(f, "sunShare"); Brightness = Range(f, "brightness", 0.1f, 4f);
            SunPitch = Range(f, "sunPitch", 5f, 90f); SunYaw = Range(f, "sunYaw", -180f, 180f);
            Sky = Colour(f, "sky"); Equator = Colour(f, "equator"); Ground = Colour(f, "ground");
            Reflection = Colour(f, "reflection"); Horizon = Colour(f, "horizon"); Reflect = Unit(f, "reflect");
            Tonemap = f.String("tonemap");
            if (Tonemap != "aces" && Tonemap != "neutral" && Tonemap != "none") throw f.Bad("tonemap", $"is \"{Tonemap}\", must be aces, neutral or none");
            Exposure = Range(f, "exposure", -3f, 3f); Contrast = Range(f, "contrast", -100f, 100f); Saturation = Range(f, "saturation", -100f, 100f);
            Bloom = Range(f, "bloom", 0f, 4f); BloomThreshold = Range(f, "bloomThreshold", 0f, 8f);
            Metal = f.Has("metal") ? Unit(f, "metal") : -1f;
            Smooth = f.Has("smooth") ? Unit(f, "smooth") : -1f;
            Finishes = f.Records("finishes", r => new Finish(r));
        }

        /// <summary>The finish for a material of that name: the first entry that names it, else null.</summary>
        public Finish Of(string material)
        {
            foreach (var e in Finishes)
                foreach (var m in e.Materials) if (m == material) return e;
            return null;
        }

        static float Unit(Fields f, string name) => Range(f, name, 0f, 1f);

        static float Range(Fields f, string name, float min, float max)
        {
            var v = f.Float(name);
            return v >= min && v <= max ? v : throw f.Bad(name, $"is {v}, must be {min} to {max}");
        }

        static string Colour(Fields f, string name)
        {
            var c = f.String(name);
            if (c.Length != 7 || c[0] != '#') throw f.Bad(name, $"is \"{c}\", must be #rrggbb");
            for (int i = 1; i < 7; i++) if (!System.Uri.IsHexDigit(c[i])) throw f.Bad(name, $"is \"{c}\", must be #rrggbb");
            return c;
        }

        public static Topic<LightTuning> Topic() => new Topic<LightTuning>("light", f => new LightTuning(f));

        public static LightTuning Of(DataSet data)
        {
            foreach (var e in data.Get(Topic())) if (e.Id == Default) return e;
            throw new DataException(new List<string> { $"light.json: no entry \"{Default}\"" });
        }
    }
}
