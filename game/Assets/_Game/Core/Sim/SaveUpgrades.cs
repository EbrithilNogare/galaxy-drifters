using System;
using System.Collections.Generic;
using GD.Data;

namespace GD.Core.Sim
{
    /// <summary>The steps that bring an old save up to today's format, one per version: step i turns version i+1 into i+2.
    /// A step edits the JSON tree in place. Never edit a step after release: add a new one (old saves in tests/saves/ must keep loading).
    /// Version 1 called its version number "version", version 2 on call it "v".</summary>
    public sealed class SaveUpgrades
    {
        public delegate void Step(Json save);

        readonly Step[] steps;

        public SaveUpgrades(params Step[] steps) { this.steps = steps; }

        /// <summary>The version a save has after all steps: today's format.</summary>
        public int Current => steps.Length + 1;

        /// <summary>The version a save says it has, from "v" or, in the first format, "version".</summary>
        public static int VersionOf(Json save)
        {
            save.Expect(JsonKind.Object);
            return (save["v"] ?? save["version"] ?? throw new FormatException("save has no version")).AsInt();
        }

        public Json Upgrade(Json save)
        {
            int version = VersionOf(save);
            if (version < 1 || version > Current) throw new FormatException($"save version {version} is unknown (this game reads 1 to {Current})");
            for (; version < Current; version++)
            {
                steps[version - 1](save);
                save.Remove("version");
                save.Set("v", Json.Of(version + 1));
            }
            return save;
        }
    }

    /// <summary>The upgrade steps of the game itself.</summary>
    static partial class SaveSteps
    {
        /// <summary>Version 1 saved the Sim's world (tick, random state, every entity's body: only the drift test world ever wrote it).
        /// Version 2 saves the player's things only. What a version 1 save becomes: a new pilot (500 coins, a Nano, no modules) at the position
        /// of entity 1, the player's body (the origin when there is none); the rest of the world is dropped, because it is made from the seed.
        /// Frozen: the numbers below are the start of design/gdd-data.js at the time, not today's.</summary>
        public static void V1ToV2(Json save)
        {
            float x = 0, y = 0;
            var entities = save["entities"];
            if (entities != null && entities.Kind == JsonKind.Array)
                foreach (var e in entities.Items)
                {
                    if (e.Kind != JsonKind.Object || e["id"]?.Kind != JsonKind.Number || e["id"].AsInt() != 1) continue;
                    var pos = e["body"]?["pos"];
                    if (pos != null && pos.Kind == JsonKind.Array && pos.Count == 2 && pos.Items[0].Kind == JsonKind.Number && pos.Items[1].Kind == JsonKind.Number)
                    {
                        x = pos.Items[0].AsFloat();
                        y = pos.Items[1].AsFloat();
                    }
                }
            foreach (var key in new List<string>(save.Keys)) save.Remove(key);
            var nano = Json.Obj().Add("id", Json.Of("nano")).Add("paint", Json.Of("steel")).Add("hp", Json.Of(100));
            save.Add("at", Json.Obj().Add("sys", Json.Of("sol")).Add("x", Json.Of(x)).Add("y", Json.Of(y)).Add("fly", Json.Of("nano")))
                .Add("pilot", Json.Obj().Add("coins", Json.Of(500)).Add("xp", Json.Of(0)).Add("level", Json.Of(1)).Add("shield", Json.Of(0)))
                .Add("ships", Json.Arr().Add(nano))
                .Add("setups", Json.Arr())
                .Add("stock", Json.Of(""))
                .Add("cargo", Json.Of(""));
        }

        /// <summary>Version 3 saves the lab too (docs/design/12-save.md). A version 2 save has none: it gets a new lab (empty texts mean a new lab; see <see cref="LabSave"/>). Frozen: it writes its own literal.</summary>
        public static void V2ToV3(Json save) => save.Add("lab", Json.Obj().Add("lv", Json.Of("")).Add("mv", Json.Of("")).Add("gas", Json.Of("")).Add("cells", Json.Of(0)).Add("parts", Json.Of(0)).Add("q", Json.Of("")).Add("qt", Json.Of(0))
            .Add("up", Json.Of("")).Add("rs", Json.Of("")).Add("done", Json.Of("")).Add("books", Json.Of("")).Add("drops", Json.Of("")).Add("z", Json.Of("")).Add("t", Json.Of("0")));

        /// <summary>Version 4 saves the missions (docs/design/12-save.md). A version 3 save has none: nothing done, no contracts, the main mission tracked. Frozen: it writes its own literal.</summary>
        public static void V3ToV4(Json save) => save.Add("miss", Json.Obj().Add("done", Json.Of("")).Add("p", Json.Of(0)).Add("c", Json.Of("")).Add("cd", Json.Of(0)).Add("tr", Json.Of("m")));

