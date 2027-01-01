using GD.Data;

namespace GD.Features.Missions.Sim
{
    /// <summary>The holo table of the Missions screen, data/holotable.json (one entry, "default"): the camera (<see cref="Tilt"/> from the floor and <see cref="Fov"/>, degrees), how long the hologram takes to build
    /// (<see cref="RebuildSeconds"/>) and how often its running dashes are drawn (<see cref="DashFps"/>), the disc (<see cref="DiscMetres"/> in radius, floating <see cref="FloatMetres"/> over the model's anchor), the
    /// circle the things stand on (<see cref="Ring"/>, a share of the radius), how big each kind of thing is (shares of the radius; the step to do now <see cref="Lead"/> times that) and which models stand for
    /// what has none of its own.</summary>
    public sealed class HoloTuning : IEntry
    {
        public const string Default = "default";
        /// <summary>The model that stands for a jump: the fuel cell it burns.</summary>
        public const string Cell = "fuel_cell";

        public string Id { get; }
        public float Tilt { get; }
        public float Fov { get; }
        /// <summary>What is left of the painted light in the table's dark room (Core PaintLook.Dim): the light from all round, and the key light; <see cref="Hall"/>: how strong the hall's lamps are.</summary>
        public float Ambient { get; }
        public float Key { get; }
        public float Hall { get; }
        public float RebuildSeconds { get; }
        public float DashFps { get; }
        public float DiscMetres { get; }
        public float FloatMetres { get; }
        /// <summary>The circle the things stand on.</summary>
        public float Ring { get; }
        public float Lead { get; }
        public float Jump { get; }
        public float Station { get; }
        public float Ship { get; }
        public float Rock { get; }
        public float Marker { get; }
        public string Miner { get; }
        public string FoeColor { get; }
        public string FoeAccent { get; }
        public int OreCells { get; }

        public HoloTuning(Fields f)
        {
            Id = f.String("id");
            Tilt = Within(f, "tilt", 15, 75); Fov = Within(f, "fov", 10, 70); Ambient = Within(f, "ambient", 0, 1); Key = Within(f, "key", 0, 1); Hall = Within(f, "hall", 0, 1);
            RebuildSeconds = Within(f, "rebuildSeconds", 0, 2); DashFps = Within(f, "dashFps", 1, 30);
            DiscMetres = Within(f, "discMetres", 1, 8); FloatMetres = Within(f, "floatMetres", 0, 3);
            Ring = Within(f, "ring", 0.4f, 0.9f); Lead = Within(f, "lead", 1, 2); Jump = Within(f, "jump", 0.05f, 0.8f);
            Station = Within(f, "station", 0.05f, 0.8f); Ship = Within(f, "ship", 0.05f, 0.8f); Rock = Within(f, "rock", 0.05f, 0.8f); Marker = Within(f, "marker", 0.02f, 0.4f);
            Miner = f.String("miner"); FoeColor = Colour(f, "foeColor"); FoeAccent = Colour(f, "foeAccent"); OreCells = f.Int("oreCells");
            if (Miner.Length == 0) throw f.Bad("miner", $"is empty");
            if (OreCells < 2 || OreCells > 4) throw f.Bad("oreCells", $"is {OreCells}, must be 2 to 4");
        }

        static string Colour(Fields f, string name)
        {
            var c = f.String(name);
            return c.Length == 7 && c[0] == '#' && uint.TryParse(c.Substring(1), System.Globalization.NumberStyles.HexNumber, null, out _) ? c : throw f.Bad(name, $"is \"{c}\", must be #rrggbb");
        }

        static float Within(Fields f, string name, float min, float max)
        {
            var v = f.Float(name);
            if (!(v >= min && v <= max)) throw f.Bad(name, $"is {v}, must be {min} to {max}");
            return v;
        }

        public static Topic<HoloTuning> Topic() => new Topic<HoloTuning>("holotable", f => new HoloTuning(f));

        /// <summary>The "default" entry.</summary>
        public static HoloTuning Of(DataSet data)
        {
            foreach (var e in data.Get(Topic())) if (e.Id == Default) return e;
            throw new DataException(new[] { "holotable.json: no entry \"default\"" });
        }
    }
}
