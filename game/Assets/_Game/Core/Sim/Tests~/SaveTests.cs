using System;
using System.IO;
using System.Linq;
using GD.Core.Sim;
using GD.Data;
using NUnit.Framework;

namespace GD.Core.Sim.Tests
{
    public class SaveTests
    {
        static readonly SaveRules Rules = SaveSamples.Rules();

        [Test]
        public void TheFormatAtAGlance()
        {
            Assert.That(Save.Write(SaveSamples.Rich(), Rules), Is.EqualTo(SaveSamples.RichText));
        }

        [Test]
        public void EverythingComesBackAndTheTextIsTheSameAgain()
        {
            var d = Save.Read(SaveSamples.RichText, Rules);
            Assert.That((d.System, d.X, d.Y, d.Flying), Is.EqualTo(("sol", 12.5f, -3f, "mili")));
            Assert.That((d.Lode, d.Xp, d.Level, d.Shield), Is.EqualTo((500, 42, 3, 40)));
            Assert.That(d.Ships.Select(s => s.Id + "/" + s.Paint + "/" + s.Hp), Is.EqualTo(new[] { "nano/steel/80", "mili/blue/300" }));
            Assert.That(d.Setups.Select(s => s.Ship), Is.EqualTo(new[] { "micro", "mili", "nano" }), "a class that is not owned keeps its setup");
            var fit = d.Setups.Single(s => s.Ship == "nano").Fitting;
            Assert.That(fit.Select(p => p.Module + p.Mark + "@" + p.Cell + (p.Turned ? "t" : "")),
                Is.EqualTo(new[] { "shield1@0", "generator1@1t", "cargo1@2", "thruster1@3", "laser1@4" }), "sorted by cell, turned kept");
            Assert.That(d.Stock.Select(s => s.Module + s.Mark + "x" + s.Count),
                Is.EqualTo(new[] { "shield1x1", "generator1x1", "cargo1x1", "repair3x4", "laser1x1", "laser4x2", "thruster1x1" }));
            Assert.That(d.Cargo, Is.EqualTo(new[] { 12, 0, 340 }), "zeros at the end are left out");
            Assert.That(d.Paints, Is.EqualTo(new[] { "steel", "blue" }));
            Assert.That(Save.Write(d, Rules), Is.EqualTo(SaveSamples.RichText));
        }

        [Test]
        public void AVersion7SaveOwnsSteelAndNothingElse()
        {
            var v7 = SaveSamples.RichText.Replace(SaveSamples.Lairs, "").Replace("{\"v\":23,", "{\"v\":7,").Replace(",\"jump\":1", "").Replace("\"paints\":\"steel blue\",", "").Replace(",\"daily\":{\"b\":20000,\"s\":20003,\"t\":20002,\"n\":2,\"w\":1,\"u\":1}", "");
            var d = Save.Read(v7, Rules);
            Assert.That(d.Paints, Is.EqualTo(new[] { "steel" }));
            Assert.That(d.Ships.Select(s => s.Paint), Is.EqualTo(new[] { "steel", "blue" }), "what a ship wears is its own field: the paints feature checks it against what is owned");
            Assert.That(Json.Parse(Save.Write(d, Rules)).Need("paints").AsString(), Is.EqualTo("steel"));
            Assert.That(Assert.Throws<FormatException>(() => Save.Read(v7.Replace("\"ships\"", "\"paints\":\"steel\",\"ships\""), Rules)).Message, Does.Contain("came in version 8"));
        }

        [Test]
        public void AVersion8SaveGetsADailyRewardThatIsDueAtOnceOnlyPastTheFirstMission()
        {
            var daily = ",\"daily\":{\"b\":20000,\"s\":20003,\"t\":20002,\"n\":2,\"w\":1,\"u\":1}";
            var v8 = SaveSamples.RichText.Replace(SaveSamples.Lairs, "").Replace("{\"v\":23,", "{\"v\":8,").Replace(",\"jump\":1", "").Replace(daily, "");
            var d = Save.Read(v8, Rules).Daily;
            Assert.That((d.Born, d.Seen, d.Taken, d.Streak, d.Waiting, d.Unlocked), Is.EqualTo((1, 1, 0, 0, false, true)), "a mission is done: the game began long ago, the next start brings day 1");
            var none = Save.Read(v8.Replace("\"done\":\"night-shift\"", "\"done\":\"\""), Rules).Daily;
            Assert.That((none.Unlocked, none.Born, none.Seen), Is.EqualTo((false, 0, 0)), "nothing done: the reward waits for the first mission, and the next start is a first start");
            Assert.That(Assert.Throws<FormatException>(() => Save.Read(v8.Replace("\"ach\"", "\"daily\":{},\"ach\""), Rules)).Message, Does.Contain("came in version 9"));
        }

