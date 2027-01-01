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
    /// <c>regen</c>, <c>cargo</c>...). What it costs in resources on top of lode, level and parts (<c>needs</c>, by mark) is <see cref="Needs"/>.</summary>
    public sealed class ModuleKind : IEntry, ILinks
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
        /// <summary>Every mark has a model of its own, "_m2" and up (the Thruster: each mark is another engine).</summary>
        public bool MarkModels { get; }
        /// <summary>Optional: the cells it fills (x across, y down; (0, 0) always among them) when it is no rectangle: the alien modules. One that has them never grows; turned, x and y change places. null: a rectangle.</summary>
        public IReadOnlyList<(int x, int y)> Cells { get; }
        /// <summary>How many cells wide and high the box round <see cref="Cells"/> is.</summary>
        public int BoxW { get; } = 1;
        public int BoxH { get; } = 1;
        /// <summary>What it does, one sentence (the Fit screen shows it while the module is in hand).</summary>
        public string Note { get; }
        /// <summary>Optional: the technology (an id of data/technologies.json) the pilot must own before a shop sells it (<see cref="Techs"/>); null: none.</summary>
        public string Tech { get; }
        /// <summary>Optional: the one mark this module comes at; 0: every mark. Such a module shows no level, and its <see cref="Out"/> is what it gives (no factor).</summary>
        public int OnlyMark { get; }
        /// <summary>Optional: how many of it one ship carries at most; 0: as many as fit.</summary>
        public int PerShip { get; }
        public bool Comes(int mark) => OnlyMark == 0 || mark == OnlyMark;
        /// <summary>The level the player is shown of it at a mark: the mark, or 0 for none (no "M3" in its name, no level lamp lit).</summary>
        public int Level(int mark) => OnlyMark == 0 ? mark : 0;
        /// <summary>Its name as the game writes it at a mark: "Shield M2", or just the name when it has no level.</summary>
        public string NameAt(int mark) => Level(mark) > 0 ? Name + " M" + mark : Name;
        /// <summary>Where it can be fitted.</summary>
        public SlotKind Kind => Slot == "inner" ? SlotKind.Inner : Slot == "engine" ? SlotKind.Engine : SlotKind.Outer;
        /// <summary>Its letter in a save (<see cref="ModuleLetters"/>): once given, never changed.</summary>
        public char Letter { get; }
        public IReadOnlyDictionary<string, float> Out { get; }
        /// <summary>Optional: what the output is multiplied by at each mark, one number per mark (mark 1 first, always 1, never falling), instead of the general factor of data/marks.json
        /// (<see cref="Mark.FactorFor"/>). The Thruster has one: its thrust must not grow like a shield, since thrust is the whole speed. null: the general factor.</summary>
        public IReadOnlyList<float> Factors { get; }
        readonly Dictionary<string, Dictionary<string, float>> needs;

        public ModuleKind(Fields f)
        {
            Id = f.String("id"); Name = f.String("name"); Cat = f.String("cat"); Slot = f.String("slot"); Price = f.Int("price"); Use = f.Float("use");
            var letter = f.String("letter");
            if (letter.Length != 1 || letter[0] < 'A' || letter[0] > 'Z') throw f.Bad("letter", $"is \"{letter}\", must be one letter from A to Z");
            Letter = letter[0];
            Out = f.Numbers("out");
            Factors = f.Has("factors") ? f.Floats("factors") : null;
            Grows = f.Has("grows") && f.Bool("grows");
            OnlyMark = f.Has("onlyMark") ? f.Int("onlyMark") : 0;
            if (f.Has("onlyMark") && (OnlyMark < 1 || OnlyMark > 9)) throw f.Bad("onlyMark", $"is {OnlyMark}, must be a mark number from 1 to 9");
            PerShip = f.Has("perShip") ? f.Int("perShip") : 0;
            if (f.Has("perShip") && (PerShip < 1 || PerShip > 99)) throw f.Bad("perShip", $"is {PerShip}, must be 1 to 99");
            if (OnlyMark != 0 && Factors != null) throw f.Bad("factors", $"are for a module with levels: this one comes only at M{OnlyMark}");
            Model = f.String("model");
            MarkModels = f.Has("markModels") && f.Bool("markModels");
            if (f.Has("cells"))
            {
                var cells = CellsOf(f);
                Cells = cells;
                foreach (var (x, y) in cells) { BoxW = System.Math.Max(BoxW, x + 1); BoxH = System.Math.Max(BoxH, y + 1); }
            }
            needs = f.NumberMaps("needs");
            Note = f.String("note");
            Tech = f.Has("tech") ? f.String("tech") : null;
            if (Tech != null && (Tech.Length < 1 || Tech.Length > 32)) throw f.Bad("tech", $"is \"{Tech}\", must be 1 to 32 characters");
            if (Price < 0 || Price > 100_000) throw f.Bad("price", $"is {Price}, must be 0 to 100000");
            if (!(Use >= 0 && Use <= 100)) throw f.Bad("use", $"is {Use}, must be 0 to 100");
            foreach (var pair in Out)
                if (!(pair.Value >= 0 && pair.Value <= 10_000)) throw f.Bad("out", $"{pair.Key}: {pair.Value} must be 0 to 10000");
            if (Factors != null)
            {
                if (Factors.Count < 1 || Factors.Count > 9) throw f.Bad("factors", $"has {Factors.Count} numbers, must be one for each mark (1 to 9)");
                if (Factors[0] != 1f) throw f.Bad("factors", $"starts with {Factors[0]}, the first mark's factor must be 1");
                for (int i = 1; i < Factors.Count; i++)
                    if (!(Factors[i] >= Factors[i - 1] && Factors[i] <= 100f)) throw f.Bad("factors", $"mark {i + 1}: {Factors[i]} must be at least the mark before ({Factors[i - 1]}) and at most 100");
            }
            if (Slot != "inner" && Slot != "outer" && Slot != "engine") throw f.Bad("slot", $"is \"{Slot}\", must be inner, outer or engine");
            foreach (var mark in needs)
            {
                if (!int.TryParse(mark.Key, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out var number) || number < 1 || number > 9) throw f.Bad("needs", $"\"{mark.Key}\" must be a mark number from 1 to 9");
                if (!Comes(number)) throw f.Bad("needs", $"M{number}: this module comes only at M{OnlyMark}");
                foreach (var pair in mark.Value)
                    if (!(pair.Value >= 1 && pair.Value <= 1000000) || pair.Value != System.Math.Floor(pair.Value)) throw f.Bad("needs", $"M{number} {pair.Key}: {pair.Value} must be a whole number from 1 to 1000000");
            }
        }

        List<(int x, int y)> CellsOf(Fields f)
        {
            var cells = new List<(int x, int y)>();
            foreach (var c in f.Pairs("cells"))
            {
                if (c.a < 0 || c.b < 0 || c.a > 3 || c.b > 3 || cells.Contains(c)) throw f.Bad("cells", $"[{c.a}, {c.b}] must be a cell from 0 to 3, each once");
                cells.Add(c);
            }
            if (cells.Count == 0 || !cells.Exists(c => c.x == 0) || !cells.Exists(c => c.y == 0)) throw f.Bad("cells", $"must start at column 0 and at row 0");
            if (cells.Contains((0, 0)) && cells[0] != (0, 0)) throw f.Bad("cells", $"must name [0, 0] first: the first cell is where the module is put, and saves hold it");
            if (Grows || Slot != "inner") throw f.Bad("cells", $"are for a module inside the ship that does not grow");
            return cells;
        }

        /// <summary>The cell of its box the module is put by, and the one a save names: the first of its shape, so no two modules ever share it (a plus has nothing in the corner of its box, where another module may stand).</summary>
        public (int x, int y) Anchor(bool turned) => Cells == null ? (0, 0) : turned ? (Cells[0].y, Cells[0].x) : Cells[0];

        /// <summary>Does it fill that cell of its box?</summary>
        public bool Fills(int x, int y, bool turned)
        {
            if (Cells == null) return true;
            var cell = turned ? (y, x) : (x, y);
            foreach (var c in Cells) if (c == cell) return true;
            return false;
        }

        /// <summary>The model of this module at a size (w × h cells) and mark: one that grows has its own for the size ("_1x2"), and the top mark has one of its own above that ("_2x2_m4", decisions 2026-12-16).</summary>
        public string ModelOf(int w, int h, int mark = 0) => Grows ? Model + "_" + w + "x" + h + (mark >= TopModelMark ? "_m" + mark : "") : MarkModels && mark > 1 ? Model + "_m" + mark : Model;

        /// <summary>The mark that has a model of its own for a module that grows (M4).</summary>
        public const int TopModelMark = 4;

        /// <summary>The ore and salvage a module of this mark costs besides lode, level and parts: resource id and pieces (none for M1 and M2).</summary>
        public IEnumerable<(string resource, int amount)> Needs(int mark)
        {
            if (needs.TryGetValue(mark.ToString(System.Globalization.CultureInfo.InvariantCulture), out var list))
                foreach (var pair in list) yield return (pair.Key, (int)pair.Value);
        }

        public IEnumerable<(string Topic, string Id)> Links()
        {
            foreach (var mark in needs)
                foreach (var resource in mark.Value.Keys) yield return ("resources", resource);
        }

        /// <summary>Does it give thrust: an engine, the only thing that makes a ship fly.</summary>
        public bool IsEngine => Of("thrust") > 0f;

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
