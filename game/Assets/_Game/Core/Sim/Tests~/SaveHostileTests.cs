using System;
using System.Linq;
using GD.Core.Sim;
using GD.Data;
using NUnit.Framework;

namespace GD.Core.Sim.Tests
{
    /// <summary>The short strings of a save are the place a hostile or damaged save does most harm: every wrong one must end in a
    /// <see cref="FormatException"/> that says what is wrong, and nothing else (no crash, no allocation by a hostile number).
    /// Single quotes stand for double quotes.</summary>
    public class SaveHostileTests
    {
        static readonly SaveRules Rules = SaveSamples.Rules();

        // Nano: inner cells 0 to 2, engine slot 3, laser slot 4. Mili: inner cells 0 to 8, engine slot 9, laser slots 10 and 11.
        const string NanoFit = "A100b101C102H103F104", MiliFit = "G40aG40b", Stock = "A11 B11 C11 D34 F11 G42 H11";

        // ---- A fitting
        [TestCase(NanoFit, "Z100b101C102H103F104", "not a module letter")]
        [TestCase(NanoFit, "!100b101C102H103F104", "not a module letter")]
        [TestCase(NanoFit, "A100b101C102H103z104", "not a module letter")]
        [TestCase(NanoFit, "A100b101C102H103F10", "4 characters per module")]
        [TestCase(NanoFit, "A100b101C102H103F1044", "4 characters per module")]
        [TestCase(NanoFit, "A000b101C102H103F104", "not a mark")]
        [TestCase(NanoFit, "A100b101C102H103F504", "not a mark")]
        [TestCase(NanoFit, "Ax00b101C102H103F104", "not a mark")]
        [TestCase(NanoFit, "A1_0b101C102H103F104", "not a cell")]
        [TestCase(NanoFit, "A1A0b101C102H103F104", "not a cell")]
        [TestCase(NanoFit, "A100b101C102H103F1é4", "not a cell")]
        [TestCase(NanoFit, "A100b101C102H103F1zz", "slot of this ship")]
        [TestCase(NanoFit, "A100b101C102H103F103", "slot of this ship")]
        [TestCase(NanoFit, "A100A100", "two modules in cell 0")]
        [TestCase(NanoFit, "F100", "slot of this ship")]
        [TestCase(NanoFit, "H100", "slot of this ship")]
        [TestCase(NanoFit, "A103", "slot of this ship")]
        [TestCase(NanoFit, "A105", "slot of this ship")]
        [TestCase(MiliFit, "G40cG40b", "slot of this ship")]
        [TestCase(MiliFit, "G40aG40a", "two modules in cell 10")]
        // ---- The module stock (the setups of the sample need Shield, Generator, Cargo, Laser, Thruster once and Heavy Laser M4 twice)
        [TestCase(Stock, "A1", "needs a module letter")]
        [TestCase(Stock, "A11 B1", "needs a module letter")]
        [TestCase(Stock, "a11 B11", "needs a module letter")]
        [TestCase(Stock, "A11 Z11", "needs a module letter")]
        [TestCase(Stock, "A11  B11", "needs a module letter")]
        [TestCase(Stock, "A11 B11 ", "needs a module letter")]
        [TestCase(Stock, "A1x B11", "number is expected")]
        [TestCase(Stock, "A1-5 B11", "number is expected")]
        [TestCase(Stock, "A11 A11", "stock lists shield mark 1 twice")]
        [TestCase(Stock, "A01 B11", "no mark")]
        [TestCase(Stock, "A51 B11", "no mark")]
        [TestCase(Stock, "A10 B11", "count from 1")]
        [TestCase(Stock, "A11,B11", "count from 1")]
        [TestCase(Stock, "A101 B11", "not a plain number")]
        [TestCase(Stock, "A110000001 B11", "not a plain number")]
        [TestCase(Stock, "A199999999999999999999 B11", "not a plain number")]
        // ---- A setup may use no more copies than owned
        [TestCase(Stock, "A11 B11 C11 D34 F11 H11", "uses 1 heavy of mark 4, only 0 owned")]
        [TestCase(Stock, "A11 B11 C11 D34 F11 G41 H11", "uses 2 heavy of mark 4, only 1 owned")]
        [TestCase(Stock, "B11 C11 D34 F11 G42 H11", "uses 1 shield of mark 1, only 0 owned")]
        [TestCase(Stock, "A21 B11 C11 D34 F11 G42 H11", "uses 1 shield of mark 1, only 0 owned")]
        // ---- The cargo
        [TestCase("12,0,340", "12,,340", "number is expected")]
        [TestCase("12,0,340", "12,0,340,", "number is expected")]
        [TestCase("12,0,340", ",12", "number is expected")]
        [TestCase("12,0,340", "-1", "number is expected")]
        [TestCase("12,0,340", "012,0,340", "not a plain number")]
        [TestCase("12,0,340", "10000001", "not a plain number")]
        [TestCase("12,0,340", "99999999999", "not a plain number")]
        [TestCase("12,0,340", "123456789012345678901234567890", "not a plain number")]
        [TestCase("12,0,340", "12.5,0", "not a comma")]
        [TestCase("12,0,340", "12 ,0", "not a comma")]
        // ---- Ids, numbers and the shape of the file
        [TestCase("'sys':'sol'", "'sys':'SOL'", "system id must be")]
        [TestCase("'sys':'sol'", "'sys':''", "system id must be")]
        [TestCase("'sys':'sol'", "'sys':'sol system'", "system id must be")]
        [TestCase("'sys':'sol'", "'sys':'aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa'", "system id must be")]
        [TestCase("'sys':'sol'", "'sys':null", "expected a string")]
        [TestCase("'paint':'steel'", "'paint':'Steel'", "paint id must be")]
        [TestCase("'id':'nano'", "'id':'ghost'", "no ship class")]
        [TestCase("'id':'micro'", "'id':'ghost'", "no ship class")]
        [TestCase("'id':'mili','paint'", "'id':'nano','paint'", "owned twice")]
        [TestCase("{'id':'micro','fit':'A100'}", "{'id':'mili','fit':'A100'}", "has two setups")]
        [TestCase("'fly':'mili'", "'fly':'micro'", "is not a ship owned")]
        [TestCase("'fly':'mili'", "'fly':'Mili'", "ship flown must be")]
        [TestCase("'fly':'mili'", "'fly':1", "expected a string")]
        [TestCase("'lode':500", "'lode':-1", "lode -1 is outside")]
        [TestCase("'lode':500", "'lode':1000000001", "outside 0 to 1000000000")]
        [TestCase("'lode':500", "'lode':99999999999999999999", "not a whole number")]
        [TestCase("'lode':500", "'lode':1e3", "not a whole number")]
        [TestCase("'am':7", "'am':-1", "antimatter -1 is outside")]
        [TestCase("'pilot':{'lode':500,'am':7,", "'pilot':{'lode':500,", "am is missing")]
        [TestCase("'level':3", "'level':0", "level 0 is outside")]
        [TestCase("'level':3", "'level':1001", "level 1001 is outside")]
        [TestCase("'shield':40", "'shield':-1", "shield -1 is outside")]
        [TestCase("'hp':80", "'hp':-1", "ship hp -1 is outside")]
        [TestCase("'hp':80", "'hp':1.5", "not a whole number")]
        [TestCase("'stock':'A11 B11 C11 D34 F11 G42 H11',", "", "stock is missing")]
        [TestCase("'setups':", "'setupz':", "setups is missing")]
        [TestCase("'cargo':'12,0,340'", "'cargo':5", "expected a string")]
        [TestCase("'v':14,", "", "no version")]
        [TestCase("'v':14", "'v':'12'", "expected a number")]
        [TestCase("'got':'rock1 kill1'", "'got':'rock1 rock1'", "earned twice")]
        [TestCase("'got':'rock1 kill1'", "'got':'Rock1'", "achievement id must be")]
        [TestCase("'got':'rock1 kill1'", "'got':'rock1  kill1'", "achievement id must be")]
        [TestCase("'got':'rock1 kill1'", "'got':1", "expected a string")]
        [TestCase("'n':'deaths 2,kills 1,rocks 12'", "'n':'deaths 2,kills'", "is not \"id n\"")]
        [TestCase("'n':'deaths 2,kills 1,rocks 12'", "'n':'deaths 2,'", "is not \"id n\"")]
        [TestCase("'n':'deaths 2,kills 1,rocks 12'", "'n':'deaths -2'", "not a whole number")]
        [TestCase("'n':'deaths 2,kills 1,rocks 12'", "'n':'deaths 2.5'", "not a whole number")]
        [TestCase("'n':'deaths 2,kills 1,rocks 12'", "'n':'deaths 99999999999'", "not a whole number")]
        [TestCase("'n':'deaths 2,kills 1,rocks 12'", "'n':'deaths 1000000001'", "is outside")]
        [TestCase("'n':'deaths 2,kills 1,rocks 12'", "'n':'Deaths 2'", "counter id must be")]
        [TestCase("'n':'deaths 2,kills 1,rocks 12'", "'n':5", "expected a string")]
        [TestCase(",'ach':", ",'achz':", "ach is missing")]
        [TestCase("'v':14", "'v':15", "unknown")]
        [TestCase("oru 1765431000,quiet 1765432000", "", "is not \"id second\"")]
        [TestCase("oru 1765431000,quiet 1765432000", "oru", "is not \"id second\"")]
        [TestCase("oru 1765431000,quiet 1765432000", "oru 1765431000,", "is not \"id second\"")]
        [TestCase("oru 1765431000,quiet 1765432000", "oru 1 2", "is not \"id second\"")]
        [TestCase("oru 1765431000,quiet 1765432000", "oru 1765431000,oru 1765432000", "listed twice")]
        [TestCase("oru 1765431000,quiet 1765432000", "Oru 1765431000", "lair id must be")]
        [TestCase("oru 1765431000,quiet 1765432000", "oru -5", "not a plain number of seconds")]
        [TestCase("oru 1765431000,quiet 1765432000", "oru 05", "not a plain number of seconds")]
        [TestCase("oru 1765431000,quiet 1765432000", "oru 999999999999", "not a plain number of seconds")]
        [TestCase("'lairs':'oru 1765431000,quiet 1765432000'", "'lairs':7", "expected a string")]
        [TestCase("'lairs':'oru 1765431000,quiet 1765432000'", "'lairs':null", "expected a string")]
        [TestCase(",'paints':'steel blue'", "", "paints is missing")]
        [TestCase("'paints':'steel blue'", "'paints':5", "expected a string")]
        [TestCase("'paints':'steel blue'", "'paints':'steel Blue'", "paint id must be")]
        [TestCase("'tr':'c1','st':2", "'tr':'c1','st':1001", "is outside")]
        [TestCase("'tr':'c1','st':2", "'tr':'c1'", "st is missing")]
        public void AWrongStringIsRefusedAndSaysWhere(string old, string with, string says)
        {
            old = old.Replace('\'', '"');
            var text = SaveSamples.RichText.Replace(old, with.Replace('\'', '"'));
            Assert.That(text, Is.Not.EqualTo(SaveSamples.RichText), "the test's old text is not in the save: " + old);
            var e = Assert.Throws<FormatException>(() => Save.Read(text, Rules));
            Assert.That(e.Message, Does.Contain(says));
        }

