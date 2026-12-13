using System.Collections.Generic;
using GD.Data;

namespace GD.Core.Sim
{
    /// <summary>A resource, one entry of data/resources.json (docs/design/02-resources.md): a mineral (src "asteroid": ore rocks in space, sold or paid
    /// for modules), salvage (src "salvage": from wrecks, kept apart from the cargo) or an alien drop (src "drop"). The colour is its glow
    /// (a rock's veins, a salvage band); <see cref="Look"/> is the rock model it has (docs/design/11-models.md → Rocks and ore), only minerals have one.</summary>
    public sealed class Resource : IEntry
    {
        public const string Asteroid = "asteroid", Salvage = "salvage", Drop = "drop";

        public string Id { get; }
        public string Name { get; }
        public string Src { get; }
        public int Tier { get; }
        public bool Real { get; }
        public string Color { get; }
        public string Where { get; }
        public string Look { get; }

        public Resource(Fields f)
        {
            Id = f.String("id"); Name = f.String("name"); Src = f.String("src"); Tier = f.Int("tier"); Real = f.Bool("real"); Color = f.String("color");
            Where = f.Has("where") ? f.String("where") : null;
            Look = f.Has("look") ? f.String("look") : null;
            if (Src != Asteroid && Src != Salvage && Src != Drop) throw f.Bad("src", $"is \"{Src}\", must be asteroid, salvage or drop");
            if (Tier < 1 || Tier > 5) throw f.Bad("tier", $"is {Tier}, must be 1 to 5");
            if (Color.Length != 7 || Color[0] != '#') throw f.Bad("color", $"is \"{Color}\", must be #rrggbb");
            if (Look != null && Src != Asteroid) throw f.Bad("look", $"is set, but only minerals have a rock look");
        }

        public static Topic<Resource> Topic() => new Topic<Resource>("resources", f => new Resource(f));

        /// <summary>The resource of that id, or null.</summary>
        public static Resource Find(DataSet data, string id)
        {
            foreach (var r in data.Get(Topic())) if (r.Id == id) return r;
            return null;
        }
    }

    /// <summary>A module kind, one entry of data/modules.json (docs/design/01-ship.md): what it does is in <see cref="Out"/> (<c>dps</c>, <c>shield</c>,
    /// <c>regen</c>, <c>cargo</c>...). What it costs in resources (<c>needs</c>) is read by the design pages only, until the lab reads it.</summary>
    public sealed class ModuleKind : IEntry
    {
        public string Id { get; }
        public string Name { get; }
        public string Cat { get; }
        public string Slot { get; }
        public int Price { get; }
        public float Use { get; }
        /// <summary>Bigger than one cell from mark 2 up.</summary>
        public bool Grows { get; }
        /// <summary>Its 3D model under Art/Models (the Fit screen's pictures); a module that grows adds its size, "_1x2".</summary>
        public string Model { get; }
        /// <summary>What it does, one sentence (the Fit screen shows it while the module is in hand).</summary>
        public string Note { get; }
        /// <summary>Where it can be fitted.</summary>
        public SlotKind Kind => Slot == "inner" ? SlotKind.Inner : Slot == "engine" ? SlotKind.Engine : SlotKind.Outer;
        public IReadOnlyDictionary<string, float> Out { get; }

        public ModuleKind(Fields f)
        {
            Id = f.String("id"); Name = f.String("name"); Cat = f.String("cat"); Slot = f.String("slot"); Price = f.Int("price"); Use = f.Float("use");
            Out = f.Numbers("out");
            Grows = f.Has("grows") && f.Bool("grows");
            Model = f.String("model");
            f.Skip("needs");
            Note = f.String("note");
            if (Slot != "inner" && Slot != "outer" && Slot != "engine") throw f.Bad("slot", $"is \"{Slot}\", must be inner, outer or engine");
        }

        /// <summary>The model of this module at a size (w × h cells).</summary>
        public string ModelOf(int w, int h) => Grows ? Model + "_" + w + "x" + h : Model;

        /// <summary>A number of its output, or 0.</summary>
        public float Of(string key) => Out.TryGetValue(key, out var v) ? v : 0f;

        public static Topic<ModuleKind> Topic() => new Topic<ModuleKind>("modules", f => new ModuleKind(f));

        /// <summary>The module of that id, or null.</summary>
        public static ModuleKind Find(DataSet data, string id)
        {
            foreach (var m in data.Get(Topic())) if (m.Id == id) return m;
            return null;
        }
    }
}
