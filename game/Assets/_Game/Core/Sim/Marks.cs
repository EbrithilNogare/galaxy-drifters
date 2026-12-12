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
        /// <summary>The module parts (made in the lab) a module of this mark costs on top of its coins; 0 for none.</summary>
        public int Parts { get; }

        public Mark(Fields f)
        {
            Number = f.Int("id"); Name = f.String("name"); Level = f.Int("level"); Grow = f.Float("grow"); Mult = f.Float("mult"); Price = f.Int("price");
            var size = f.Ints("size");
            if (size.Length != 2 || size[0] < 1 || size[1] < 1 || size[0] > 4 || size[1] > 4) throw f.Bad("size", $"must be two numbers from 1 to 4 (cells across, cells down)");
            W = size[0]; H = size[1];
            if (Number < 1 || Number > 9) throw f.Bad("id", $"is {Number}, must be 1 to 9");
            if (Level < 1 || Price < 1 || !(Grow > 0) || !(Mult > 0)) throw f.Bad("level", $"level, price, grow and mult must be above 0");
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

        /// <summary>How many cells wide and high a module of this kind takes at this mark (1 × 1 unless it grows).</summary>
        public (int w, int h) SizeFor(ModuleKind kind) => kind.Grows ? (W, H) : (1, 1);

        /// <summary>What its output is multiplied by.</summary>
        public float FactorFor(ModuleKind kind) => kind.Grows ? Grow : Mult;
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

    /// <summary>What a new game starts with, data/start.json (one entry, "default"; design/gdd-data.js → shipRules.start): coins, the ship flown, the module copies owned
    /// (<c>"id:mark"</c> → count) and where they are fitted (the cells are numbered as in <see cref="ShipShape"/>). The trade feature gives the coins, the fitting feature the rest.</summary>
    public sealed class StartKit : IEntry, ILinks
    {
        public const string Default = "default";

        public string Id { get; }
        public int Coins { get; }
        public string Ship { get; }
        public (string module, int mark, int count)[] Modules { get; }
        public Placed[] Fitting { get; }

        public StartKit(Fields f)
        {
            Id = f.String("id"); Coins = f.Int("coins"); Ship = f.String("ship");
            if (Coins < 0 || Coins > 1000000) throw f.Bad("coins", $"is {Coins}, must be 0 to 1000000");
            var list = new List<(string, int, int)>();
            foreach (var pair in f.Numbers("modules"))
            {
                var at = pair.Key.IndexOf(':');
                if (at < 1 || !int.TryParse(pair.Key.Substring(at + 1), out var mark)) throw f.Bad("modules", $"\"{pair.Key}\" must be a module id, a colon and a mark number");
                list.Add((pair.Key.Substring(0, at), mark, (int)pair.Value));
            }
            Modules = list.ToArray();
            Fitting = f.Records("fitting", p => new Placed(p.String("module"), p.Int("mark"), p.Int("cell")));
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