        [TestCase("\"coins\":500,", "\"coins\":500,\"lode\":9,", "pilot.lode too")]
        [TestCase("\"coins\":500,", "\"coins\":500,\"am\":3,", "pilot.am")]
        [TestCase("\"coins\":500,", "\"lode\":500,", "pilot.coins")]   // no coins at all: a version 5 save that is missing its money
        public void AVersionFiveSaveThatAlreadyHasTheNewPilotFieldsIsRefusedNotMerged(string old, string with, string says)
        {
            var v5 = System.IO.File.ReadAllText(System.IO.Path.Combine(SaveSamples.Root(), "tests", "saves", "v5-achievements.json"));
            Assert.That(v5, Does.Contain(old));
            var e = Assert.Throws<FormatException>(() => Save.Read(v5.Replace(old, with), Rules));
            Assert.That(e.Message, Does.Contain(says));
        }

        [Test]
        public void TooManyEntriesAndAnEmptyFleetAreRefused()
        {
            var text = SaveSamples.RichText.Replace("\"cargo\":\"12,0,340\"", "\"cargo\":\"" + string.Join(",", Enumerable.Repeat("1", 65)) + "\"");
            Assert.That(Assert.Throws<FormatException>(() => Save.Read(text, Rules)).Message, Does.Contain("more than 64"));
            text = SaveSamples.RichText.Replace("\"cargo\":\"12,0,340\"", "\"cargo\":\"" + string.Join(",", Enumerable.Repeat("1", 64)) + "\"");
            Assert.That(Save.Read(text, Rules).Cargo, Has.Count.EqualTo(64), "64 entries are fine");

            text = SaveSamples.RichText.Replace("oru 1765431000,quiet 1765432000", string.Join(",", Enumerable.Range(0, Save.MaxLairs + 1).Select(i => "lair" + i + " 5")));
            Assert.That(Assert.Throws<FormatException>(() => Save.Read(text, Rules)).Message, Does.Contain("more than 8 lairs"));

            var noShips = Json.Parse(SaveSamples.RichText);
            noShips.Set("ships", Json.Arr());
            Assert.That(Assert.Throws<FormatException>(() => Save.Read(noShips.ToString(), Rules)).Message, Does.Contain("is not a ship owned"));
        }