        [Test]
        public void AVersion9SaveHasNoJumpDrive()
        {
            var v9 = SaveSamples.RichText.Replace(SaveSamples.Lairs, "").Replace("{\"v\":23,", "{\"v\":9,").Replace(",\"jump\":1", "");
            Assert.That(Save.Read(SaveSamples.RichText, Rules).JumpDrive, Is.True);
            var d = Save.Read(v9, Rules);
            Assert.That(d.JumpDrive, Is.False, "nothing gave a drive before version 10");
            Assert.That(Json.Parse(Save.Write(d, Rules)).Need("pilot").Need("jump").AsInt(), Is.EqualTo(0));
            Assert.That(Assert.Throws<FormatException>(() => Save.Read(v9.Replace("\"shield\":40}", "\"shield\":40,\"jump\":1}"), Rules)).Message, Does.Contain("came in version 10"));
            Assert.Throws<FormatException>(() => Save.Read(SaveSamples.RichText.Replace("\"jump\":1", "\"jump\":2"), Rules), "a flag is 0 or 1");
        }

        [Test]
        public void TheBossesAwayComeBackAndAVersion11SaveHasNoneAndReadsTheSame()
        {
            Assert.That(Save.Read(SaveSamples.RichText, Rules).Lairs.Select(l => (l.Lair, l.At)), Is.EqualTo(new[] { ("oru", 1765431000L), ("quiet", 1765432000L) }));
            var none = SaveSamples.RichText.Replace(SaveSamples.Lairs, "");
            Assert.That(Save.Write(Save.Read(none, Rules), Rules), Is.EqualTo(none), "nobody away: no key");
            var v11 = none.Replace("{\"v\":23,", "{\"v\":11,");
            Assert.That(Save.Write(Save.Read(v11, Rules), Rules), Is.EqualTo(none), "only the number changes");
            Assert.That(Assert.Throws<FormatException>(() => Save.Read(SaveSamples.RichText.Replace("{\"v\":23,", "{\"v\":11,"), Rules)).Message, Does.Contain("came in version 12"));
        }

        [Test]
        public void TheSkillsComeBackAndAVersion12SaveHasNone()
        {
            var text = SaveSamples.RichText.Substring(0, SaveSamples.RichText.Length - 1) + ",\"skills\":\"flight-1 trade-1,oru,2\"}";
            var skills = Save.Read(text, Rules).Skills;
            Assert.That((string.Join(" ", skills.Learned), string.Join(" ", skills.Givers), skills.Resets), Is.EqualTo(("flight-1 trade-1", "oru", 2)));
            Assert.That(Save.Write(Save.Read(text, Rules), Rules), Is.EqualTo(text));
            Assert.That(Assert.Throws<FormatException>(() => Save.Read(text.Replace("{\"v\":23,", "{\"v\":12,"), Rules)).Message, Does.Contain("came in version 13"));
            foreach (var bad in new[] { "", "a,b", "a a,,0", "a,,-1", "a,,01", "a,,1001", "A,,0", "a,,", "a,,0,0", "a  b,,0" })
                Assert.Throws<FormatException>(() => Save.Read(text.Replace("flight-1 trade-1,oru,2", bad), Rules), bad);
        }

        [TestCase("\"b\":20000", "\"b\":-1")]
        [TestCase("\"s\":20003", "\"s\":1000001")]
        [TestCase("\"t\":20002", "\"t\":\"x\"")]
        [TestCase("\"w\":1", "\"w\":2")]
        [TestCase("\"u\":1", "\"u\":-1")]
        public void ABadDailyFieldIsRefusedAsAFormatErrorAndNothingElse(string good, string bad) =>
            Assert.Throws<FormatException>(() => Save.Read(SaveSamples.RichText.Replace(good, bad), Rules));

        [Test]
        public void ADefaultSaveIsAValidSave()
        {
            var text = Save.Write(new SaveData(), Rules);
            Assert.That(Save.Write(Save.Read(text, Rules), Rules), Is.EqualTo(text));
        }

