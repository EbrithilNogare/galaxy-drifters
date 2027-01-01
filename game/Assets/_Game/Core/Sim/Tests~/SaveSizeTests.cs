using System.Linq;
using System.Text;
using GD.Core.Sim;
using NUnit.Framework;

namespace GD.Core.Sim.Tests
{
    /// <summary>The worst case of docs/design/12-save.md against the 16 KB cap, and the module letters against data/modules.json.</summary>
    public class SaveSizeTests
    {
        /// <summary>Every letter ever given out, A first. Saves hold them: add the next one at the end, never change, swap or reuse one. A module that is gone keeps its line.</summary>
        static readonly string[] Given = { "shield", "generator", "cargo", "repair", "pickup", "laser", "heavy", "thruster", "cloak", "robot", "shard", "prism", "spinner", "silkcargo", "lightless", "budding", "vault", "ledger", "echo", "drift", "muffler", "bell" };

        [Test]
        public void NoModuleEverChangesItsLetter()
        {
            var letters = SaveSamples.Letters();
            foreach (var (id, kind) in SaveSamples.Modules())
            {
                Assert.That(Given, Does.Contain(id), "a new module takes the next letter in data/modules.json, and a line at the end of Given");
                var letter = (char)('A' + System.Array.IndexOf(Given, id));
                Assert.That(letters.Of(id), Is.EqualTo(letter), id);
                Assert.That((letters.Find(letter, out var found, out var slot), found, slot.ToString().ToLowerInvariant()), Is.EqualTo((true, id, kind)));
            }
            Assert.That(letters.Find('a', out _, out _), Is.False, "lower case means turned, never a kind");
            Assert.That(letters.Of("ghost"), Is.EqualTo('\0'));
        }

        [TestCase("\"letter\":\"A\",", "", "letter")]
        [TestCase("\"letter\":\"A\"", "\"letter\":\"a\"", "must be one letter from A to Z")]
        [TestCase("\"letter\":\"A\"", "\"letter\":\"AB\"", "must be one letter from A to Z")]
        public void AModuleWithoutACapitalLetterIsRefused(string from, string to, string says) =>
            Assert.That(() => SaveSamples.Kinds(t => t.Replace(from, to)), Throws.TypeOf<GD.Data.DataException>().With.Message.Contains(says));

        [Test]
        public void TwoModulesWithOneLetterAreRefused()
        {
            var modules = SaveSamples.Kinds();
            Assert.That(() => new ModuleLetters(new[] { modules[0], modules[1], modules[0] }), Throws.TypeOf<GD.Data.DataException>().With.Message.Contains("same letter 'A'"));
        }

        [Test]
        public void EveryResourceHasARoomInTheCargoString()
        {
            Assert.That(SaveSamples.Resources(), Is.LessThanOrEqualTo(64));
        }

