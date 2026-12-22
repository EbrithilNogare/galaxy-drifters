using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using GD.Data;

namespace GD.Core.Sim
{
    /// <summary>The lab as the save keeps it (docs/design/12-save.md → The lab): plain data in the shapes the lab's own numbers have, with ids as text. Core knows no more of the lab than that: which ids exist and how
    /// much a level may be is the lab's to check when it loads a <see cref="LabSave"/> (it drops what it does not know and clamps what is too much). An empty list or text means "a new lab": the reader of a version 2 save makes one.</summary>
    public sealed class LabSave
    {
        /// <summary>The most jobs a queue may ever hold: the save keeps at most this many, and the lab refuses data whose queue could grow past it (the one home of the number).</summary>
        public const int MaxJobs = 16;
        /// <summary>The highest level a part of the lab may ever have: the save writes a level as one character, 0 to 9 and then a for 10 (the one home of the number).</summary>
        public const int MaxLevel = 10;
        /// <summary>The level of every collector and then every machine, in the order of the lab's data (one character each).</summary>
        public List<int> Collectors = new List<int>(), Machines = new List<int>();
        /// <summary>Whole units of gas in each tank, in the order of the collectors (the part of a unit that was still gathering is not kept).</summary>
        public List<int> Gas = new List<int>();
        public int Cells, Parts;
        /// <summary>The jobs in the queue (recipe ids, the first one is crafting) and the ticks it has left.</summary>
        public List<string> Queue = new List<string>();
        public int CraftLeft;
        /// <summary>The upgrade that runs: the part's id ("" none), the level it brings and the ticks left.</summary>
        public string Upgrade = "";
        public int UpgradeTo, UpgradeLeft;
        /// <summary>The research that runs ("" none) and its ticks left.</summary>
        public string Research = "";
        public int ResearchLeft;
        /// <summary>Topics that are done, books and drops owned and not used yet (research ids).</summary>
        public List<string> Done = new List<string>(), Books = new List<string>(), Drops = new List<string>();
        /// <summary>The zone the lab was in when it was saved ("" unknown), and when: seconds since 1970 ("0" never), so the game can work out how long it was closed.</summary>
        public string Zone = "";
        public long Saved;
    }

    /// <summary>The lab part of a save: short strings, strict reader that throws <see cref="FormatException"/> and nothing else (the same rules as <see cref="SaveText"/>).</summary>
    static class SaveLab
    {
        public const int MaxTopics = 64, MaxParts = 16;
        const string LevelChars = "0123456789a";
        /// <summary>The latest time a save may say (year 5138): a unix second count of at most 11 digits.</summary>
        public const long MaxTime = 99_999_999_999L;

        public static Json Write(LabSave l) => Json.Obj()
            .Add("lv", Json.Of(Levels(l.Collectors, "collector levels"))).Add("mv", Json.Of(Levels(l.Machines, "machine levels")))
            .Add("gas", Json.Of(SaveText.Cargo(l.Gas))).Add("cells", Num(l.Cells, "cells")).Add("parts", Num(l.Parts, "parts"))
            .Add("q", Json.Of(Ids(l.Queue, LabSave.MaxJobs, true, "queue"))).Add("qt", Num(l.CraftLeft, "craft time"))
            .Add("up", Json.Of(Running(l.Upgrade, l.UpgradeTo, l.UpgradeLeft, true))).Add("rs", Json.Of(Running(l.Research, 0, l.ResearchLeft, false)))
            .Add("done", Json.Of(Ids(l.Done, MaxTopics, false, "finished research"))).Add("books", Json.Of(Ids(l.Books, MaxTopics, false, "books")))
            .Add("drops", Json.Of(Ids(l.Drops, MaxTopics, false, "drops")))
            .Add("z", Json.Of(l.Zone.Length == 0 ? "" : SaveText.Id(l.Zone, "zone id")))
            .Add("t", Json.Of(Time(l.Saved)));

        public static LabSave Read(Json lab)
        {
            lab.Expect(JsonKind.Object);
            var l = new LabSave
            {
                Collectors = ReadLevels(lab.Need("lv").AsString(), "collector levels"), Machines = ReadLevels(lab.Need("mv").AsString(), "machine levels"),
                Gas = SaveText.ReadCargo(lab.Need("gas").AsString()),
                Cells = Count(lab.Need("cells").AsInt(), "cells"), Parts = Count(lab.Need("parts").AsInt(), "parts"),
                Queue = ReadIds(lab.Need("q").AsString(), LabSave.MaxJobs, true, "queue"), CraftLeft = Count(lab.Need("qt").AsInt(), "craft time"),
                Done = ReadIds(lab.Need("done").AsString(), MaxTopics, false, "finished research"), Books = ReadIds(lab.Need("books").AsString(), MaxTopics, false, "books"),
                Drops = ReadIds(lab.Need("drops").AsString(), MaxTopics, false, "drops"),
            };
            if (l.Gas.Count > MaxParts) throw new FormatException($"save: lab gas lists {l.Gas.Count} tanks, at most {MaxParts}");
            ReadRunning(lab.Need("up").AsString(), true, out l.Upgrade, out l.UpgradeTo, out l.UpgradeLeft);
            ReadRunning(lab.Need("rs").AsString(), false, out l.Research, out _, out l.ResearchLeft);
            var zone = lab.Need("z").AsString();
            l.Zone = zone.Length == 0 ? "" : SaveText.Id(zone, "zone id");
            l.Saved = ReadTime(lab.Need("t").AsString());
            return l;
        }

