using System;
using System.IO;
using System.Linq;
using System.Text;
using GD.Core.Sim;
using GD.Data;
using NUnit.Framework;

namespace GD.Core.Sim.Tests
{
    /// <summary>The lab part of the save (version 3): the upgrade from version 2, the strings of the lab and every way they may be wrong, and the size. Single quotes stand for double quotes.</summary>
    public class SaveLabTests
    {
        static readonly SaveRules Rules = SaveSamples.Rules();

        [Test]
        public void AVersion2SaveGetsANewLabAndIsWrittenAsVersion3()
        {
            var v2 = File.ReadAllText(Path.Combine(SaveSamples.Root(), "tests", "saves", "v2-two-ships.json"));
            var d = Save.Read(v2, Rules);
            Assert.That(d.Lab.Collectors.Count + d.Lab.Machines.Count + d.Lab.Gas.Count + d.Lab.Queue.Count + d.Lab.Done.Count + d.Lab.Books.Count + d.Lab.Drops.Count, Is.EqualTo(0));
            Assert.That((d.Lab.Cells, d.Lab.Parts, d.Lab.Saved, d.Lab.Upgrade, d.Lab.Research, d.Lab.Zone), Is.EqualTo((0, 0, 0L, "", "", "")), "a new lab, never saved: no time away");
            var text = Save.Write(d, Rules);
            Assert.That(Json.Parse(text).Need("v").AsInt(), Is.EqualTo(Save.Upgrades.Current));
            Assert.That(Save.Read(text, Rules).Lode, Is.EqualTo(500 + 2 * 810_000), "everything else came along (and version 22 paid for its two Heavy Lasers)");
        }

        [Test]
        public void ALevelTenIsTheCharacterAAndAVersion10SaveStillReadsTheSame()
        {
            var d = SaveSamples.Rich();
            d.Lab.Collectors[0] = 10; d.Lab.Upgrade = "helium"; d.Lab.UpgradeTo = 10;
            var text = Save.Write(d, Rules);
            Assert.That(text, Does.Contain("\"lv\":\"a210\"").And.Contain("\"up\":\"helium 10 4000\""));
            var back = Save.Read(text, Rules).Lab;
            Assert.That((back.Collectors[0], back.UpgradeTo), Is.EqualTo((10, 10)));
            var old = Save.Read(SaveSamples.RichText.Replace(SaveSamples.Lairs, "").Replace("{\"v\":17,", "{\"v\":10,"), Rules);
            Assert.That(Save.Write(old, Rules), Is.EqualTo(SaveSamples.RichText.Replace(SaveSamples.Lairs, "")), "a version 10 save's digits mean what they did");
        }

        [Test]
        public void TheLabComesBackFieldByField()
        {
            var lab = Save.Read(SaveSamples.RichText, Rules).Lab;
            Assert.That(lab.Collectors, Is.EqualTo(new[] { 3, 2, 1, 0 }));
            Assert.That(lab.Machines, Is.EqualTo(new[] { 2, 1, 2, 3 }));
            Assert.That(lab.Gas, Is.EqualTo(new[] { 500, 120, 8 }), "the zeros at the end are left out");
            Assert.That((lab.Cells, lab.Parts, lab.CraftLeft, lab.Upgrade, lab.UpgradeTo, lab.UpgradeLeft, lab.Research, lab.ResearchLeft, lab.Zone, lab.Saved),
                Is.EqualTo((2, 1, 1234, "crafter", 3, 4000, "faster1", 300, "frontier", 1765432100L)));
            Assert.That((lab.Queue, lab.Done, lab.Books, lab.Drops), Is.EqualTo((new[] { "cell", "parts", "cell" }, new[] { "krett" }, new[] { "wenna" }, new[] { "teeth" })));
        }

