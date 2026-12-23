using System;
using System.Collections.Generic;
using System.Text;
using GD.Data;

namespace GD.Core.Sim
{
    /// <summary>The save: JSON with a version number (docs/architecture.md → Save, format: docs/design/12-save.md). It holds what the player
    /// owns and has done (<see cref="SaveData"/>) and never the world. Written and read through GD.Data's JSON tree, field by field, with no
    /// reflection; the long repeated parts are short strings (<see cref="SaveText"/>).</summary>
    public static class Save
    {
        /// <summary>The most bytes (UTF-8) a save may have: the device and the server (<c>PUT /save</c>, MAX_SAVE_BYTES in server/src/save.ts;
        /// a check keeps the two equal) both refuse more. The worst case of the game is about a quarter of it (a test measures it).</summary>
        public const int MaxBytes = 16 * 1024;

        /// <summary>The highest level a save holds.</summary>
        public const int MaxLevel = 1000;
        /// <summary>The most a single number may be (lode, XP, HP, shield): never summed with a list.</summary>
        public const int MaxSingle = 1_000_000_000;
        /// <summary>The most one entry of a list may be (a stock count, a cargo amount): with at most 64 entries (cargo) or 32 (stock: 8 kinds x
        /// 4 marks) a sum over the list stays far under the int limit, so no hostile number can overflow one.</summary>
        public const int MaxCount = 10_000_000;
        /// <summary>The most paints a save may own (the game has 6: a data check keeps the list inside).</summary>
        public const int MaxPaints = 16;
        /// <summary>The most lairs whose boss is away a save may list: the game has 8 in all (design/gdd-data.js bosses).</summary>
        public const int MaxLairs = 8;

        /// <summary>The game's upgrade steps: version 1 (the Sim's world) becomes version 2 (the player's things), version 2 becomes version 3 (the lab joins), version 3 becomes version 4 (missions join), version 4 becomes version 5 (achievements join), version 5 becomes version 6 (coins are called lode, antimatter joins), version 6 becomes version 7 (the missions keep the step of the teaching chain), version 7 becomes version 8 (the paints owned), version 8 becomes version 9 (the daily reward), version 9 becomes version 10 (the jump drive), version 10 becomes version 11 (lab levels up to 10), version 11 becomes version 12 (the bosses that are away), and so on: each step says what it adds.</summary>
        public static SaveUpgrades Upgrades => new SaveUpgrades(SaveSteps.V1ToV2, SaveSteps.V2ToV3, SaveSteps.V3ToV4, SaveSteps.V4ToV5, SaveSteps.V5ToV6, SaveSteps.V6ToV7, SaveSteps.V7ToV8, SaveSteps.V8ToV9, SaveSteps.V9ToV10, SaveSteps.V10ToV11, SaveSteps.V11ToV12, SaveSteps.V12ToV13, SaveSteps.V13ToV14, SaveSteps.V14ToV15, SaveSteps.V15ToV16);

