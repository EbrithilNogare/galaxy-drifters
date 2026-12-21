using System.Collections.Generic;
using GD.Data;

namespace GD.Core.Sim
{
    /// <summary>The lamps of the models, data/lights.json (one entry, "default"; decisions 2026-12-18 "Lamps light the whole game"): a model's anchor light_&lt;kind&gt;_&lt;n&gt; is a real-time point light,
    /// no shadows, of its <see cref="Kind"/>'s colour and range in metres. One rule for every lamp: intensity = <see cref="Power"/> × range², the range in world units (metres / <see cref="CellMetres"/> × one cell
    /// in world units), so a lamp is as bright at a share of its range whatever the range (the factor was fitted to Blender's bake, card lights-compare). <see cref="CellMetres"/> must equal
    /// design/gdd-data.js art.scale.cell, the metres of a cell the models are built in. Which screens light them: Core.View's Lamps. The Sim never reads it; Core's because the Views share it.</summary>
    public sealed class LampTuning : IEntry
    {
        public const string Default = "default";

        public sealed class Kind
        {
            public string Name { get; }
            /// <summary>#rrggbb.</summary>
            public string Colour { get; }
            public float Metres { get; }

            public Kind(Fields f)
            {
                Name = f.String("kind");
                if (Name.Length == 0) throw f.Bad("kind", $"is empty");
                foreach (var c in Name) if (!char.IsLetter(c)) throw f.Bad("kind", $"is \"{Name}\": only letters, the anchor's name splits at underscores");
                Colour = f.String("colour");
                if (Colour.Length != 7 || Colour[0] != '#') throw f.Bad("colour", $"is \"{Colour}\", must be #rrggbb");
                for (int i = 1; i < 7; i++) if (!System.Uri.IsHexDigit(Colour[i])) throw f.Bad("colour", $"is \"{Colour}\", must be #rrggbb");
                Metres = f.Float("metres");
                if (!(Metres > 0f && Metres <= 100f)) throw f.Bad("metres", $"is {Metres}, must be above 0 and at most 100");
            }
        }

        public string Id { get; }
        public float CellMetres { get; }
        public float Power { get; }
        public Kind[] Kinds { get; }

        public LampTuning(Fields f)
        {
            Id = f.String("id");
            CellMetres = f.Float("cellMetres");
            if (!(CellMetres >= 0.1f && CellMetres <= 100f)) throw f.Bad("cellMetres", $"is {CellMetres}, must be 0.1 to 100");
            Power = f.Float("power");
            if (!(Power > 0f && Power <= 10f)) throw f.Bad("power", $"is {Power}, must be above 0 and at most 10");
            Kinds = f.Records("kinds", r => new Kind(r));
            if (Kinds.Length == 0) throw f.Bad("kinds", $"is empty");
            var seen = new HashSet<string>();
            foreach (var k in Kinds) if (!seen.Add(k.Name)) throw f.Bad("kinds", $"has \"{k.Name}\" twice");
        }

        /// <summary>The kind of that name, or null.</summary>
        public Kind Of(string kind)
        {
            foreach (var k in Kinds) if (k.Name == kind) return k;
            return null;
        }

        /// <summary>A lamp's range in world units, given one cell in world units.</summary>
        public float Range(Kind kind, float cellWorld) => kind.Metres / CellMetres * cellWorld;

        /// <summary>The one rule: intensity = <see cref="Power"/> × range² (world units).</summary>
        public float Intensity(float range) => Power * range * range;

        public static Topic<LampTuning> Topic() => new Topic<LampTuning>("lights", f => new LampTuning(f));

        public static LampTuning Of(DataSet data)
        {
            foreach (var e in data.Get(Topic())) if (e.Id == Default) return e;
            throw new DataException(new List<string> { $"lights.json: no entry \"{Default}\"" });
        }
    }
}