        [Test]
        public void NoStringOfTheFormatCrashesOnTheEdges()
        {
            // The longest and the strangest the strings may be: nothing but FormatException, and the good ones come back.
            var d = SaveSamples.Rich();
            d.Cargo.Clear();
            d.Cargo.AddRange(Enumerable.Repeat(10_000_000, 64));
            d.Stock.Clear();
            d.Stock.Add(new Stocked("laser", 4, 10_000_000));
            d.Stock.Add(new Stocked("shield", 4, 1));
            d.Setups.Clear();
            var setup = new ShipSetup { Ship = "nano" };
            setup.Fitting.Add(new Placed("shield", 4, 2, turned: true));
            d.Setups.Add(setup);
            d.Lode = d.Xp = d.Shield = 1_000_000_000;
            var text = Save.Write(d, Rules);
            Assert.That(Save.Write(Save.Read(text, Rules), Rules), Is.EqualTo(text));
        }

        static string WithPaints(string ids) => SaveSamples.RichText.Replace("\"paints\":\"steel blue\"", "\"paints\":\"" + ids + "\"");

        /// <summary>What the paints reader lets through (the feature drops ids its data does not know): nothing, an id no data has; and what it refuses: a bad id, a paint twice.</summary>
        [TestCase("", null)]
        [TestCase("steel gone-since", null)]
        [TestCase("steel  blue", "paint id must be")]
        [TestCase("Steel", "paint id must be")]
        [TestCase("steel blue steel", "owned twice")]
        [TestCase(" steel", "paint id must be")]
        public void ThePaintsReaderDropsNothingItDoesNotKnowAndRefusesBadText(string ids, string refuses)
        {
            if (refuses == null) { Assert.That(Save.Read(WithPaints(ids), Rules).Paints.Count, Is.EqualTo(ids.Length == 0 ? 0 : ids.Split(' ').Length)); return; }
            Assert.That(Assert.Throws<FormatException>(() => Save.Read(WithPaints(ids), Rules)).Message, Does.Contain(refuses));
        }