        /// <summary>Writes a save of today's version and reads it back with the same <paramref name="rules"/>, so a save that the game would
        /// refuse to load is never written: it throws <see cref="FormatException"/> instead (a bad id, a count out of range, a cell outside the
        /// ship, more modules in a setup than owned) and <see cref="InvalidOperationException"/> when the text would be over <see cref="MaxBytes"/>.</summary>
        public static string Write(SaveData d, SaveRules rules)
        {
            var ships = Json.Arr();
            foreach (var s in d.Ships)
                ships.Add(Json.Obj().Add("id", Json.Of(SaveText.Id(s.Id, "ship id"))).Add("paint", Json.Of(SaveText.Id(s.Paint, "paint id"))).Add("hp", Count(s.Hp, "ship hp")));
            var setups = Json.Arr();
            var sorted = new List<ShipSetup>(d.Setups);
            sorted.Sort((a, b) => string.CompareOrdinal(a.Ship, b.Ship));
            foreach (var s in sorted)
                setups.Add(Json.Obj().Add("id", Json.Of(SaveText.Id(s.Ship, "ship id"))).Add("fit", Json.Of(SaveText.Fitting(s.Fitting))));
            var at = Json.Obj().Add("sys", Json.Of(SaveText.Id(d.System.Length > 0 ? d.System : rules.StartSystem, "system id"))).Add("x", Json.Of(SaveText.Finite(d.X, "x")))
                .Add("y", Json.Of(SaveText.Finite(d.Y, "y"))).Add("fly", Json.Of(SaveText.Id(d.Flying, "ship flown")));
            if (!string.IsNullOrEmpty(d.Home)) at.Add("home", Json.Of(SaveText.Id(d.Home, "home system id")));   // optional: an old save has none
            if (!string.IsNullOrEmpty(d.Back))
                at.Add("back", Json.Obj().Add("sys", Json.Of(SaveText.Id(d.Back, "system to go back to"))).Add("x", Json.Of(SaveText.Finite(d.BackX, "back x"))).Add("y", Json.Of(SaveText.Finite(d.BackY, "back y"))));
            var tree = Json.Obj()
                .Add("v", Json.Of(Upgrades.Current))
                .Add("at", at)
                .Add("pilot", Json.Obj().Add("lode", Count(d.Lode, "lode")).Add("am", Count(d.Antimatter, "antimatter")).Add("xp", Count(d.Xp, "xp"))
                    .Add("level", Json.Of(SaveText.Number(d.Level, 1, MaxLevel, "level"))).Add("shield", Count(d.Shield, "shield")).Add("jump", Json.Of(d.JumpDrive ? 1 : 0)))
                .Add("ships", ships)
                .Add("paints", Json.Of(SavePaints.Write(d.Paints)))
                .Add("setups", setups)
                .Add("stock", Json.Of(SaveText.Stock(d.Stock)))
                .Add("cargo", Json.Of(SaveText.Cargo(d.Cargo)))
                .Add("lab", SaveLab.Write(d.Lab))
                .Add("miss", SaveMissions.Write(d.Missions ?? new MissionsSave()))
                .Add("ach", SaveAchievements.Write(d.Achievements ?? new AchievementsSave()))
                .Add("daily", SaveDaily.Write(d.Daily ?? new DailySave()));
            if (d.Lairs != null && d.Lairs.Count > 0) tree.Add("lairs", Json.Of(SaveLairs.Write(d.Lairs)));   // optional: nobody is away
            if (d.Skills != null && !d.Skills.IsEmpty) tree.Add("skills", Json.Of(SaveSkills.Write(d.Skills)));   // optional: nothing learned
            if (!string.IsNullOrEmpty(d.Sound)) tree.Add("snd", Json.Of(SaveSteps.Sound(d.Sound)));   // optional: never changed
            if (d.Pieces != null && d.Pieces.Count > 0) tree.Add("pieces", Json.Of(SaveBooks.Write(d.Pieces, SaveBooks.MaxRaces, "book pieces")));   // optional: none found
            if (d.Finds != null && d.Finds.Count > 0) tree.Add("finds", Json.Of(SaveBooks.Write(d.Finds, SaveBooks.MaxFinds, "places emptied")));
            var text = tree.ToString();
            int bytes = Encoding.UTF8.GetByteCount(text);
            if (bytes > MaxBytes) throw new InvalidOperationException($"the save has {bytes} bytes, the limit is {MaxBytes}");
            try { Read(text, rules); }
            catch (FormatException e) { throw new FormatException("save: the game would not load what was written: " + e.Message, e); }
            return text;
        }

        static Json Count(int value, string what) => Json.Of(SaveText.Number(value, 0, SaveText.MaxSingle, what));

        /// <summary>Reads a save, upgrading an old version first. A save that is unknown, broken or hostile throws <see cref="FormatException"/>
        /// and nothing else. <paramref name="rules"/> says which ships exist and how big their grids are.</summary>
        public static SaveData Read(string json, SaveRules rules, SaveUpgrades upgrades = null)
        {
            try { return ReadInto(json ?? throw new FormatException("save is missing (null)"), rules, upgrades ?? Upgrades); }
            catch (JsonException e) { throw new FormatException("save is broken: " + e.Message, e); }
            catch (Exception e) when (e is ArgumentException || e is InvalidOperationException || e is OverflowException || e is IndexOutOfRangeException)
            {
                throw new FormatException("save is broken: " + e.Message, e);
            }
        }

