using GD.Data;

namespace GD.Features.Sol.Sim
{
    /// <summary>A zone (docs/design/03-universe-zones.md), one entry of data/zones.json: its colour is the border of the HUD's map and place name. The rules (who fights,
    /// whether weapons work) belong to the zones feature, not built yet; Sol's only need is the colour.</summary>
    public sealed class Zone : IEntry
    {
        public string Id { get; }
        public string Name { get; }
        /// <summary>#rrggbb.</summary>
        public string Color { get; }

        public Zone(Fields f)
        {
            Id = f.String("id"); Name = f.String("name"); Color = f.String("color");
            f.Skip("npcs"); f.Skip("weapons"); f.Skip("rule");   // the design pages and the zones feature read these
            if (Color.Length != 7 || Color[0] != '#') throw f.Bad("color", $"is \"{Color}\", must be #rrggbb");
        }

        public static Topic<Zone> Topic() => new Topic<Zone>("zones", f => new Zone(f));

        /// <summary>The zone of that id, or null.</summary>
        public static Zone Find(DataSet data, string id)
        {
            foreach (var z in data.Get(Topic())) if (z.Id == id) return z;
            return null;
        }
    }
}
