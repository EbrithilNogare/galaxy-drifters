using GD.Data;

namespace GD.Features.Sol.Sim
{
    /// <summary>One look of the sun, an entry of data/sun.json, drawn by the GD/Sun shader (Features/Sol/View/SunDisc.cs): a disc with limb darkening, granulation,
    /// spots and optional flat facets, a corona, a wide halo (the bloom), optional spikes and a ring, tone mapped in the shader so the core burns white.
    /// The file holds the presets the user picks from (design/proposals.html, round 3); only the chosen one stays. The View reads it; no rule of the Sim does.
    /// Sizes are in disc radii; <see cref="Size"/> scales the disc of data/systems.json. The light: a face lit straight on gets <see cref="Brightness"/>,
    /// <see cref="SunShare"/> of it from the sun's key light (no shadows), the rest from the ambient (decisions 2026-12-13: about 20 % sun).</summary>
    public sealed class SunLook : IEntry
    {
        public string Id { get; }
        public string Name { get; }
        /// <summary>What it looks like, one sentence (the proposals page).</summary>
        public string Look { get; }
        /// <summary>#rrggbb: the middle of the disc, its rim, the corona and halo, the key light, the ambient's tint.</summary>
        public string Core { get; }
        public string Edge { get; }
        public string Corona { get; }
        public string Light { get; }
        public string Ambient { get; }
        /// <summary>The disc: limb darkening (power, 0 = flat), granulation strength and scale, spots, facets (0 = smooth, else cells across the ball).</summary>
        public float Limb { get; }
        public float Grain { get; }
        public float GrainScale { get; }
        public float Spots { get; }
        public float Facets { get; }
        /// <summary>The glow: corona (falls off within <see cref="CoronaSize"/> radii), streamers (0 to 1), halo (the soft bloom), spikes (count, 0 = none).</summary>
        public float CoronaSize { get; }
        public float CoronaStrength { get; }
        public float Streamers { get; }
        public float HaloSize { get; }
        public float HaloStrength { get; }
        public float Spikes { get; }
        public float SpikeStrength { get; }
        /// <summary>A faint ring at <see cref="RingRadius"/> radii (a lens halo), 0 = none.</summary>
        public float Ring { get; }
        public float RingRadius { get; }
        /// <summary>Flat steps of the glow (0 = smooth; 5 = the pixel-art steps of today's glow).</summary>
        public float Steps { get; }
        /// <summary>How far the glow reaches, in radii (the drawn square's half width).</summary>
        public float Reach { get; }
        public float Exposure { get; }
        public float Size { get; }
        public float SunShare { get; }
        public float Brightness { get; }

        public SunLook(Fields f)
        {
            Id = f.String("id"); Name = f.String("name"); Look = f.String("look");
            Core = Hex(f, "core"); Edge = Hex(f, "edge"); Corona = Hex(f, "corona"); Light = Hex(f, "light"); Ambient = Hex(f, "ambient");
            Limb = Range(f, "limb", 0f, 4f); Grain = Range(f, "grain", 0f, 1f); GrainScale = Range(f, "grainScale", 1f, 60f);
            Spots = Range(f, "spots", 0f, 1f); Facets = Range(f, "facets", 0f, 20f);
            CoronaSize = Range(f, "coronaSize", 0.02f, 4f); CoronaStrength = Range(f, "coronaStrength", 0f, 4f); Streamers = Range(f, "streamers", 0f, 1f);
            HaloSize = Range(f, "haloSize", 0.05f, 8f); HaloStrength = Range(f, "haloStrength", 0f, 2f);
            Spikes = Range(f, "spikes", 0f, 12f); SpikeStrength = Range(f, "spikeStrength", 0f, 2f);
            Ring = Range(f, "ring", 0f, 1f); RingRadius = Range(f, "ringRadius", 1f, 8f);
            Steps = Range(f, "steps", 0f, 12f); Reach = Range(f, "reach", 1.2f, 10f); Exposure = Range(f, "exposure", 0.2f, 6f);
            Size = Range(f, "size", 0.3f, 3f); SunShare = Range(f, "sunShare", 0f, 1f); Brightness = Range(f, "brightness", 0.2f, 3f);
        }

        static string Hex(Fields f, string name)
        {
            var s = f.String(name);
            if (s.Length != 7 || s[0] != '#') throw f.Bad(name, $"is \"{s}\", must be #rrggbb");
            return s;
        }

        static float Range(Fields f, string name, float min, float max)
        {
            var v = f.Float(name);
            if (!(v >= min && v <= max)) throw f.Bad(name, $"is {v}, must be {min} to {max}");
            return v;
        }

        public static Topic<SunLook> Topic() => new Topic<SunLook>("sun", f => new SunLook(f));
    }
}
