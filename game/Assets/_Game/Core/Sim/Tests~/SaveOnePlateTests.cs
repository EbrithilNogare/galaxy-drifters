using System;
using System.IO;
using System.Linq;
using GD.Core.Sim;
using NUnit.Framework;

namespace GD.Core.Sim.Tests
{
    /// <summary>Version 24 (docs/design/12-save.md): every Prism Plate of an older save is the one level there is, a fitting carries one, and who had an M4 plate has the difference in price.</summary>
    public class SaveOnePlateTests
    {
        static readonly SaveRules Rules = SaveSamples.Rules();

        /// <summary>The sample of version 23 with these plates owned and this fitting in the Mili.</summary>
        static string Old(string plates, string mili = "A100F40aF40b", string lode = "500000") => File.ReadAllText(Path.Combine(SaveSamples.Root(), "tests", "saves", "v23-keys.json")).Trim()
            .Replace("F11 F42 H11", "F11 F42 H11" + (plates.Length > 0 ? " " + plates : "")).Replace("\"A100F40aF40b\"", "\"" + mili + "\"").Replace("\"lode\":500000", "\"lode\":" + lode);

        static string[] Mili(SaveData d) => d.Setups.Single(s => s.Ship == "mili").Fitting.Select(p => p.Module + p.Mark + (p.Turned ? "t" : "") + "@" + p.Cell).ToArray();

        [Test]
        public void EveryPlateOwnedBecomesTheOneLevelAndNoneIsLost()
        {
            var d = Save.Read(Old("L12 L23 L31 L41"), Rules);
            Assert.That(d.Stock.Where(s => s.Module == "prism").Select(s => (s.Mark, s.Count)), Is.EqualTo(new[] { (3, 7) }));
            Assert.That(d.Stock.Count(s => s.Module != "prism"), Is.EqualTo(7), "the other modules stay");
        }

        [Test]
        public void AFittingKeepsItsFirstPlateAndOnlyThat()
        {
            var d = Save.Read(Old("L12 L41", "l101A100L403F40aF40b"), Rules);
            Assert.That(Mili(d), Is.EquivalentTo(new[] { "shield1@0", "prism3t@1", "laser4@10", "laser4@11" }));
            Assert.That(d.Stock.Single(s => s.Module == "prism").Count, Is.EqualTo(3), "the second one is still owned");
        }

        [TestCase("L11", 0)] [TestCase("L21", 0)] [TestCase("L31", 0)] [TestCase("L41", 2_000_000)] [TestCase("L43", 6_000_000)] [TestCase("", 0)]
        public void OnlyAnM4PlateCostMore(string plates, int paid) => Assert.That(Save.Read(Old(plates), Rules).Lode, Is.EqualTo(500_000 + paid));

        [Test]
        public void TheLodeStaysInWhatASaveHolds() => Assert.That(Save.Read(Old("L410000000", lode: "999999999"), Rules).Lode, Is.EqualTo(Save.MaxSingle));

        [TestCase("L12 L12")]
        [TestCase("L32 L21 L21")]
        [TestCase("L1x")]
        [TestCase("L10")]
        [TestCase("L51")]
        [TestCase("L410000001")]
        public void AStockThatWasBadStaysRefused(string plates) => Assert.Throws<FormatException>(() => Save.Read(Old(plates), Rules));
    }
}
