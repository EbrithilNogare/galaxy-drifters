using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using GD.Core.Sim;
using GD.Data;
using NUnit.Framework;

namespace GD.Core.Sim.Tests
{
    /// <summary>What the save tests share: the repository folders, the ship grids, module kinds and resources (data/), and a save with something in every field.</summary>
    static class SaveSamples
    {
        public static string Root([CallerFilePath] string here = "")
        {
            var dir = new DirectoryInfo(Path.GetDirectoryName(here));
            while (dir != null && !File.Exists(Path.Combine(dir.FullName, "global.json"))) dir = dir.Parent;
            Assert.That(dir, Is.Not.Null, "repository root (global.json) not found");
            return dir.FullName;
        }

        /// <summary>The ship grids of data/ships.json, read by the game's own topic.</summary>
        public static Dictionary<string, ShipShape> Ships()
        {
            var files = new Dictionary<string, string> { [Sim.Ships.Name] = File.ReadAllText(Path.Combine(Root(), "data", Sim.Ships.Name + ".json")) };
            var ships = new Dictionary<string, ShipShape>();
            foreach (var s in DataSet.Load(files, new Topic[] { Sim.Ships.Topic() }).Get(Sim.Ships.Topic())) ships.Add(s.Id, s.Shape);
            Assert.That(ships.Count, Is.EqualTo(11));
            return ships;
        }

        /// <summary>The entries of a topic, read with the topics it points to (a module's costs are resources).</summary>
        static IReadOnlyList<T> Topic<T>(Topic<T> topic, params Topic[] linked) where T : IEntry
        {
            var all = new List<Topic> { topic };
            all.AddRange(linked);
            var files = new Dictionary<string, string>();
            foreach (var t in all) files[t.Name] = File.ReadAllText(Path.Combine(Root(), "data", t.Name + ".json"));
            return DataSet.Load(files, all.ToArray()).Get(topic);
        }

        /// <summary>The module ids with their slot, in the order of data/modules.json.</summary>
        public static List<(string Id, string Slot)> Modules()
        {
            var modules = new List<(string, string)>();
            foreach (var m in Topic(ModuleKind.Topic(), Resource.Topic())) modules.Add((m.Id, m.Slot));
            return modules;
        }

        /// <summary>The modules that grow from M2 up (data/modules.json → grows): only at M1 are they one cell.</summary>
        public static List<string> Growing()
        {
            var growing = new List<string>();
            foreach (var m in Topic(ModuleKind.Topic(), Resource.Topic())) if (m.Grows) growing.Add(m.Id);
            return growing;
        }

        public static int Resources() => Topic(Resource.Topic()).Count;

        public static IReadOnlyList<ModuleKind> Kinds() => Topic(ModuleKind.Topic(), Resource.Topic());

        /// <summary>The modules with the text of their file changed first.</summary>
        public static IReadOnlyList<ModuleKind> Kinds(System.Func<string, string> change)
        {
            string Read(string topic) => File.ReadAllText(Path.Combine(Root(), "data", topic + ".json"));
            var files = new Dictionary<string, string> { ["modules"] = change(Read("modules")), ["resources"] = Read("resources") };
            return DataSet.Load(files, new Topic[] { ModuleKind.Topic(), Resource.Topic() }).Get(ModuleKind.Topic());
        }

        public static ModuleLetters Letters() => new ModuleLetters(Kinds());

        public static SaveRules Rules()
        {
            var ships = Ships();
            return new SaveRules(id => ships.TryGetValue(id, out var shape) ? shape : (ShipShape?)null, Letters(), () => "sol");
        }

