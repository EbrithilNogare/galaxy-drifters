using System.Collections.Generic;
using GD.Data;

namespace GD.Core.Sim
{
    /// <summary>The painted sky of one star system, data/skies.json, by the system's id (docs/design/06-art-style.md → Skies): the colour of empty space, at most <see cref="Most"/> clouds and the dark lanes through them.</summary>
    public sealed class NebulaTuning : IEntry
    {
        public const int Most = 3;
        /// <summary>The sky where no system is: the film, the model viewer, a system without one.</summary>
        public const string Default = "sol";

        public sealed class Cloud
        {
            public string Colour { get; }
            /// <summary>The middle, from the left and from the top of the screen (0 to 1).</summary>
            public float X { get; }
            public float Y { get; }
            /// <summary>In screen heights.</summary>
            public float Size { get; }
            public float Strength { get; }
            /// <summary>How much longer than wide, and its long side's turn in degrees, clockwise from lying flat.</summary>
            public float Stretch { get; }
            public float Turn { get; }
            /// <summary>0: filled. Else a hollow shell this thick, a share of the size.</summary>
            public float Shell { get; }
            /// <summary>0 soft gas, 1 thin threads.</summary>
            public float Threads { get; }

            public Cloud(Fields f)
            {
                Colour = LightTuning.Colour(f, "colour"); X = LightTuning.Unit(f, "x"); Y = LightTuning.Unit(f, "y");
                Size = LightTuning.Range(f, "size", 0.05f, 4f); Strength = LightTuning.Range(f, "strength", 0f, 4f);
                Stretch = f.Has("stretch") ? LightTuning.Range(f, "stretch", 0.1f, 10f) : 1f;
                Turn = f.Has("turn") ? LightTuning.Range(f, "turn", 0f, 180f) : 0f;
                Shell = f.Has("shell") ? LightTuning.Unit(f, "shell") : 0f;
                Threads = f.Has("threads") ? LightTuning.Unit(f, "threads") : 0f;
            }
        }

        public string Id { get; }
        /// <summary>What it shows, for the design document.</summary>
        public string Look { get; }
        public string Space { get; }
        public Cloud[] Clouds { get; }
        /// <summary>How dark the lanes are, and how torn a shell is.</summary>
        public float Dust { get; }
        /// <summary>Which part of the endless noise it is cut from.</summary>
        public float Seed { get; }
        /// <summary>How fine the clouds are.</summary>
        public float Grain { get; }

        public NebulaTuning(Fields f)
        {
            Id = f.String("id"); Look = f.String("look");
            Space = LightTuning.Colour(f, "space"); Dust = LightTuning.Unit(f, "dust");
            Seed = LightTuning.Range(f, "seed", 0f, 1000f); Grain = LightTuning.Range(f, "grain", 0.1f, 5f);
            Clouds = f.Records("clouds", r => new Cloud(r));
            if (Clouds.Length > Most) throw f.Bad("clouds", $"has {Clouds.Length}, at most {Most}");
        }

        public static Topic<NebulaTuning> Topic() => new Topic<NebulaTuning>("skies", f => new NebulaTuning(f));

        /// <summary>The sky of that system, or the default one.</summary>
        public static NebulaTuning Of(DataSet data, string system)
        {
            NebulaTuning any = null;
            foreach (var e in data.Get(Topic()))
            {
                if (e.Id == system) return e;
                if (e.Id == Default) any = e;
            }
            return any ?? throw new DataException(new List<string> { $"skies.json: no entry \"{Default}\"" });
        }
    }
}