        [TestCase("'lv':'3210'", "'lv':'32x0'", "not a level digit")]
        [TestCase("'lv':'3210'", "'lv':'3 10'", "not a level digit")]
        [TestCase("'lv':'3210'", "'lv':'-210'", "not a level digit")]
        [TestCase("'lv':'3210'", "'lv':'32100000000000000'", "at most 16")]
        [TestCase("'mv':'2123'", "'mv':'21é3'", "not a level digit")]
        [TestCase("'lv':'3210'", "'lv':'b210'", "not a level digit")]
        [TestCase("'lv':'3210'", "'lv':'A210'", "not a level digit")]
        [TestCase("'gas':'500,120,8'", "'gas':'500,,8'", "number is expected")]
        [TestCase("'gas':'500,120,8'", "'gas':'500,120,8,'", "number is expected")]
        [TestCase("'gas':'500,120,8'", "'gas':'500,0120,8'", "not a plain number")]
        [TestCase("'gas':'500,120,8'", "'gas':'500,10000001,8'", "not a plain number")]
        [TestCase("'gas':'500,120,8'", "'gas':'1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1'", "at most 16")]
        [TestCase("'cells':2", "'cells':-1", "outside")]
        [TestCase("'cells':2", "'cells':1000000001", "outside")]
        [TestCase("'cells':2", "'cells':1.5", "not a whole number")]
        [TestCase("'cells':2", "'cells':'2'", "expected a number")]
        [TestCase("'parts':1", "'parts':-3", "outside")]
        [TestCase("'q':'cell parts cell'", "'q':'cell  parts'", "must be 1 to 32 characters")]
        [TestCase("'q':'cell parts cell'", "'q':'cell parts '", "must be 1 to 32 characters")]
        [TestCase("'q':'cell parts cell'", "'q':'Cell'", "must be 1 to 32 characters")]
        [TestCase("'q':'cell parts cell'", "'q':'a-very-long-recipe-name-that-is-over-32-characters'", "must be 1 to 32 characters")]
        [TestCase("'qt':1234", "'qt':-1", "outside")]
        [TestCase("'up':'crafter 3 4000'", "'up':'crafter 3'", "needs a part, a level and a time")]
        [TestCase("'up':'crafter 3 4000'", "'up':'crafter 3 4000 5'", "needs a part, a level and a time")]
        [TestCase("'up':'crafter 3 4000'", "'up':'crafter 1 4000'", "outside 2 to 10")]
        [TestCase("'up':'crafter 3 4000'", "'up':'crafter 11 4000'", "outside 2 to 10")]
        [TestCase("'up':'crafter 3 4000'", "'up':'crafter 03 4000'", "not a plain number")]
        [TestCase("'up':'crafter 3 4000'", "'up':'crafter 3 0'", "outside 1 to")]
        [TestCase("'up':'crafter 3 4000'", "'up':'crafter 3 4x'", "not a plain number")]
        [TestCase("'up':'crafter 3 4000'", "'up':'crafter 3 99999999999999'", "not a plain number")]
        [TestCase("'up':'crafter 3 4000'", "'up':'Crafter 3 4000'", "must be 1 to 32 characters")]
        [TestCase("'rs':'faster1 300'", "'rs':'faster1'", "needs a topic and a time")]
        [TestCase("'rs':'faster1 300'", "'rs':'faster1 0'", "outside 1 to")]
        [TestCase("'rs':'faster1 300'", "'rs':'faster1 3 3'", "needs a topic and a time")]
        [TestCase("'done':'krett'", "'done':'krett krett'", "twice")]
        [TestCase("'books':'wenna'", "'books':'wenna oolm wenna'", "twice")]
        [TestCase("'drops':'teeth'", "'drops':'tee,th'", "must be 1 to 32 characters")]
        [TestCase("'z':'frontier'", "'z':'Frontier'", "zone id")]
        [TestCase("'z':'frontier'", "'z':'front ier'", "zone id")]
        [TestCase("'t':'1765432100'", "'t':'01'", "not a plain number of seconds")]
        [TestCase("'t':'1765432100'", "'t':'-1'", "not a plain number of seconds")]
        [TestCase("'t':'1765432100'", "'t':''", "not a plain number of seconds")]
        [TestCase("'t':'1765432100'", "'t':'1765432100x'", "not a plain number of seconds")]
        [TestCase("'t':'1765432100'", "'t':'123456789012'", "not a plain number of seconds")]
        [TestCase("'t':'1765432100'", "'t':1765432100", "expected a string")]
        [TestCase("'lab':{", "'labz':{", "lab is missing")]
        [TestCase("'lab':{", "'lab':5,'x':{", "expected an object")]
        [TestCase("'cells':2,", "", "cells is missing")]
        [TestCase("'drops':'teeth',", "", "drops is missing")]
        public void AWrongLabStringIsRefusedAndSaysWhere(string old, string with, string says)
        {
            old = old.Replace('\'', '"');
            var text = SaveSamples.RichText.Replace(old, with.Replace('\'', '"'));
            Assert.That(text, Is.Not.EqualTo(SaveSamples.RichText), "the test's old text is not in the save: " + old);
            Assert.That(Assert.Throws<FormatException>(() => Save.Read(text, Rules)).Message, Does.Contain(says));
        }