        /// <summary>A Nano and a Mili owned, a Micro's setup kept, a shared shield: something in every field. Every module is a valid one for
        /// its place: a Shield, Generator or Cargo grows from M2 (design/gdd-data.js → marks), so those are M1 here; the save only keeps
        /// the anchor cell, the fitting feature checks footprints.</summary>
        public static SaveData Rich()
        {
            var d = new SaveData { System = "sol", X = 12.5f, Y = -3f, Flying = "mili", Lode = 500, Antimatter = 7, Xp = 42, Level = 3, Shield = 40 };
            d.Ships.Clear();
            d.Ships.Add(new OwnedShip { Id = "nano", Paint = "steel", Hp = 80 });
            d.Ships.Add(new OwnedShip { Id = "mili", Paint = "blue", Hp = 300 });
            d.Paints.Add("blue");   // the Mili wears a paint that is owned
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
            var lab = d.Lab;   // a lab in the middle of its work: levels, gas, a queue, an upgrade and a research running, one topic done, a book and a drop waiting
            lab.Collectors.AddRange(new[] { 3, 2, 1, 0 }); lab.Machines.AddRange(new[] { 2, 1, 2, 3 }); lab.Gas.AddRange(new[] { 500, 120, 8, 0 });
            lab.Cells = 2; lab.Parts = 1; lab.Queue.AddRange(new[] { "cell", "parts", "cell" }); lab.CraftLeft = 1234;
            lab.Upgrade = "crafter"; lab.UpgradeTo = 3; lab.UpgradeLeft = 4000; lab.Research = "faster1"; lab.ResearchLeft = 300;
            lab.Done.Add("krett"); lab.Books.Add("wenna"); lab.Drops.Add("teeth"); lab.Zone = "frontier"; lab.Saved = 1765432100;
            var m = d.Missions;   // one main mission done, two contracts taken (one half handed in), the second one tracked
            m.Done.Add("night-shift"); m.Progress = 40; m.ContractsDone = 7; m.Track = "c1"; m.Step = 2;
            m.Contracts.Add(new SavedJob("iron", 150, 60, 180, 1)); m.Contracts.Add(new SavedJob("iron", 40, 0, 48, 0));
            d.Achievements.Got.AddRange(new[] { "rock1", "kill1" });   // two achievements earned and three numbers counted for them
            d.Achievements.Counts.AddRange(new[] { new SavedCount("deaths", 2), new SavedCount("kills", 1), new SavedCount("rocks", 12) });
            d.JumpDrive = true;   // the jump drive owned (version 10)
            d.Daily = new DailySave { Born = 20000, Seen = 20003, Taken = 20002, Streak = 2, Waiting = true, Unlocked = true };   // two rewards taken, the third waits
            d.Lairs.AddRange(new[] { new LairDeath("oru", 1765431000), new LairDeath("quiet", 1765432000) });   // both bosses of the Fence away (version 12)
            return d;
        }

        /// <summary>The lab at its fullest for today's data (docs/design/10-lab.md): every part at its top level, every tank full, the queue at its longest, an upgrade and a research running, every topic done or waiting.</summary>
        public static void WorstLab(LabSave l)
        {
            l.Collectors.AddRange(new[] { 10, 10, 10, 10 }); l.Machines.AddRange(new[] { 5, 5, 5, 5 }); l.Gas.AddRange(new[] { 13500, 9700, 6500, 5400 });
            l.Cells = 100; l.Parts = 99; l.Queue.AddRange(System.Linq.Enumerable.Repeat("parts", 7)); l.CraftLeft = 100_000_000;
            l.Upgrade = "hydrogen"; l.UpgradeTo = 10; l.UpgradeLeft = 2_592_000; l.Research = "faster3"; l.ResearchLeft = 2_592_000;
            l.Done.AddRange(new[] { "faster1", "faster2", "krett", "wenna", "oolm", "tesk", "teeth", "silk", "gel", "glyphs" });
            l.Books.AddRange(new[] { "krett", "wenna", "oolm", "tesk" }); l.Drops.AddRange(new[] { "teeth", "silk", "gel", "glyphs" });
            l.Zone = "badlands"; l.Saved = 1_765_432_100;
        }

        /// <summary>What <see cref="Rich"/> is written as: the format at a glance.</summary>
        public const string RichText = "{\"v\":21,\"at\":{\"sys\":\"sol\",\"x\":12.5,\"y\":-3.0,\"fly\":\"mili\"},"
            + "\"pilot\":{\"lode\":500,\"am\":7,\"xp\":42,\"level\":3,\"shield\":40,\"jump\":1},"
            + "\"ships\":[{\"id\":\"nano\",\"paint\":\"steel\",\"hp\":80},{\"id\":\"mili\",\"paint\":\"blue\",\"hp\":300}],\"paints\":\"steel blue\","
            + "\"setups\":[{\"id\":\"micro\",\"fit\":\"A100\"},{\"id\":\"mili\",\"fit\":\"A100G40aG40b\"},{\"id\":\"nano\",\"fit\":\"A100b101C102H103F104\"}],"
            + "\"stock\":\"A11 B11 C11 D34 F11 G42 H11\",\"cargo\":\"12,0,340\","
            + "\"lab\":{\"lv\":\"3210\",\"mv\":\"2123\",\"gas\":\"500,120,8\",\"cells\":2,\"parts\":1,\"q\":\"cell parts cell\",\"qt\":1234,\"up\":\"crafter 3 4000\",\"rs\":\"faster1 300\","
            + "\"done\":\"krett\",\"books\":\"wenna\",\"drops\":\"teeth\",\"z\":\"frontier\",\"t\":\"1765432100\"},"
            + "\"miss\":{\"done\":\"night-shift\",\"p\":40,\"c\":\"iron 150 60 180 1,iron 40 0 48 0\",\"cd\":7,\"tr\":\"c1\",\"st\":2},"
            + "\"ach\":{\"got\":\"rock1 kill1\",\"n\":\"deaths 2,kills 1,rocks 12\"},"
            + "\"daily\":{\"b\":20000,\"s\":20003,\"t\":20002,\"n\":2,\"w\":1,\"u\":1}" + Lairs + "}";

        /// <summary>The bosses that are away in <see cref="RichText"/>: no save before version 12 has them.</summary>
        public const string Lairs = ",\"lairs\":\"oru 1765431000,quiet 1765432000\"";
    }
}
