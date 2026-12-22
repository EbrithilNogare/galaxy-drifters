using GD.Data;

namespace GD.Core.Sim
{
    /// <summary>One entry of data/layers.json (docs/design/05-energy-flight.md), the look of the space below the play plane. Only the View reads it; no rule of the Sim does,
    /// so it never touches a ship. Two shapes. A kind of dust (<c>kind</c> grit or debris): a depth range below the play plane and what its pieces look like at both ends
    /// (<see cref="DustField"/>). Every other entry is a sheet of the sky with a drift compared to the play plane (1 = with the world, 0 = fixed); the planets' one
    /// also says how much further away its pictures are (<see cref="SkyPlace.Pushed"/>).</summary>
    public sealed class SpaceLayer : IEntry
    {
        public const string Grit = "grit", Debris = "debris";

        public string Id { get; }
        public string Name { get; }
        public string Holds { get; }
        public float Parallax { get; }
        /// <summary><see cref="Grit"/> or <see cref="Debris"/> for a kind of dust, else null.</summary>
        public string Kind { get; }
        public bool IsDust => Kind != null;

        /// <summary>How many times deeper than its picture's depth a sky picture of this layer is (1: as given), and how many cells below the camera the nearest of them is drawn (<see cref="SkyPlace.Squeeze"/>; 0: where it is).</summary>
        public float Push { get; } = 1f;
        public float Nearest { get; }

        // dust only: the depth range (cells below the play plane), how fast the volume thins, pieces on a Full HD screen at the start zoom, and both ends' look (size in cells)
        public float From { get; }
        public float To { get; }
        public float Falloff { get; }
        public int PerScreen { get; }
        public float SizeNear { get; }
        public float SizeFar { get; }
        public string ColorNear { get; }
        public string ColorFar { get; }
        public float LightNear { get; }
        public float LightFar { get; }

        public SpaceLayer(Fields f)
        {
            Id = f.String("id"); Name = f.String("name"); Holds = f.String("holds");
            if (f.Has("kind"))
            {
                Kind = f.String("kind");
                if (Kind != Grit && Kind != Debris) throw f.Bad("kind", $"is \"{Kind}\", must be \"{Grit}\" or \"{Debris}\"");
                From = Range(f, "from", 1f, 600f);
                To = Range(f, "to", 1f, 600f);
                if (To <= From) throw f.Bad("to", $"is {To}, must be deeper than from");
                Falloff = Range(f, "falloff", 2f, 6f);
                PerScreen = f.Int("perScreen");
                if (PerScreen < 1 || PerScreen > 2000) throw f.Bad("perScreen", $"is {PerScreen}, must be 1 to 2000");
                SizeNear = Range(f, "sizeNear", 0.01f, 4f);
                SizeFar = Range(f, "sizeFar", 0.01f, 4f);
                ColorNear = Hex(f, "colorNear");
                ColorFar = Hex(f, "colorFar");
                LightNear = Range(f, "lightNear", 0.01f, 1f);
                LightFar = Range(f, "lightFar", 0.01f, 1f);
                return;
            }
            Parallax = Range(f, "parallax", 0f, 1f);
            if (f.Has("push")) Push = Range(f, "push", 1f, 1000f);
            if (f.Has("nearest")) Nearest = Range(f, "nearest", 0f, 2000f);
        }

        static float Range(Fields f, string name, float min, float max)
        {
            var v = f.Float(name);
            return v >= min && v <= max ? v : throw f.Bad(name, $"is {v}, must be {min} to {max}");
        }

        static string Hex(Fields f, string name)
        {
            var s = f.String(name);
            var ok = s.Length == 7 && s[0] == '#';
            for (int i = 1; ok && i < s.Length; i++) ok = System.Uri.IsHexDigit(s[i]);
            return ok ? s : throw f.Bad(name, $"is \"{s}\", must be #rrggbb");
        }

        public static Topic<SpaceLayer> Topic() => new Topic<SpaceLayer>("layers", f => new SpaceLayer(f));

        /// <summary>The entry of that id, or null.</summary>
        public static SpaceLayer Find(DataSet data, string id)
        {
            foreach (var l in data.Get(Topic())) if (l.Id == id) return l;
            return null;
        }
    }
}
