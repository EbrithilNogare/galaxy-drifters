using System.Collections.Generic;
using GD.Core.Sim;
using GD.Data;

namespace GD.Features.Sol.Sim
{
    /// <summary>The ship model a pilot of another company flies, data/crews.json: its <see cref="Class"/> is a ship class of data/ships.json (the class a pilot of data/systems.json flies: its speed and size; the key "class", absent: the entry's id),
    /// the model an id under Art/Models (decisions 2026-12-13: humans outside the player's company fly the Crew family, never the player's ship set). An entry with a <see cref="Kind"/> (the key "kind": pilot, traffic, crew or traveller) is for the cast
    /// members of that kind only and wins over one without (the Wakeful, who are crews, fly their class's own model); its livery (<see cref="Color"/>, <see cref="Accent"/>: the Wakeful wear red) is put on it by the View, never on the roof (a paint of data/paints.json is the player's).
    /// A class with no entry is drawn as the class's own model. Whether a pilot is friendly is its kind in the system's cast (<see cref="CastMember.Friendly"/>), not its class. The View and Editor/SolSetup read the model.</summary>
    public sealed class Crew : IEntry, ILinks
    {
        public string Id { get; }
        public string Class { get; }
        public string Model { get; }
        /// <summary>The enemy of data/foes.json it is for (the key "foe", an alien that flies a model of its own), or null (whoever flies the class).</summary>
        public string Foe { get; }
        /// <summary>The kind of cast member it is for, or null (any).</summary>
        public CastKind? Kind { get; }
        /// <summary>The colour and accent (#rrggbb) of a livery of its own (keys "color" and "accent"), or null: the crew is as the model was built.</summary>
        public string Color { get; }
        public string Accent { get; }
        /// <summary>How much light it gets so that it stands out from its sky (key "light", 0 to 4; left out 0), and the colour of its edges (key "edge", #rrggbb).</summary>
        public float Light { get; }
        public string Edge { get; }

        public Crew(Fields f)
        {
            Id = f.String("id");
            Class = f.Has("class") ? f.String("class") : Id;
            Model = f.String("model");
            if (Model.Length == 0) throw f.Bad("model", $"is empty");
            if (f.Has("foe"))
            {
                Foe = f.String("foe");
                if (Foe.Length == 0) throw f.Bad("foe", $"is empty");
            }
            if (f.Has("kind"))
            {
                var kind = f.String("kind");
                Kind = kind == "pilot" ? CastKind.Pilot : kind == "traffic" ? CastKind.Traffic : kind == "crew" ? CastKind.Crew : kind == "traveller" ? CastKind.Traveller : throw f.Bad("kind", $"is \"{kind}\": must be pilot, traffic, crew or traveller");
            }
            if (f.Has("light"))
            {
                Light = f.Float("light"); Edge = f.String("edge");
                if (!(Light > 0f && Light <= 4f)) throw f.Bad("light", $"is {Light}, must be above 0 and at most 4");
                if (!IsHex(Edge)) throw f.Bad("edge", $"is \"{Edge}\", must be #rrggbb");
            }
            if (f.Has("color"))
            {
                Color = f.String("color"); Accent = f.String("accent");
                if (!IsHex(Color)) throw f.Bad("color", $"is \"{Color}\", must be #rrggbb");
                if (!IsHex(Accent)) throw f.Bad("accent", $"is \"{Accent}\", must be #rrggbb");
            }
        }

        static bool IsHex(string s)
        {
            if (s.Length != 7 || s[0] != '#') return false;
            for (int i = 1; i < 7; i++) if (!((s[i] >= '0' && s[i] <= '9') || (s[i] >= 'a' && s[i] <= 'f'))) return false;
            return true;
        }

        public IEnumerable<(string Topic, string Id)> Links() { yield return (Ships.Name, Class); }

        public static Topic<Crew> Topic() => new Topic<Crew>("crews", f => new Crew(f));

        /// <summary>The entry a cast member of that class and kind is drawn by: the one made for its foe, else the one for its kind, else the one for any kind, else null (the class's own model).</summary>
        public static Crew Of(DataSet data, string shipClass, CastKind kind, string foe = null)
        {
            Crew any = null, ofKind = null;
            foreach (var c in data.Get(Topic()))
            {
                if (c.Class != shipClass) continue;
                if (c.Foe != null)
                {
                    if (c.Foe == foe && (c.Kind == null || c.Kind == kind)) return c;
                    continue;
                }
                if (c.Kind == kind && ofKind == null) ofKind = c;
                if (c.Kind == null && any == null) any = c;
            }
            return ofKind ?? any;
        }

        /// <summary>What is wrong across the entries: two for the same class and the same kind (or both for any kind) would leave the look to the order of the file. Empty when all is well; <see cref="Pilots"/> refuses to start with a problem.</summary>
        public static List<string> Problems(DataSet data)
        {
            var found = new List<string>();
            var all = data.Get(Topic());
            for (int i = 0; i < all.Count; i++)
                for (int j = i + 1; j < all.Count; j++)
                    if (all[i].Class == all[j].Class && all[i].Kind == all[j].Kind && all[i].Foe == all[j].Foe)
                        found.Add($"crews.json: {all[i].Id} and {all[j].Id} are both for the class \"{all[i].Class}\" and {(all[i].Kind.HasValue ? "the kind " + all[i].Kind.Value.ToString().ToLowerInvariant() : "every kind")}: only one entry may be");
            return found;
        }

        /// <summary>The model a pilot of that ship class and kind is drawn as: its crew model, else the class itself.</summary>
        public static string ModelOf(DataSet data, string shipClass, CastKind kind = CastKind.Pilot) => Of(data, shipClass, kind)?.Model ?? shipClass;
    }
}