        /// <summary>Version 5 saves the achievements (docs/design/12-save.md). A version 4 save has none: nothing earned, nothing counted. Frozen: it writes its own literal.</summary>
        public static void V4ToV5(Json save) => save.Add("ach", Json.Obj().Add("got", Json.Of("")).Add("n", Json.Of("")));

        /// <summary>Version 6: the currency "coins" is called Lode (<c>pilot.coins</c> becomes <c>pilot.lode</c>, same number) and the premium currency Antimatter joins (<c>pilot.am</c>, none owned).
        /// Frozen: it writes its own literals. A pilot object that is missing or not an object is left for the reader to refuse.</summary>
        public static void V5ToV6(Json save)
        {
            var pilot = save["pilot"];
            if (pilot == null || pilot.Kind != JsonKind.Object) return;
            if (pilot["lode"] != null) throw new FormatException("save: a version 5 save names the currency pilot.coins, but this one has pilot.lode too");
            if (pilot["am"] != null) throw new FormatException("save: pilot.am (Antimatter) came in version 6, but this version 5 save has it");
            var coins = pilot["coins"];
            if (coins != null) { pilot.Remove("coins"); pilot.Add("lode", coins); }
            pilot.Add("am", Json.Of(0));
        }

        /// <summary>Version 7 saves the step of the main mission's teaching chain (<c>miss.st</c>, docs/design/12-save.md). A version 6 save gets the end of any chain (1000): a player who is past the first minutes is never taught again.
        /// Frozen: it writes its own literal. A <c>miss</c> that is missing or not an object is left for the reader to refuse.</summary>
        public static void V6ToV7(Json save)
        {
            var miss = save["miss"];
            if (miss == null || miss.Kind != JsonKind.Object) return;
            if (miss["st"] != null) throw new FormatException("save: miss.st (the teaching step) came in version 7, but this version 6 save has it");
            miss.Add("st", Json.Of(1000));
        }

        /// <summary>Version 8 saves the paints owned (<c>paints</c>, ids joined by spaces, docs/design/12-save.md). A version 7 save owns the free one, steel. Frozen: it writes its own literal.</summary>
        public static void V7ToV8(Json save)
        {
            save.Expect(JsonKind.Object);
            if (save["paints"] != null) throw new FormatException("save: paints came in version 8, but this version 7 save has it");
            save.Add("paints", Json.Of("steel"));
        }

        /// <summary>Version 9 saves the daily reward (<c>daily</c>, docs/design/12-save.md): nothing taken, nothing waiting. When a main mission is already done (<c>miss.done</c> is not empty) it is unlocked and its first day is day 1 of the calendar (b and s = 1, long ago): the player's next start
        /// brings the first reward, a player past the first mission is not made to wait for "tomorrow". Otherwise no day is seen yet. Frozen: it writes its own literal. A <c>miss</c> that is missing or not an object leaves it locked, for the reader to refuse.</summary>
        public static void V8ToV9(Json save)
        {
            save.Expect(JsonKind.Object);
            if (save["daily"] != null) throw new FormatException("save: daily came in version 9, but this version 8 save has it");
            var done = save["miss"] != null && save["miss"].Kind == JsonKind.Object && save["miss"]["done"] != null && save["miss"]["done"].Kind == JsonKind.String && save["miss"]["done"].AsString().Length > 0;
            save.Add("daily", Json.Obj().Add("b", Json.Of(done ? 1 : 0)).Add("s", Json.Of(done ? 1 : 0)).Add("t", Json.Of(0)).Add("n", Json.Of(0)).Add("w", Json.Of(0)).Add("u", Json.Of(done ? 1 : 0)));
        }

        /// <summary>Version 10 saves whether the pilot owns the jump drive (<c>pilot.jump</c>, 0 or 1, docs/design/12-save.md): a version 9 save has none (nothing gave one before). Frozen: it writes its own literal.
        /// A pilot object that is missing or not an object is left for the reader to refuse.</summary>
        public static void V9ToV10(Json save)
        {
            var pilot = save["pilot"];
            if (pilot == null || pilot.Kind != JsonKind.Object) return;
            if (pilot["jump"] != null) throw new FormatException("save: pilot.jump (the jump drive) came in version 10, but this version 9 save has it");
            pilot.Add("jump", Json.Of(0));
        }

        /// <summary>Version 11: a lab level may be 10, written as <c>a</c> (<c>lab.lv</c>, <c>lab.mv</c>, docs/design/12-save.md). A version 10 save's digits 0 to 9 mean what they did, so nothing changes;
        /// the new number keeps an older game from reading the new form.</summary>
        public static void V10ToV11(Json save) { }