        [Test]
        public void TooManyJobsOrTopicsAreRefusedAndTheLimitsAreFine()
        {
            string Many(int n) => string.Join(" ", Enumerable.Range(0, n).Select(i => "t" + i));
            string Same(int n) => string.Join(" ", Enumerable.Repeat("cell", n));
            var text = SaveSamples.RichText.Replace("\"q\":\"cell parts cell\"", "\"q\":\"" + Same(16) + "\"");
            Assert.That(Save.Read(text, Rules).Lab.Queue, Has.Count.EqualTo(16), "a queue may repeat a recipe");
            text = SaveSamples.RichText.Replace("\"q\":\"cell parts cell\"", "\"q\":\"" + Same(17) + "\"");
            Assert.That(Assert.Throws<FormatException>(() => Save.Read(text, Rules)).Message, Does.Contain("more than 16"));
            text = SaveSamples.RichText.Replace("\"done\":\"krett\"", "\"done\":\"" + Many(64) + "\"");
            Assert.That(Save.Read(text, Rules).Lab.Done, Has.Count.EqualTo(64));
            text = SaveSamples.RichText.Replace("\"done\":\"krett\"", "\"done\":\"" + Many(65) + "\"");
            Assert.That(Assert.Throws<FormatException>(() => Save.Read(text, Rules)).Message, Does.Contain("more than 64"));
        }

        [Test]
        public void TheWriterNeverWritesALabTheReaderWouldRefuse()
        {
            void Refuses(Action<LabSave> spoil, string says)
            {
                var d = SaveSamples.Rich();
                spoil(d.Lab);
                Assert.That(Assert.Throws<FormatException>(() => Save.Write(d, Rules)).Message, Does.Contain(says));
            }
            Refuses(l => l.Collectors[0] = 11, "outside 0 to 10");
            Refuses(l => l.Machines.AddRange(new int[16]), "at most 16");
            Refuses(l => l.Gas[0] = -1, "outside");
            Refuses(l => l.Cells = -1, "cells -1 is outside");
            Refuses(l => l.Parts = 1_000_000_001, "outside");
            Refuses(l => l.Queue.Add("Bad Id"), "must be 1 to 32 characters");
            Refuses(l => l.Queue.AddRange(new string[14].Select(_ => "cell")), "at most 16");
            Refuses(l => l.Done.Add("krett"), "twice");
            Refuses(l => l.UpgradeTo = 1, "outside 2 to 10");
            Refuses(l => l.UpgradeLeft = 0, "outside 1 to");
            Refuses(l => l.ResearchLeft = -4, "outside 1 to");
            Refuses(l => l.Zone = "Haven", "zone id");
            Refuses(l => l.Saved = -1, "outside 0 to");
            Refuses(l => l.Saved = 100_000_000_000L, "outside 0 to");
        }

        /// <summary>What the lab costs in a save: the data's worst (every part at its top level, every list full of the longest ids it has) and then the most the reader allows (every list full of 32-character ids).</summary>
        [Test]
        public void TheLabIsAFewHundredBytesAndEvenTheMostTheReaderAllowsLeavesRoomUnderTheCap()
        {
            var plain = Encoding.UTF8.GetByteCount(Save.Write(new SaveData(), Rules));
            var d = new SaveData();
            var l = d.Lab;
            SaveSamples.WorstLab(l);
            var withLab = Encoding.UTF8.GetByteCount(Save.Write(d, Rules)) - plain;
            System.Console.WriteLine($"LAB WORST CASE (the data's): {withLab} bytes more than an empty lab");
            Assert.That(withLab, Is.LessThan(700));

            string Id(int i) => "id" + i.ToString("D2") + new string('x', 27);
            l.Queue.Clear(); l.Queue.AddRange(Enumerable.Range(0, 16).Select(Id));
            l.Gas.Clear(); l.Gas.AddRange(Enumerable.Repeat(10_000_000, 16));
            l.Collectors.Clear(); l.Collectors.AddRange(Enumerable.Repeat(10, 16)); l.Machines.Clear(); l.Machines.AddRange(Enumerable.Repeat(10, 16));
            l.Done.Clear(); l.Done.AddRange(Enumerable.Range(0, 64).Select(Id)); l.Books.Clear(); l.Books.AddRange(Enumerable.Range(0, 64).Select(Id)); l.Drops.Clear(); l.Drops.AddRange(Enumerable.Range(0, 64).Select(Id));
            l.Upgrade = Id(1); l.Research = Id(2);
            var most = Encoding.UTF8.GetByteCount(Save.Write(d, Rules)) - plain;
            System.Console.WriteLine($"LAB LIMIT OF THE READER: {most} bytes more than an empty lab");
            Assert.That(most, Is.LessThan(Save.MaxBytes / 2), "with the worst ship fleet (3.7 KB) the sum stays under the cap");
        }
    }
}
