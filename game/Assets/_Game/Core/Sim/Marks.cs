using System.Collections.Generic;
using GD.Data;

namespace GD.Core.Sim
{
    /// <summary>A module level M1 to M4, one entry of data/marks.json (docs/design/01-ship.md → Levels, Costs). A module that <see cref="ModuleKind.Grows"/> (shield, generator, cargo) takes
    /// <see cref="W"/> × <see cref="H"/> cells and gives <see cref="Grow"/> times its M1 output; any other stays 1 × 1 and gives <see cref="Mult"/> times. <see cref="Price"/> multiplies the module's price.
    /// Its id is its number as text.</summary>
    public sealed class Mark : IEntry
    {
        public string Id => Number.ToString(System.Globalization.CultureInfo.InvariantCulture);
        public int Number { get; }
        public string Name { get; }
        /// <summary>The player level it needs.</summary>
        public int Level { get; }
        public int W { get; }
        public int H { get; }
        public float Grow { get; }
        public float Mult { get; }
        public int Price { get; }
        /// <summary>The module parts (made in the lab) a module of this mark costs on top of its lode; 0 for none.</summary>
        public int Parts { get; }

        public Mark(Fields f)
        {
            Number = f.Int("id"); Name = f.String("name"); Level = f.Int("level"); Grow = f.Float("grow"); Mult = f.Float("mult"); Price = f.Int("price");
            var size = f.Ints("size");
            if (size.Length != 2 || size[0] < 1 || size[1] < 1 || size[0] > 4 || size[1] > 4) throw f.Bad("size", $"must be two numbers from 1 to 4 (cells across, cells down)");
            W = size[0]; H = size[1];
            if (Number < 1 || Number > 9) throw f.Bad("id", $"is {Number}, must be 1 to 9");
            if (Level < 1 || Level > 500) throw f.Bad("level", $"is {Level}, must be 1 to 500");
            if (Price < 1 || Price > 100_000) throw f.Bad("price", $"is {Price}, must be 1 to 100000");
            if (!(Grow > 0 && Grow <= 100)) throw f.Bad("grow", $"is {Grow}, must be above 0 and at most 100");
            if (!(Mult > 0 && Mult <= 100)) throw f.Bad("mult", $"is {Mult}, must be above 0 and at most 100");
            f.Skip("color");
            Parts = f.Has("parts") ? f.Int("parts") : 0;
            if (Parts < 0 || Parts > 99) throw f.Bad("parts", $"is {Parts}, must be 0 to 99");
        }

        public static Topic<Mark> Topic() => new Topic<Mark>("marks", f => new Mark(f));

        /// <summary>The mark of that number, or null.</summary>
        public static Mark Find(DataSet data, int number)
        {
            foreach (var m in data.Get(Topic())) if (m.Number == number) return m;
            return null;
        }

        /// <summary>How many cells wide and high a module of this kind takes at this mark (1 × 1 unless it grows or has a shape of its own: then the box round it).</summary>
        public (int w, int h) SizeFor(ModuleKind kind) => kind.Grows ? (W, H) : (kind.BoxW, kind.BoxH);

        /// <summary>What the module's output is multiplied by at this mark: 1 for one that comes at one mark only (<see cref="ModuleKind.OnlyMark"/>), else its own <see cref="ModuleKind.Factors"/> when it has them (a mark past the last one takes the last), else <see cref="Grow"/> or <see cref="Mult"/>.</summary>
        public float FactorFor(ModuleKind kind) => kind.OnlyMark != 0 ? 1f : kind.Factors != null ? kind.Factors[System.Math.Min(Number, kind.Factors.Count) - 1] : kind.Grows ? Grow : Mult;
    }

    /// <summary>A kind of module, for the colour of its drawers (design/gdd-data.js → categories): one entry of data/categories.json.</summary>
    public sealed class Category : IEntry
    {
        public string Id { get; }
        public string Name { get; }
        public string Color { get; }

        public Category(Fields f)
        {
            Id = f.String("id"); Name = f.String("name"); Color = f.String("color");
            if (Color.Length != 7 || Color[0] != '#') throw f.Bad("color", $"is \"{Color}\", must be #rrggbb");
        }

        public static Topic<Category> Topic() => new Topic<Category>("categories", f => new Category(f));
    }

    /// <summary>What a new game starts with, data/start.json (one entry, "default"; design/gdd-data.js → shipRules.start): lode, the ship flown, the module copies owned
    /// (<c>"id:mark"</c> → count), the star system a new game starts in (<see cref="SystemId"/>) and where the modules are fitted (the cells are numbered as in <see cref="ShipShape"/>). The trade feature gives the lode, the fitting feature the rest.</summary>
    public sealed class StartKit : IEntry, ILinks
    {
        public const string Default = "default";

        public string Id { get; }
        public int Lode { get; }
        public string Ship { get; }
        /// <summary>The star system a new game starts in, an id of a system (Core's own default for a new save, as SaveData's was; a save names its own). The feature that lays systems out throws when it builds a Sim for an id it does not have (<c>SolFeature.Entry</c>).</summary>
        public string SystemId { get; }
        public (string module, int mark, int count)[] Modules { get; }
        public Placed[] Fitting { get; }

        public StartKit(Fields f)
        {
            Id = f.String("id"); Lode = f.Int("lode"); Ship = f.String("ship"); SystemId = f.String("system");
            if (Lode < 0 || Lode > 1000000) throw f.Bad("lode", $"is {Lode}, must be 0 to 1000000");
            var list = new List<(string, int, int)>();
            foreach (var pair in f.Numbers("modules"))
            {
                var at = pair.Key.IndexOf(':');
                if (at < 1 || !int.TryParse(pair.Key.Substring(at + 1), out var mark)) throw f.Bad("modules", $"\"{pair.Key}\" must be a module id, a colon and a mark number");
                if (!(pair.Value >= 0 && pair.Value <= 1000) || pair.Value != System.Math.Floor(pair.Value)) throw f.Bad("modules", $"\"{pair.Key}\": {pair.Value} must be a whole number from 0 to 1000");
                list.Add((pair.Key.Substring(0, at), mark, (int)pair.Value));
            }
            Modules = list.ToArray();
            Fitting = f.Records("fitting", p => new Placed(p.String("module"), Within(p, "mark", 1, 9), Within(p, "cell", 0, 100_000)));
        }

        static int Within(Fields f, string name, int least, int most)
        {
            var v = f.Int(name);
            return v >= least && v <= most ? v : throw f.Bad(name, $"is {v}, must be {least} to {most}");
        }

        public System.Collections.Generic.IEnumerable<(string Topic, string Id)> Links()
        {
            yield return (Ships.Name, Ship);
            foreach (var m in Modules) { yield return ("modules", m.module); yield return ("marks", m.mark.ToString(System.Globalization.CultureInfo.InvariantCulture)); }
            foreach (var p in Fitting) yield return ("modules", p.Module);
        }

        public static Topic<StartKit> Topic() => new Topic<StartKit>("start", f => new StartKit(f));

        public static StartKit Of(DataSet data)
        {
            foreach (var e in data.Get(Topic())) if (e.Id == Default) return e;
            throw new DataException(new[] { "start.json: no entry \"default\"" });
        }
    }
}