        [TestCase("krett", "is not \"id number\"")]
        [TestCase("krett 5,krett 6", "listed twice")]
        [TestCase("krett -5", "plain number")]
        public void AWrongListOfBookPiecesIsRefused(string pieces, string says)
        {
            var text = SaveSamples.RichText.Substring(0, SaveSamples.RichText.Length - 1);
            Assert.That(Assert.Throws<FormatException>(() => Save.Read(text + ",\"pieces\":\"" + pieces + "\"}", Rules)).Message, Does.Contain(says));
            var good = Save.Read(text + ",\"pieces\":\"krett 37\",\"finds\":\"swallow-archive 0\"}", Rules);
            Assert.That((good.Pieces.Single().N, good.Finds.Single().Id), Is.EqualTo((37L, "swallow-archive")));
            Assert.Throws<FormatException>(() => Save.Read((text + ",\"finds\":\"swallow-1 5\"}").Replace("{\"v\":23,", "{\"v\":14,"), Rules), "version 14 had none");
        }

        [Test]
        public void SidePartsComeBackAndAVersion18SaveHasNone()
        {
            var text = SaveSamples.RichText.Replace("\"st\":2}", "\"st\":2,\"parts\":\"glass-hums 120\"}");
            Assert.That(Save.Read(text, Rules).Missions.Parts.Select(p => (p.Id, p.N)), Is.EqualTo(new[] { ("glass-hums", 120L) }));
            Assert.That(Save.Write(Save.Read(text, Rules), Rules), Is.EqualTo(text));
            Assert.That(Assert.Throws<FormatException>(() => Save.Read(text.Replace("{\"v\":23,", "{\"v\":18,"), Rules)).Message, Does.Contain("came in version 19"));
            foreach (var bad in new[] { "", "glass-hums", "glass-hums -1", "glass-hums 1,glass-hums 2", "Glass 1", "glass-hums 1000000001" })
                Assert.Throws<FormatException>(() => Save.Read(text.Replace("glass-hums 120", bad), Rules), bad);
        }

        [Test]
        public void TodaysSaveHasTodaysVersion()
        {
            Assert.That(Save.Upgrades.Current, Is.EqualTo(23));
            Assert.That(Json.Parse(Save.Write(new SaveData(), Rules)).Need("v").AsInt(), Is.EqualTo(Save.Upgrades.Current));
        }

        [Test]
        public void AnUpgradeStepBringsAnOldSaveToToday()
        {
            // A made-up history for the mechanism: version 1 called the tick "ticks", version 2 renamed it, version 3 added a field.
            var upgrades = new SaveUpgrades(save => save.Set("tick", save.Remove("ticks")), save => save.Add("extra", Json.Of(7)));
            Assert.That(upgrades.Current, Is.EqualTo(3));
            var upgraded = upgrades.Upgrade(Json.Parse("{\"version\":1,\"ticks\":90}"));
            Assert.That(upgraded.Need("v").AsInt(), Is.EqualTo(3), "the number is called v from version 2 on");
            Assert.That(upgraded.Has("version") || upgraded.Has("ticks"), Is.False);
            Assert.That((upgraded.Need("tick").AsInt(), upgraded.Need("extra").AsInt()), Is.EqualTo((90, 7)));
            Assert.That(upgrades.Upgrade(Json.Parse("{\"v\":2,\"tick\":5}")).Need("extra").AsInt(), Is.EqualTo(7), "only the steps after version 2 run");
            Assert.Throws<FormatException>(() => upgrades.Upgrade(Json.Parse("{\"v\":4}")));
            Assert.Throws<FormatException>(() => upgrades.Upgrade(Json.Parse("{\"v\":0}")));
        }

        [Test]
        public void AVersion1SaveBecomesANewPilotAtTheBodyOfEntityOne()
        {
            const string v1 = "{\"version\":1,\"tick\":90,\"rng\":\"00000000000000ff\",\"nextId\":4,\"entities\":["
                + "{\"id\":2,\"body\":{\"pos\":[9,9],\"prev\":[1,-2],\"vel\":[15,0]}},{\"id\":1,\"body\":{\"pos\":[1.5,-2],\"prev\":[1,-2],\"vel\":[15,0]}}]}";
            var d = Save.Read(v1, Rules);
            Assert.That((d.X, d.Y, d.System, d.Lode, d.Level, d.Flying), Is.EqualTo((1.5f, -2f, "sol", 500, 1, "nano")));
            Assert.That(d.Ships.Select(s => s.Id + "/" + s.Paint + "/" + s.Hp), Is.EqualTo(new[] { "nano/steel/100" }));
            Assert.That(d.Setups, Is.Empty);
            Assert.That(d.Stock, Is.Empty);
            Assert.That(Json.Parse(Save.Write(d, Rules)).Need("v").AsInt(), Is.EqualTo(Save.Upgrades.Current));
            Assert.That(d.Lab.Saved, Is.EqualTo(0), "a lab upgrade step: version 2 had none, so a new one");
            Assert.That((d.Lab.Collectors, d.Lab.Queue, d.Lab.Upgrade), Is.EqualTo((new System.Collections.Generic.List<int>(), new System.Collections.Generic.List<string>(), "")));
        }

