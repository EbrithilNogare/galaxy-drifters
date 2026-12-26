using GD.Data;

namespace GD.Features.Sol.Sim
{
    /// <summary>One look of the sun, an entry of data/sun.json, drawn by the GD/Sun shader (Features/Sol/View/SunDisc.cs): a disc with limb darkening, granulation,
    /// spots and optional flat facets, a corona, a wide halo (the bloom), optional spikes and a ring, tone mapped in the shader so the core burns white.
    /// The game's sun is "white-hot" (the user's round 3 pick); a backdrop of data/systems.json names its look. The View reads it; no rule of the Sim does.
    /// Sizes are in disc radii; <see cref="Size"/> scales the disc of data/systems.json. The light of the world is data/light.json's, not the sun's.</summary>
    public sealed class SunLook : IEntry
    {
        public string Id { get; }
        public string Name { get; }
        /// <summary>What it looks like, one sentence (the proposals page).</summary>
        public string Look { get; }
        /// <summary>#rrggbb: the middle of the disc, its rim, the corona and halo.</summary>
        public string Core { get; }
        public string Edge { get; }
        public string Corona { get; }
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
        /// <summary>Gas the star has thrown off: two torn shells round it (strength, 0 = none).</summary>
        public float Shells { get; }
        /// <summary>Arches of glowing gas that stand on the rim (how many, 0 = none), the highest <see cref="LoopHeight"/> radii tall.</summary>
        public float Loops { get; }
        public float LoopHeight { get; }
        /// <summary>A pulsar's two thin beams of light from its poles (strength, 0 = none, the default), as long as <see cref="Reach"/>; they sweep round once in <see cref="BeamSeconds"/>, slowly and evenly: it may never flash.</summary>
        public float Beams { get; }
        public float BeamSeconds { get; }
        /// <summary>Flat steps of the glow (0 = smooth; 5 = the pixel-art steps of today's glow).</summary>
        public float Steps { get; }
        /// <summary>How far the glow reaches, in radii (the drawn square's half width).</summary>
        public float Reach { get; }
        public float Exposure { get; }
        public float Size { get; }
        /// <summary>Which spots and streamers this star has (default 3).</summary>
        public float Seed { get; }

        public SunLook(Fields f)
        {
            Id = f.String("id"); Name = f.String("name"); Look = f.String("look");
            Core = Hex(f, "core"); Edge = Hex(f, "edge"); Corona = Hex(f, "corona");
            Limb = Range(f, "limb", 0f, 4f); Grain = Range(f, "grain", 0f, 1f); GrainScale = Range(f, "grainScale", 1f, 60f);
            Spots = Range(f, "spots", 0f, 1f); Facets = Range(f, "facets", 0f, 20f);
            CoronaSize = Range(f, "coronaSize", 0.02f, 4f); CoronaStrength = Range(f, "coronaStrength", 0f, 4f); Streamers = Range(f, "streamers", 0f, 1f);
            HaloSize = Range(f, "haloSize", 0.05f, 8f); HaloStrength = Range(f, "haloStrength", 0f, 2f);
            Spikes = Range(f, "spikes", 0f, 12f); SpikeStrength = Range(f, "spikeStrength", 0f, 2f);
            Ring = Range(f, "ring", 0f, 1f); RingRadius = Range(f, "ringRadius", 1f, 8f);
            Shells = Range(f, "shells", 0f, 2f); Loops = Range(f, "loops", 0f, 9f); LoopHeight = Range(f, "loopHeight", 0f, 4f);
            Beams = f.Has("beams") ? Range(f, "beams", 0f, 2f) : 0f; BeamSeconds = f.Has("beamSeconds") ? Range(f, "beamSeconds", 6f, 60f) : 8f;
            Steps = Range(f, "steps", 0f, 12f); Reach = Range(f, "reach", 1.2f, 10f); Exposure = Range(f, "exposure", 0.2f, 6f);
            Size = Range(f, "size", 0.3f, 3f); Seed = f.Has("seed") ? Range(f, "seed", 1f, 99f) : 3f;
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
