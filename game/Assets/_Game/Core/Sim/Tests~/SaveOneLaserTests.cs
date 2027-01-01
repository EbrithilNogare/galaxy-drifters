using System;
using System.IO;
using System.Linq;
using GD.Core.Sim;
using GD.Data;
using NUnit.Framework;

namespace GD.Core.Sim.Tests
{
    /// <summary>Version 22 (docs/design/12-save.md): every Heavy Laser of an older save is a Laser of the same level in the same slot, and its pilot has the difference in price.</summary>
    public class SaveOneLaserTests
    {
        static readonly SaveRules Rules = SaveSamples.Rules();

        /// <summary>A pilot of version 21 with 500 000 Lode, lasers of both kinds, one level in both, fitted in three ships (one of them not owned) and one spare.</summary>
        static string Old() => File.ReadAllText(Path.Combine(SaveSamples.Root(), "tests", "saves", "v21-heavy-lasers.json")).Trim();

        static string[] Lasers(SaveData d, string ship) => d.Setups.Single(s => s.Ship == ship).Fitting.Where(p => p.Module == "laser").Select(p => p.Mark + "@" + p.Cell).ToArray();

        [Test]
        public void EveryHeavyLaserBecomesALaserOfItsLevelInItsSlotAndNoneIsLost()
        {
            var d = Save.Read(Old(), Rules);
            Assert.That(d.Stock.Where(s => s.Module == "laser").Select(s => (s.Mark, s.Count)), Is.EquivalentTo(new[] { (1, 1 + 2), (2, 2 + 3), (4, 2) }));
            Assert.That(Lasers(d, "micro"), Is.EqualTo(new[] { "1@7" }), "a class that is not owned keeps its guns too");
            Assert.That(Lasers(d, "mids"), Is.EqualTo(new[] { "2@24", "2@25", "2@26", "2@27" }));
            Assert.That(Lasers(d, "mili"), Is.EqualTo(new[] { "4@10", "4@11" }));
            Assert.That(d.Setups.Single(s => s.Ship == "mids").Fitting.Single(p => p.Module == "cargo").Cell, Is.EqualTo(16), "the g of a cell (0g) is no gun");
            Assert.That(d.Stock.Count(s => s.Module != "laser"), Is.EqualTo(5), "the other modules stay");
        }

        [Test]
        public void ThePilotGetsTheDifferenceInPriceForEveryCopy()
        {
            Assert.That(Save.Read(Old(), Rules).Lode, Is.EqualTo(500_000 + 2 * 900 + 3 * 18_000 + 2 * 810_000));
            Assert.That(Save.Read(Old().Replace("\"lode\":500000", "\"lode\":999999999"), Rules).Lode, Is.EqualTo(Save.MaxSingle), "never more than a save holds");
            var none = File.ReadAllText(Path.Combine(SaveSamples.Root(), "tests", "saves", "v20-repair.json")).Replace(" G42", "").Replace("G40aG40b", "");
            Assert.That(Save.Read(none, Rules).Lode, Is.EqualTo(500_000), "who had none gets nothing");
        }

        [TestCase("G11", 1, 900)] [TestCase("G21", 2, 18_000)] [TestCase("G31", 3, 90_000)] [TestCase("G41", 4, 810_000)]
        public void EachLevelHasItsOwnDifference(string heavy, int mark, int paid)
        {
            var d = Save.Read(File.ReadAllText(Path.Combine(SaveSamples.Root(), "tests", "saves", "v20-repair.json")).Replace(" G42", " " + heavy).Replace("G40aG40b", ""), Rules);
            Assert.That(d.Lode, Is.EqualTo(500_000 + paid));
            Assert.That(d.Stock.Any(s => s.Module == "laser" && s.Mark == mark), Is.True);
        }

        [TestCase("G42 G42")]
        [TestCase("G42x")]
        [TestCase("G402")]
        [TestCase("G52")]
        [TestCase("G410000001")]
        public void AStockThatWasBadStaysRefused(string heavy) => Assert.Throws<FormatException>(() => Save.Read(Old().Replace("G42", heavy), Rules));
    }
}