        [TestCase("{'version':1,'tick':0,'rng':'0','nextId':1,'entities':[]}")]
        [TestCase("{'version':1,'tick':0,'rng':'0','nextId':3,'entities':[{'id':2,'body':{'pos':[5,5],'prev':[0,0],'vel':[0,0]}}]}")]
        [TestCase("{'version':1,'tick':0,'rng':'0','nextId':3,'entities':[{'id':1}]}")]
        [TestCase("{'version':1,'tick':0,'rng':'0','nextId':3,'entities':[{'id':1,'body':{'pos':[1,2,3]}}]}")]
        [TestCase("{'version':1}")]
        public void AVersion1SaveWithoutAPlayerBodyStartsAtTheOrigin(string v1)
        {
            var d = Save.Read(v1.Replace('\'', '"'), Rules);
            Assert.That((d.X, d.Y), Is.EqualTo((0f, 0f)));
            Assert.That(d.Ships, Has.Count.EqualTo(1));
        }

        [Test]
        public void TheWriterNeverWritesWhatTheReaderWouldRefuse()
        {
            void Refuses(Action<SaveData> spoil, string says)
            {
                var d = SaveSamples.Rich();
                spoil(d);
                Assert.That(Assert.Throws<FormatException>(() => Save.Write(d, Rules)).Message, Does.Contain(says));
            }
            Refuses(d => d.Lode = -1, "lode -1 is outside");
            Refuses(d => d.Level = 0, "level 0 is outside");
            Refuses(d => d.System = "Sol", "system id must be");
            Refuses(d => d.Flying = "micro", "is not a ship owned");
            Refuses(d => d.Ships.Add(new OwnedShip { Id = "nano" }), "owned twice");
            Refuses(d => d.Ships.Add(new OwnedShip { Id = "ghost" }), "no ship class");
            Refuses(d => d.Setups.Add(new ShipSetup { Ship = "nano" }), "two setups");
            Refuses(d => d.Setups.Add(new ShipSetup { Ship = "ghost" }), "no ship class");
            Refuses(d => d.Setups[0].Fitting.Add(new Placed("shield", 1, 0)), "two modules in cell 0");
            Refuses(d => d.Setups[0].Fitting.Add(new Placed("ghost", 1, 9)), "no letter");
            Refuses(d => d.Setups[0].Fitting.Add(new Placed("shield", 5, 9)), "mark 5 is outside");
            Refuses(d => d.Setups[0].Fitting.Add(new Placed("shield", 1, 1296)), "cell 1296 is outside");
            Refuses(d => d.Setups[0].Fitting.Add(new Placed("laser", 1, 9)), "slot of this ship");   // a cell beyond the ship: the reader's check
            Refuses(d => d.Stock.Add(new Stocked("shield", 1, 7)), "shield mark 1 twice");
            Refuses(d => d.Stock.Add(new Stocked("cargo", 2, 0)), "stock count 0 is outside");
            Refuses(d => d.Stock.Add(new Stocked("cargo", 2, 10_000_001)), "is outside 1 to 10000000");
            Refuses(d => d.Cargo.AddRange(Enumerable.Repeat(1, 70)), "at most 64");
            Refuses(d => d.X = float.NaN, "NaN");
        }

        [Test]
        public void ASetupMayNotUseMoreCopiesThanOwnedButCopiesMayBeSharedBetweenSetups()
        {
            var d = SaveSamples.Rich();
            Save.Write(d, Rules);   // one shield is in three setups: fine
            d.Stock.RemoveAll(s => s.Module == "laser" && s.Mark == 4);
            Assert.That(Assert.Throws<FormatException>(() => Save.Write(d, Rules)).Message, Does.Contain("uses 1 laser of mark 4, only 0 owned"));
            d.Stock.Add(new Stocked("laser", 4, 1));
            Assert.That(Assert.Throws<FormatException>(() => Save.Write(d, Rules)).Message, Does.Contain("uses 2 laser of mark 4, only 1 owned"));
            d.Stock.Clear();
            d.Stock.AddRange(new[] { new Stocked("laser", 4, 2), new Stocked("shield", 1, 1) });
            d.Setups.RemoveAll(s => s.Ship == "nano");
            Assert.That(Save.Read(Save.Write(d, Rules), Rules).Setups, Has.Count.EqualTo(2), "the one shield sits in the Mili and in the Micro, which is not owned");
        }

