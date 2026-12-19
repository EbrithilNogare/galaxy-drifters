using GD.Core.Sim;
using GD.Data;

namespace GD.Features.Sol.Sim
{
    /// <summary>A zone (docs/design/03-universe-zones.md), one entry of data/zones.json: its colour is the border of the HUD's map and place name; its rule (<see cref="Npcs"/>, <see cref="Weapons"/>) goes on Core's
    /// <see cref="Place"/> of the player (<see cref="Apply"/>), where the fight (Combat) reads it without knowing the zones.</summary>
    public sealed class Zone : IEntry
    {
        public const string NoNpcs = "none", Neutral = "neutral", Hostile = "hostile";

        public string Id { get; }
        public string Name { get; }
        /// <summary>#rrggbb.</summary>
        public string Color { get; }
        /// <summary>What the zone means for the player, one sentence (the Map screen's card).</summary>
        public string Rule { get; }
        /// <summary>Who lives there: <see cref="NoNpcs"/> (no enemies), <see cref="Neutral"/> (enemies fight only the one who hits them) or <see cref="Hostile"/> (they attack the moment their sensors see you).</summary>
        public string Npcs { get; }
        /// <summary>False: weapons are locked in the whole zone.</summary>
        public bool Weapons { get; }

        public Zone(Fields f)
        {
            Id = f.String("id"); Name = f.String("name"); Color = f.String("color"); Rule = f.String("rule"); Npcs = f.String("npcs"); Weapons = f.Bool("weapons");
            if (Color.Length != 7 || Color[0] != '#') throw f.Bad("color", $"is \"{Color}\", must be #rrggbb");
            if (Npcs != NoNpcs && Npcs != Neutral && Npcs != Hostile) throw f.Bad("npcs", $"is \"{Npcs}\", must be {NoNpcs}, {Neutral} or {Hostile}");
        }

        /// <summary>The place of a ship in this zone: its rule set on it.</summary>
        public Place Apply(Place p)
        {
            p.Zone = Id; p.Hostile = Npcs == Hostile; p.Locked = !Weapons;
            return p;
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
