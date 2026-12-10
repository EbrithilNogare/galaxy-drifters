using GD.Data;

namespace GD.Core.Sim
{
    /// <summary>A depth layer of the space view, one entry of data/layers.json (docs/design/05-energy-flight.md): how fast it drifts
    /// compared to the play plane (1 = with the world, 0 = fixed). Only the View draws layers; no rule of the Sim reads them, so they
    /// never touch a ship. A layer drawn as specks (the near motes) also says how many on a Full HD screen, their half size in art pixels
    /// (like the stars), their colour and how bright (0 to 1); the others have none of these yet.</summary>
    public sealed class SpaceLayer : IEntry
    {
        public string Id { get; }
        public string Name { get; }
        public float Parallax { get; }
        public string Holds { get; }
        public int PerScreen { get; }
        public int Size { get; }
        public string Color { get; }
        public float Light { get; }

        public SpaceLayer(Fields f)
        {
            Id = f.String("id"); Name = f.String("name"); Holds = f.String("holds");
            Parallax = f.Float("parallax");
            if (!(Parallax >= 0 && Parallax <= 1)) throw f.Bad("parallax", $"is {Parallax}, must be 0 to 1");
            if (!f.Has("perScreen")) return;
            PerScreen = f.Int("perScreen"); Size = f.Int("size"); Color = f.String("color"); Light = f.Float("light");
            if (PerScreen < 1 || PerScreen > 2000) throw f.Bad("perScreen", $"is {PerScreen}, must be 1 to 2000");
            if (Size < 1 || Size > 4) throw f.Bad("size", $"is {Size}, must be 1 to 4 art pixels");
            if (Color.Length != 7 || Color[0] != '#' || !IsHex(Color)) throw f.Bad("color", $"is \"{Color}\", must be #rrggbb");
            if (!(Light > 0 && Light <= 1)) throw f.Bad("light", $"is {Light}, must be above 0 and at most 1");
        }

        static bool IsHex(string s)
        {
            for (int i = 1; i < s.Length; i++)
                if (!System.Uri.IsHexDigit(s[i])) return false;
            return true;
        }

        public static Topic<SpaceLayer> Topic() => new Topic<SpaceLayer>("layers", f => new SpaceLayer(f));

        /// <summary>The layer of that id, or null.</summary>
        public static SpaceLayer Find(DataSet data, string id)
        {
            foreach (var l in data.Get(Topic())) if (l.Id == id) return l;
            return null;
        }
    }
}