        static Json Num(int value, string what) => Json.Of(Count(value, what));
        static int Count(int value, string what) => SaveText.Number(value, 0, SaveText.MaxSingle, what);

        // ---- Levels: one character each (0-9, a = 10)

        static string Levels(IReadOnlyList<int> levels, string what)
        {
            if (levels.Count > MaxParts) throw new FormatException($"save: {what} lists {levels.Count} parts, at most {MaxParts}");
            var text = new StringBuilder();
            foreach (var v in levels) text.Append(LevelChars[SaveText.Number(v, 0, LabSave.MaxLevel, what)]);
            return text.ToString();
        }

        static List<int> ReadLevels(string text, string what)
        {
            if (text.Length > MaxParts) throw new FormatException($"save: {what} lists {text.Length} parts, at most {MaxParts}");
            var levels = new List<int>(text.Length);
            foreach (var c in text)
            {
                var level = LevelChars.IndexOf(c);
                if (level < 0) throw new FormatException($"save: {what}: '{c}' is not a level digit");
                levels.Add(level);
            }
            return levels;
        }

        // ---- Ids: a list of words separated by one space

        static string Ids(IReadOnlyList<string> ids, int max, bool repeats, string what)
        {
            if (ids.Count > max) throw new FormatException($"save: {what} lists {ids.Count} entries, at most {max}");
            var seen = new HashSet<string>();
            var text = new StringBuilder();
            foreach (var id in ids)
            {
                if (!seen.Add(SaveText.Id(id, what)) && !repeats) throw new FormatException($"save: {what} lists \"{id}\" twice");
                if (text.Length > 0) text.Append(' ');
                text.Append(id);
            }
            return text.ToString();
        }

        static List<string> ReadIds(string text, int max, bool repeats, string what)
        {
            var ids = new List<string>();
            if (text.Length == 0) return ids;
            var seen = new HashSet<string>();
            foreach (var id in text.Split(' '))
            {
                if (ids.Count == max) throw new FormatException($"save: {what} lists more than {max} entries");
                if (!seen.Add(SaveText.Id(id, what)) && !repeats) throw new FormatException($"save: {what} lists \"{id}\" twice");
                ids.Add(id);
            }
            return ids;
        }

        // ---- What runs: "id to left" (an upgrade) or "id left" (a research); nothing running is ""

        static string Running(string id, int to, int left, bool withLevel)
        {
            if (id.Length == 0) return "";
            SaveText.Id(id, "running part");
            var text = id + " ";
            if (withLevel) text += SaveText.Number(to, 2, LabSave.MaxLevel, "upgrade level").ToString(CultureInfo.InvariantCulture) + " ";
            return text + SaveText.Number(left, 1, SaveText.MaxSingle, "time left").ToString(CultureInfo.InvariantCulture);
        }

        static void ReadRunning(string text, bool withLevel, out string id, out int to, out int left)
        {
            id = ""; to = 0; left = 0;
            if (text.Length == 0) return;
            var parts = text.Split(' ');
            if (parts.Length != (withLevel ? 3 : 2)) throw new FormatException($"save: \"{text}\" needs {(withLevel ? "a part, a level and a time" : "a topic and a time")}");
            id = SaveText.Id(parts[0], "running part");
            if (withLevel) to = SaveText.Number(Plain(parts[1], "upgrade level"), 2, LabSave.MaxLevel, "upgrade level");
            left = SaveText.Number(Plain(parts[withLevel ? 2 : 1], "time left"), 1, SaveText.MaxSingle, "time left");
        }

        /// <summary>A canonical number: digits only, no leading zero, at most 10 digits (the caller checks the range).</summary>
        static int Plain(string text, string what)
        {
            if (text.Length == 0 || text.Length > 10 || (text.Length > 1 && text[0] == '0')) throw new FormatException($"save: {what}: \"{text}\" is not a plain number");
            long v = 0;
            foreach (var c in text)
            {
                if (c < '0' || c > '9') throw new FormatException($"save: {what}: \"{text}\" is not a plain number");
                v = v * 10 + (c - '0');
            }
            if (v > int.MaxValue) throw new FormatException($"save: {what}: \"{text}\" is too big");
            return (int)v;
        }

        // ---- The time of saving: unix seconds as plain text (it passes 2^31 in 2038)

        internal static string Time(long seconds)
        {
            if (seconds < 0 || seconds > MaxTime) throw new FormatException($"save: the time {seconds} is outside 0 to {MaxTime}");
            return seconds.ToString(CultureInfo.InvariantCulture);
        }

        internal static long ReadTime(string text)
        {
            if (text.Length == 0 || text.Length > 11 || (text.Length > 1 && text[0] == '0')) throw new FormatException($"save: the time \"{text}\" is not a plain number of seconds");
            long v = 0;
            foreach (var c in text)
            {
                if (c < '0' || c > '9') throw new FormatException($"save: the time \"{text}\" is not a plain number of seconds");
                v = v * 10 + (c - '0');
            }
            return v;
        }
    }
}