        static SaveData ReadInto(string json, SaveRules rules, SaveUpgrades upgrades)
        {
            // A character is at least one byte, so a longer text is refused without counting; the byte count is the real limit.
            int bytes = json.Length > MaxBytes ? json.Length : Encoding.UTF8.GetByteCount(json);
            if (bytes > MaxBytes) throw new FormatException($"save is {(json.Length > MaxBytes ? "at least " : "")}{bytes} bytes, the limit is {MaxBytes}");
            var save = Json.Parse(json, maxLength: MaxBytes);
            save.Expect(JsonKind.Object);
            upgrades.Upgrade(save);

            var d = new SaveData();
            var at = save.Need("at");
            d.System = SaveText.Id(at.Need("sys").AsString(), "system id");
            d.X = at.Need("x").AsFloat();
            d.Y = at.Need("y").AsFloat();
            d.Flying = SaveText.Id(at.Need("fly").AsString(), "ship flown");
            if (at.Has("home")) d.Home = SaveText.Id(at.Need("home").AsString(), "home system id");
            if (at.Has("back"))
            {
                var back = at.Need("back");
                d.Back = SaveText.Id(back.Need("sys").AsString(), "system to go back to");
                d.BackX = back.Need("x").AsFloat(); d.BackY = back.Need("y").AsFloat();
            }

            var pilot = save.Need("pilot");
            d.Lode = Single(pilot.Need("lode"), "lode");
            d.Antimatter = Single(pilot.Need("am"), "antimatter");
            d.Xp = Single(pilot.Need("xp"), "xp");
            d.Level = SaveText.Number(pilot.Need("level").AsInt(), 1, MaxLevel, "level");
            d.Shield = Single(pilot.Need("shield"), "shield");
            d.JumpDrive = SaveText.Number(pilot.Need("jump").AsInt(), 0, 1, "jump drive") == 1;

            d.Ships.Clear();
            var owned = new HashSet<string>();
            foreach (var s in save.Need("ships").Items)
            {
                var ship = new OwnedShip { Id = SaveText.Id(s.Need("id").AsString(), "ship id"), Paint = SaveText.Id(s.Need("paint").AsString(), "paint id"), Hp = Single(s.Need("hp"), "ship hp") };
                if (rules.Ship(ship.Id) == null) throw new FormatException($"save: {s.Path}: there is no ship class \"{ship.Id}\"");
                if (!owned.Add(ship.Id)) throw new FormatException($"save: {s.Path}: the ship class \"{ship.Id}\" is owned twice");
                d.Ships.Add(ship);
            }
            d.Paints = SavePaints.Read(save.Need("paints").AsString());
            if (!owned.Contains(d.Flying)) throw new FormatException($"save: at.fly \"{d.Flying}\" is not a ship owned");

            d.Stock = SaveText.ReadStock(save.Need("stock").AsString());
            var copies = new Dictionary<string, int>();
            foreach (var s in d.Stock) copies[s.Module + s.Mark] = s.Count;
            var classes = new HashSet<string>();
            foreach (var s in save.Need("setups").Items)
            {
                var setup = new ShipSetup { Ship = SaveText.Id(s.Need("id").AsString(), "ship id") };
                var shape = rules.Ship(setup.Ship) ?? throw new FormatException($"save: {s.Path}: there is no ship class \"{setup.Ship}\"");
                if (!classes.Add(setup.Ship)) throw new FormatException($"save: {s.Path}: the ship class \"{setup.Ship}\" has two setups");
                setup.Fitting = SaveText.ReadFitting(s.Need("fit").AsString(), shape, s.Path + ".fit");
                var used = new Dictionary<string, int>();
                foreach (var p in setup.Fitting)
                {
                    used.TryGetValue(p.Module + p.Mark, out int n);
                    used[p.Module + p.Mark] = ++n;
                    copies.TryGetValue(p.Module + p.Mark, out int have);
                    if (n > have) throw new FormatException($"save: {s.Path}: uses {n} {p.Module} of mark {p.Mark}, only {have} owned");
                }
                d.Setups.Add(setup);
            }
            d.Cargo = SaveText.ReadCargo(save.Need("cargo").AsString());
            d.Lab = SaveLab.Read(save.Need("lab"));
            d.Missions = SaveMissions.Read(save.Need("miss"));
            d.Achievements = SaveAchievements.Read(save.Need("ach"));
            d.Daily = SaveDaily.Read(save.Need("daily"));
            if (save.Has("lairs")) d.Lairs = SaveLairs.Read(save.Need("lairs").AsString());
            if (save.Has("skills")) d.Skills = SaveSkills.Read(save.Need("skills").AsString());
            if (save.Has("snd")) d.Sound = SaveSteps.Sound(save.Need("snd").AsString());
            if (save.Has("pieces")) d.Pieces = SaveBooks.Read(save.Need("pieces").AsString(), SaveBooks.MaxRaces, "book pieces");
            if (save.Has("finds")) d.Finds = SaveBooks.Read(save.Need("finds").AsString(), SaveBooks.MaxFinds, "places emptied");
            return d;
        }

        static int Single(Json number, string what) => SaveText.Number(number.AsInt(), 0, SaveText.MaxSingle, what);
    }
}