        /// <summary>Version 12 may list the bosses that are away (<c>lairs</c>, docs/design/12-save.md): a version 11 save killed none, and none away means no key, so nothing changes.</summary>
        public static void V11ToV12(Json save)
        {
            if (save["lairs"] != null) throw new FormatException("save: lairs came in version 12, but this version 11 save has it");
        }

        /// <summary>Version 13 may hold skills (<c>skills</c>, docs/design/12-save.md): a version 12 save learned none, and none means no key, so nothing changes.</summary>
        public static void V12ToV13(Json save)
        {
            if (save["skills"] != null) throw new FormatException("save: skills came in version 13, but this version 12 save has it");
        }

        /// <summary>Version 14 may hold the sound settings (<c>snd</c>): a version 13 save has none, and none means the start values, so nothing changes.</summary>
        public static void V13ToV14(Json save)
        {
            if (save["snd"] != null) throw new FormatException("save: the sound settings came in version 14, but this version 13 save has them");
        }

        /// <summary>Version 15 may hold pieces of alien books (<c>pieces</c>, <c>finds</c>): a version 14 save found none, and none means no key, so nothing changes.</summary>
        public static void V14ToV15(Json save)
        {
            if (save["pieces"] != null || save["finds"] != null) throw new FormatException("save: book pieces came in version 15, but this version 14 save has them");
        }

        /// <summary>Version 16 saves the volumes (<c>snd</c>) as four numbers 0 to 100. Version 15 had four digits: the master off or on (0, 1), the others off, quiet, normal, loud (0 to 3), which were 0, 30, 60 and 100. Frozen: it writes its own numbers.</summary>
        public static void V15ToV16(Json save)
        {
            if (save["snd"] == null) return;
            var old = save["snd"].AsString();
            if (old.Length != 4) throw new FormatException("save: snd of version 15 must be four digits 0 to 3");
            var text = old[0] == '0' ? "0" : "100";
            for (var i = 0; i < 4; i++)
            {
                if (old[i] < '0' || old[i] > '3') throw new FormatException("save: snd of version 15 must be four digits 0 to 3");
                if (i > 0) text += old[i] == '0' ? " 0" : old[i] == '1' ? " 30" : old[i] == '2' ? " 60" : " 100";
            }
            save.Set("snd", Json.Of(text));
        }

        /// <summary>Version 17 may hold named bounties (<c>bounties</c>) and track one (<c>miss.tr</c> "b:id"): a version 16 save took none, and none means no key, so nothing changes.</summary>
        public static void V16ToV17(Json save)
        {
            if (save["bounties"] != null) throw new FormatException("save: bounties came in version 17, but this version 16 save has them");
        }

        /// <summary>Version 18 may track a side mission (<c>miss.tr</c> "s:id"): a version 17 save tracked none, so nothing changes.</summary>
        public static void V17ToV18(Json save)
        {
            if (save["miss"]?["tr"] is { } tracked && tracked.AsString().StartsWith("s:", StringComparison.Ordinal)) throw new FormatException("save: a tracked side mission came in version 18, but this version 17 save has one");
        }

        /// <summary>Version 19 keeps the pieces handed in for side collects (<c>miss.parts</c>), because six missions of Shroud run beside the story from now on. In a version 18 save <c>miss.p</c> belonged to the first mission of the list not done, whatever it was:
        /// when that one runs beside the story now, its pieces move to <c>parts</c>, the main mission starts at 0 and a HUD that tracked "m" goes on tracking the same mission. Frozen: the list of version 18 and the six are written here.
        /// A <c>miss</c> that is missing or not an object is left for the reader to refuse.</summary>
        public static void V18ToV19(Json save)
        {
            var miss = save["miss"];
            if (miss == null || miss.Kind != JsonKind.Object) return;
            if (miss["parts"] != null) throw new FormatException("save: miss.parts came in version 19, but this version 18 save has it");
            if (miss["done"] == null || miss["done"].Kind != JsonKind.String || miss["p"] == null || miss["tr"] == null) return;
            var done = new HashSet<string>(miss["done"].AsString().Split(' '));
            var list = "night-shift past-mars copper impossible-star sieve pulse other-side home-aurelite three-four slowly-wehla burn map-wrecks out-dark lights-off tesk-ledger voice-dark to-keep-the-relay tesk-price their-harbour missing-sun what-is-left the-listener glass-hums go-on";
            var beside = new HashSet<string> { "voice-dark", "their-harbour", "the-listener", "missing-sun", "what-is-left", "glass-hums" };
            foreach (var id in list.Split(' '))
            {
                if (done.Contains(id)) continue;
                if (!beside.Contains(id)) return;
                var pieces = miss["p"].AsInt();
                if (pieces > 0) { miss.Add("parts", Json.Of(id + " " + pieces.ToString(System.Globalization.CultureInfo.InvariantCulture))); miss.Set("p", Json.Of(0)); }
                if (miss["tr"].AsString() == "m") miss.Set("tr", Json.Of("s:" + id));
                return;
            }
        }