        /// <summary>All 11 ships owned, each with its own setup: every inner cell, engine and laser slot filled with a 1x1 module (a growing
        /// module only at M1, the others at any mark), all 32 kinds and marks in stock and the cargo full.</summary>
        [Test]
        public void TheWorstCaseStaysFarUnderTheCap()
        {
            var modules = SaveSamples.Modules();
            var growing = SaveSamples.Growing();
            Assert.That(growing, Is.EqualTo(new[] { "shield", "generator", "cargo" }), "the sample below must stay valid: update it with the data");
            string[] inner = modules.Where(m => m.Slot == "inner").Select(m => m.Id).ToArray(),
                engines = modules.Where(m => m.Slot == "engine").Select(m => m.Id).ToArray(),
                outer = modules.Where(m => m.Slot == "outer").Select(m => m.Id).ToArray();
            var d = new SaveData { System = "andromeda-12", X = 123456.78f, Y = -98765.43f, Lode = 1_000_000_000, Xp = 1_000_000_000, Level = 99, Shield = 2000 };
            d.Ships.Clear();
            int placed = 0, k = 0;
            foreach (var pair in SaveSamples.Ships())
            {
                var s = pair.Value;
                d.Ships.Add(new OwnedShip { Id = pair.Key, Paint = "steel", Hp = 3500 });
                var setup = new ShipSetup { Ship = pair.Key };
                for (int cell = 0; cell < s.Inner; cell++, k++)
                {
                    string id = inner[k % inner.Length];
                    setup.Fitting.Add(new Placed(id, growing.Contains(id) ? 1 : 1 + k % 4, cell, turned: k % 2 == 0));
                }
                for (int e = 0; e < s.Engines; e++) setup.Fitting.Add(new Placed(engines[0], 4, s.Inner + e));
                for (int o = 0; o < s.Outer; o++) setup.Fitting.Add(new Placed(outer[o % outer.Length], 4, s.Inner + s.Engines + o));
                placed += setup.Fitting.Count;
                d.Setups.Add(setup);
            }
            Assert.That(d.Ships, Has.Count.EqualTo(11));
            Assert.That(placed, Is.EqualTo(606), "the spec's worst case: 499 inner cells, 41 engines, 66 lasers");
            foreach (var (id, _) in SaveSamples.Modules())
            {
                for (int mark = 1; mark <= 4; mark++) d.Stock.Add(new Stocked(id, mark, 10_000_000));
            }
            d.Cargo.AddRange(Enumerable.Repeat(10_000_000, SaveSamples.Resources()));

            SaveSamples.WorstLab(d.Lab);
            for (var i = 0; i < AchievementsSave.MaxGot; i++) d.Achievements.Got.Add("achievement-" + i);   // every list of the achievements full, with ids longer than the real ones
            for (var i = 0; i < AchievementsSave.MaxCounts; i++) d.Achievements.Counts.Add(new SavedCount("counter-" + i, 1_000_000_000));
            d.Paints.Clear();
            for (var i = 0; i < Save.MaxPaints; i++) d.Paints.Add("paint-" + i);   // every paint owned, with ids longer than the real ones (the longest is 5 characters)
            var text = Save.Write(d, SaveSamples.Rules());   // reads itself back, so it is a valid save
            int bytes = Encoding.UTF8.GetByteCount(text);
            TestContext.Out.WriteLine($"worst case: {bytes} bytes of {Save.MaxBytes} ({placed} modules placed in 11 setups, full stock and cargo, the lab and the achievements at their fullest)");
            System.Console.WriteLine($"SAVE WORST CASE: {bytes} bytes of {Save.MaxBytes}");
            Assert.That(bytes, Is.LessThan(Save.MaxBytes / 2), "the cap is meant to be well over the worst case, with room for the sections that come later");
            Assert.That(Save.Write(Save.Read(text, SaveSamples.Rules()), SaveSamples.Rules()), Is.EqualTo(text), "and it reads back");
        }

        /// <summary>Every boss away, with ids longer than the real ones. Measured by itself: the worst case above has no byte left under its third of the cap, so it does not hold this part (docs/design/12-save.md → Size says both).</summary>
        [Test]
        public void EveryBossAwayAddsLessThan160Bytes()
        {
            var d = SaveSamples.Rich();
            d.Lairs.Clear();
            var none = Encoding.UTF8.GetByteCount(Save.Write(d, SaveSamples.Rules()));
            for (var i = 0; i < Save.MaxLairs; i++) d.Lairs.Add(new LairDeath("lair-" + i, 1_765_432_100));
            Assert.That(Encoding.UTF8.GetByteCount(Save.Write(d, SaveSamples.Rules())) - none, Is.LessThan(160));
        }

        /// <summary>As many fight keys as a save may list, each full, with ids longer than the real ones.</summary>
        [Test]
        public void EveryFightKeyFullAddsLessThan300Bytes()
        {
            var d = SaveSamples.Rich();
            var none = Encoding.UTF8.GetByteCount(Save.Write(d, SaveSamples.Rules()));
            d.Keys.Shot = "key-10";
            for (var i = 0; i < KeysSave.MaxKeys; i++) d.Keys.Held.Add(new SavedCount("key-" + i, 100));
            Assert.That(Encoding.UTF8.GetByteCount(Save.Write(d, SaveSamples.Rules())) - none, Is.LessThan(300));
        }
    }
}
