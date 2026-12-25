using GD.Data;

namespace GD.Core.Sim
{
    /// <summary>The painted nebula behind the stars, data/light.json → nebula (docs/design/06-art-style.md → Camera and light): the colour of empty space, at most <see cref="Most"/> clouds and the dark lanes through them.</summary>
    public sealed class NebulaTuning
    {
        public const int Most = 2;

        public sealed class Cloud
        {
            public string Colour { get; }
            /// <summary>The middle, from the left and from the top of the screen (0 to 1).</summary>
            public float X { get; }
            public float Y { get; }
            /// <summary>In screen heights.</summary>
            public float Size { get; }
            public float Strength { get; }

            public Cloud(Fields f)
            {
                Colour = LightTuning.Colour(f, "colour"); X = LightTuning.Unit(f, "x"); Y = LightTuning.Unit(f, "y");
                Size = LightTuning.Range(f, "size", 0.05f, 4f); Strength = LightTuning.Range(f, "strength", 0f, 4f);
            }
        }

        public string Space { get; }
        public Cloud[] Clouds { get; }
        /// <summary>How dark the lanes are.</summary>
        public float Dust { get; }

        public NebulaTuning(Fields f)
        {
            Space = LightTuning.Colour(f, "space"); Dust = LightTuning.Unit(f, "dust");
            Clouds = f.Records("clouds", r => new Cloud(r));
            if (Clouds.Length > Most) throw f.Bad("clouds", $"has {Clouds.Length}, at most {Most}");
        }
    }
}