        /// <summary>Version 20 says when a lost ship is whole again (<c>ships[].back</c>). A lost ship of a version 19 save has no such time: the game gives it its whole wait when it loads.</summary>
        public static void V19ToV20(Json save)
        {
            var ships = save["ships"];
            if (ships == null || ships.Kind != JsonKind.Array) return;
            foreach (var s in ships.Items)
                if (s.Kind == JsonKind.Object && s["back"] != null) throw new FormatException("save: ships.back came in version 20, but this version 19 save has it");
        }

        /// <summary>Version 21 has room for 40 achievements earned (<c>ach.got</c>) instead of 32: nothing changes in an older save, but a game that knows only 32 must not read a longer list.</summary>
        public static void V20ToV21(Json save) { }

        /// <summary>Version 22: one laser for each level, the Heavy Laser (letter G) is gone. Every one of them, owned or fitted in any ship, becomes a laser (F) of the same level in the same slot, added to the lasers owned,
        /// and the pilot gets the difference in price for each copy. Frozen: the letters and the prices of version 21 (1200 against 300 Lode, times 1, 20, 100 and 900 for the four levels) are written here.
        /// What is no fitting, no stock or no pilot is left for the reader to refuse.</summary>
        public static void V21ToV22(Json save)
        {
            if (save["setups"] is { Kind: JsonKind.Array } setups)
                foreach (var s in setups.Items)
                {
                    if (s.Kind != JsonKind.Object || s["fit"] is not { Kind: JsonKind.String } fit) continue;
                    var text = fit.AsString().ToCharArray();
                    for (var i = 0; i < text.Length; i += 4)   // kind, mark and two digits of the cell, which may be a g as well
                        if (text[i] == 'G') text[i] = 'F'; else if (text[i] == 'g') text[i] = 'f';
                    s.Set("fit", Json.Of(new string(text)));
                }
            if (save["stock"] is not { Kind: JsonKind.String } stock) return;
            var paid = 0L;
            var owned = new List<string>();
            var lasers = new long[5];
            var seen = new HashSet<string>();
            foreach (var entry in stock.AsString().Split(' '))
            {
                var heavy = entry.StartsWith("G", StringComparison.Ordinal);
                if (!heavy && !entry.StartsWith("F", StringComparison.Ordinal)) { owned.Add(entry); continue; }
                if (entry.Length < 3 || entry[1] < '1' || entry[1] > '4' || entry[2] == '0' || !seen.Add(entry.Substring(0, 2)) || !int.TryParse(entry.Substring(2), System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out var count) || count > 10_000_000) return;
                var mark = entry[1] - '0';
                lasers[mark] += count;
                if (heavy) paid += count * (1200L - 300L) * (mark == 1 ? 1 : mark == 2 ? 20 : mark == 3 ? 100 : 900);
            }
            for (var mark = 1; mark < lasers.Length; mark++)
                if (lasers[mark] > 0) owned.Add("F" + mark + Math.Min(lasers[mark], 10_000_000).ToString(System.Globalization.CultureInfo.InvariantCulture));
            owned.RemoveAll(e => e.Length == 0);
            save.Set("stock", Json.Of(string.Join(" ", owned)));
            if (paid > 0 && save["pilot"] is { Kind: JsonKind.Object } pilot && pilot["lode"] is { Kind: JsonKind.Number } lode)
                pilot.Set("lode", Json.Of((int)Math.Min(lode.AsInt() + paid, 1_000_000_000)));
        }

        /// <summary>Version 23 may hold the fight keys (<c>keys</c>): a version 22 save bought none, and none means no key, so nothing changes.</summary>
        public static void V22ToV23(Json save)
        {
            if (save["keys"] != null) throw new FormatException("save: the fight keys came in version 23, but this version 22 save has them");
        }

        /// <summary>The text of <c>snd</c>, checked on the way in and out: four numbers 0 to 100 with a space between, written the shortest way.</summary>
        public static string Sound(string text)
        {
            var numbers = text.Split(' ');
            var good = numbers.Length == 4;
            foreach (var n in numbers) good &= int.TryParse(n, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out var v) && v <= 100 && n == v.ToString(System.Globalization.CultureInfo.InvariantCulture);
            if (!good) throw new FormatException("save: snd must be four numbers 0 to 100");
            return text;
        }
    }
}
