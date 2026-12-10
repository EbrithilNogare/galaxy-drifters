using System.IO;
using System.Linq;
using GD.Core.Sim;
using GD.Data;
using NUnit.Framework;

namespace GD.Core.Sim.Tests
{
    /// <summary>Every save in tests/saves/ must load (docs/architecture.md → Save). A save of today's version must also come
    /// out of Save.Write byte for byte: a format change without a new version and an upgrade step fails here.
    /// When the version goes up, keep the old files and add one written by the new version.</summary>
    public class OldSavesTests
    {
        static readonly SaveRules Rules = SaveSamples.Rules();

        static string[] Files() => Directory.GetFiles(Path.Combine(SaveSamples.Root(), "tests", "saves"), "*.json").OrderBy(f => f).ToArray();

        [Test]
        public void ThereAreOldSaves()
        {
            Assert.That(Files(), Is.Not.Empty);
            var versions = Files().Select(f => SaveUpgrades.VersionOf(Json.Parse(File.ReadAllText(f)))).Distinct().OrderBy(v => v).ToArray();
            Assert.That(versions, Is.EqualTo(Enumerable.Range(1, Save.Upgrades.Current).ToArray()), "one sample of every version, the oldest included");
        }

        [TestCaseSource(nameof(Files))]
        public void LoadsAndTodaysFormatIsUnchanged(string file)
        {
            var json = File.ReadAllText(file).Trim();
            var data = Save.Read(json, Rules);
            Assert.That(data.Ships, Is.Not.Empty);
            if (SaveUpgrades.VersionOf(Json.Parse(json)) == Save.Upgrades.Current)
                Assert.That(Save.Write(data, Rules), Is.EqualTo(json), "Save.Write changed its format: raise the version and add an upgrade step");
        }
    }
}
