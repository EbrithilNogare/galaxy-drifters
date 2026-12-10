using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using GD.Core.Sim;
using NUnit.Framework;

namespace GD.Core.Sim.Tests
{
    /// <summary>What the save tests share: the repository folders, the ship grids and module kinds read from design/gdd-data.js (the data
    /// path of the tests until ships and modules move to data/), and a save with something in every field.</summary>
    static class SaveSamples
    {
        public static string Root([CallerFilePath] string here = "")
        {
            var dir = new DirectoryInfo(Path.GetDirectoryName(here));
            while (dir != null && !File.Exists(Path.Combine(dir.FullName, "global.json"))) dir = dir.Parent;
            Assert.That(dir, Is.Not.Null, "repository root (global.json) not found");
            return dir.FullName;
        }

        /// <summary>The lines of one list of design/gdd-data.js, between "  name: [" and "  ]," (lists are indented two spaces).</summary>
        static string Block(string name)
        {
            var text = File.ReadAllText(Path.Combine(Root(), "design", "gdd-data.js"));
            int start = text.IndexOf("\n  " + name + ": [", System.StringComparison.Ordinal);
            Assert.That(start, Is.GreaterThan(0), name + " not found in design/gdd-data.js");
            return text.Substring(start, text.IndexOf("\n  ],", start, System.StringComparison.Ordinal) - start);
        }

        public static Dictionary<string, ShipShape> Ships()
        {
            var ships = new Dictionary<string, ShipShape>();
            foreach (Match m in Regex.Matches(Block("ships"), @"\{ id: ""(\w+)"".*?floors: (\d+), w: (\d+), h: (\d+), engines: (\d+), outer: (\d+)"))
                ships.Add(m.Groups[1].Value, new ShipShape(int.Parse(m.Groups[2].Value), int.Parse(m.Groups[3].Value), int.Parse(m.Groups[4].Value),
                    int.Parse(m.Groups[5].Value), int.Parse(m.Groups[6].Value)));
            Assert.That(ships.Count, Is.EqualTo(11));
            return ships;
        }

        /// <summary>The module ids with their slot, in the order of design/gdd-data.js.</summary>
        public static List<(string Id, string Slot)> Modules()
        {
            var modules = new List<(string, string)>();
            foreach (Match m in Regex.Matches(Block("modules"), @"\{ id: ""(\w+)"".*?slot: ""(\w+)"""))
                modules.Add((m.Groups[1].Value, m.Groups[2].Value));
            return modules;
        }

        /// <summary>The modules that grow from M2 up (design/gdd-data.js → modules[].grows): only at M1 are they one cell.</summary>
        public static List<string> Growing()
        {
            var growing = new List<string>();
            foreach (Match m in Regex.Matches(Block("modules"), @"\{ id: ""(\w+)"".*?grows: true")) growing.Add(m.Groups[1].Value);
            return growing;
        }

        public static int Resources() => Regex.Matches(Block("resources"), @"\{ id: ""(\w+)"", name").Count;

        public static SaveRules Rules()
        {
            var ships = Ships();
            return new SaveRules(id => ships.TryGetValue(id, out var shape) ? shape : (ShipShape?)null);
        }

        /// <summary>A Nano and a Mili owned, a Micro's setup kept, a shared shield: something in every field. Every module is a valid one for
        /// its place: a Shield, Generator or Cargo grows from M2 (design/gdd-data.js → marks), so those are M1 here; the save only keeps
        /// the anchor cell, the fitting feature checks footprints.</summary>
        public static SaveData Rich()
        {
            var d = new SaveData { System = "sol", X = 12.5f, Y = -3f, Flying = "mili", Coins = 500, Xp = 42, Level = 3, Shield = 40 };
            d.Ships.Clear();
            d.Ships.Add(new OwnedShip { Id = "nano", Paint = "steel", Hp = 80 });
            d.Ships.Add(new OwnedShip { Id = "mili", Paint = "blue", Hp = 300 });
            var nano = new ShipSetup { Ship = "nano" };
            nano.Fitting.AddRange(new[]
            {
                new Placed("thruster", 1, 3), new Placed("shield", 1, 0), new Placed("generator", 1, 1, turned: true), new Placed("cargo", 1, 2), new Placed("laser", 1, 4),
            });
            var mili = new ShipSetup { Ship = "mili" };
            mili.Fitting.AddRange(new[] { new Placed("heavy", 4, 10), new Placed("shield", 1, 0), new Placed("heavy", 4, 11) });
            var micro = new ShipSetup { Ship = "micro" };   // not owned: its setup is kept
            micro.Fitting.Add(new Placed("shield", 1, 0));
            d.Setups.AddRange(new[] { nano, mili, micro });
            // One shield serves the setups of all three ships (a copy may sit in many setups); two heavy lasers are needed by the Mili at once.
            d.Stock.AddRange(new[]
            {
                new Stocked("heavy", 4, 2), new Stocked("shield", 1, 1), new Stocked("generator", 1, 1), new Stocked("cargo", 1, 1),
                new Stocked("repair", 3, 4), new Stocked("laser", 1, 1), new Stocked("thruster", 1, 1),
            });
            d.Cargo.AddRange(new[] { 12, 0, 340, 0, 0 });
            return d;
        }

        /// <summary>What <see cref="Rich"/> is written as: the format at a glance.</summary>
        public const string RichText = "{\"v\":2,\"at\":{\"sys\":\"sol\",\"x\":12.5,\"y\":-3.0,\"fly\":\"mili\"},"
            + "\"pilot\":{\"coins\":500,\"xp\":42,\"level\":3,\"shield\":40},"
            + "\"ships\":[{\"id\":\"nano\",\"paint\":\"steel\",\"hp\":80},{\"id\":\"mili\",\"paint\":\"blue\",\"hp\":300}],"
            + "\"setups\":[{\"id\":\"micro\",\"fit\":\"A100\"},{\"id\":\"mili\",\"fit\":\"A100G40aG40b\"},{\"id\":\"nano\",\"fit\":\"A100b101C102H103F104\"}],"
            + "\"stock\":\"A11 B11 C11 D34 F11 G42 H11\",\"cargo\":\"12,0,340\"}";
    }
}