        [Test]
        public void TheSaveIsTheSameTextEveryTime()
        {
            var d = SaveSamples.Rich();
            Assert.That(Save.Write(d, Rules), Is.EqualTo(Save.Write(d, Rules)));
            d.Setups.Reverse();
            d.Setups[2].Fitting.Reverse();
            Assert.That(Save.Write(d, Rules), Is.EqualTo(SaveSamples.RichText), "the order of the lists and of placing does not change the text");
            d.X = 1e-5f;
            Assert.That(Save.Write(d, Rules), Does.Contain("\"x\":1E-05"), "floats are written by our own code, the same on every runtime");
        }

        [Test]
        public void ASaveIsLimitedInBytesOnTheDeviceAndOnTheServer()
        {
            Assert.That(Save.MaxBytes, Is.EqualTo(16384));
            var good = SaveSamples.RichText;
            Save.Read(good + new string(' ', Save.MaxBytes - good.Length), Rules);   // exactly the limit: fine
            var e = Assert.Throws<FormatException>(() => Save.Read(good + new string(' ', Save.MaxBytes - good.Length + 1), Rules));
            Assert.That(e.Message, Does.Contain("the limit is " + Save.MaxBytes));
            // Few characters but many bytes: "é" is two bytes in UTF-8.
            var wide = good.Substring(0, good.Length - 1) + ",\"pad\":\"" + new string('é', 9000) + "\"}";
            Assert.That(wide.Length, Is.LessThan(Save.MaxBytes));
            Assert.That(Assert.Throws<FormatException>(() => Save.Read(wide, Rules)).Message, Does.Contain("the limit is"));
            Assert.Throws<FormatException>(() => Save.Read("[" + string.Join(",", Enumerable.Repeat("1", 200_000)) + "]", Rules));
            var big = SaveSamples.Rich();
            for (int i = 0; i < 2000; i++) big.Setups.Add(new ShipSetup { Ship = "nano" });
            Assert.That(Assert.Throws<InvalidOperationException>(() => Save.Write(big, Rules)).Message, Does.Contain("the limit is 16384"));
        }

        [Test]
        public void NothingIsNotASave()
        {
            Assert.That(Assert.Throws<FormatException>(() => Save.Read(null, Rules)).Message, Does.Contain("missing"));
            Assert.Throws<FormatException>(() => Save.Read("", Rules));
        }

        [Test]
        public void ASaveWithAByteOrderMarkLoads()
        {
            Assert.That(Save.Read("﻿" + SaveSamples.RichText, Rules).Lode, Is.EqualTo(500));
        }

        [Test]
        public void NoMutationOfASaveEscapesAsAnythingButAFormatException()
        {
            // Every one-character change, cut and duplicated piece of a real save is read, and the only way to fail is FormatException.
            var good = SaveSamples.RichText;
            var junk = new[] { '"', '\\', '{', '}', '[', ']', ',', ':', ' ', '-', '9', 'e', '.', 'N', 'Z', 'z', 'a', '\u0000', '﻿' };
            int refused = 0;
            void Try(string text)
            {
                try { Save.Read(text, Rules); }
                catch (FormatException) { refused++; }
            }
            for (int i = 0; i < good.Length; i++)
            {
                Try(good.Substring(0, i));
                Try(good.Remove(i, 1));
                foreach (var c in junk) Try(good.Remove(i, 1).Insert(i, c.ToString()));
            }
            Assert.That(refused, Is.GreaterThan(good.Length * 2));
        }

        [Test]
        public void TheV1FileOfTheRepositoryBecomesAValidV2Save()
        {
            var v1 = File.ReadAllText(Path.Combine(SaveSamples.Root(), "tests", "saves", "v1-drift-250-ticks.json"));
            var d = Save.Read(v1, Rules);
            Assert.That((d.X, d.Y), Is.EqualTo((-29.291441f, 7.5304627f)));
            Assert.That(Save.Read(Save.Write(d, Rules), Rules).X, Is.EqualTo(d.X));
        }
    }
}