        [Test]
        public void AtMostSoManyPaintsAreReadOrWritten()
        {
            string Ids(int count) => string.Join(" ", Enumerable.Range(0, count).Select(i => "p" + i));
            Assert.That(Save.Read(WithPaints(Ids(Save.MaxPaints)), Rules).Paints, Has.Count.EqualTo(Save.MaxPaints));
            Assert.That(Assert.Throws<FormatException>(() => Save.Read(WithPaints(Ids(Save.MaxPaints + 1)), Rules)).Message, Does.Contain("more than"));
            Assert.That(Assert.Throws<FormatException>(() => Save.Read(WithPaints(string.Join(" ", Enumerable.Repeat("p", 100_000))), Rules)).Message, Does.Contain("bytes"), "the size cap comes first");
            var d = new SaveData();
            for (var i = 0; i <= Save.MaxPaints; i++) d.Paints.Add("p" + i);
            Assert.That(Assert.Throws<FormatException>(() => Save.Write(d, Rules)).Message, Does.Contain("at most"));
            d.Paints = null;
            Assert.Throws<FormatException>(() => Save.Write(d, Rules));
        }

        static string WithAch(string got, string n) => SaveSamples.RichText.Replace("\"got\":\"rock1 kill1\"", "\"got\":\"" + got + "\"").Replace("\"n\":\"deaths 2,kills 1,rocks 12\"", "\"n\":\"" + n + "\"");

        /// <summary>What the achievements reader lets through (the feature drops what its data does not know): a counter at 0, ids no data has, a counter named twice, nothing at all.</summary>
        [TestCase("", "")]
        [TestCase("rock1", "rocks 0")]
        [TestCase("gone-since rock1", "never-heard-of 5,rocks 1")]
        [TestCase("rock1", "rocks 1,rocks 2")]
        public void TheAchievementsReaderAcceptsWhatTheFeatureCanDropAndTheLimitsAreExact(string got, string n)
        {
            var d = Save.Read(WithAch(got, n), Rules);
            Assert.That(d.Achievements.Got.Count, Is.EqualTo(got.Length == 0 ? 0 : got.Split(' ').Length));
            Assert.That(d.Achievements.Counts.Count, Is.EqualTo(n.Length == 0 ? 0 : n.Split(',').Length));
        }

        [Test]
        public void AtMostSoManyAchievementsAndCountersAreReadOrWritten()
        {
            string Ids(int count) => string.Join(" ", System.Linq.Enumerable.Range(0, count).Select(i => "a" + i));
            string Counts(int count) => string.Join(",", System.Linq.Enumerable.Range(0, count).Select(i => "c" + i + " 1"));
            Assert.DoesNotThrow(() => Save.Read(WithAch(Ids(AchievementsSave.MaxGot), Counts(AchievementsSave.MaxCounts)), Rules));
            Assert.That(Assert.Throws<FormatException>(() => Save.Read(WithAch(Ids(AchievementsSave.MaxGot + 1), ""), Rules)).Message, Does.Contain("more than"));
            Assert.That(Assert.Throws<FormatException>(() => Save.Read(WithAch("", Counts(AchievementsSave.MaxCounts + 1)), Rules)).Message, Does.Contain("more than"));
            var d = new SaveData();
            for (var i = 0; i <= AchievementsSave.MaxGot; i++) d.Achievements.Got.Add("a" + i);
            Assert.Throws<FormatException>(() => Save.Write(d, Rules));
        }
    }
}
