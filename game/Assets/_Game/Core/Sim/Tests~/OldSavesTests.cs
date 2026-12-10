using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using GD.Core.Sim;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace GD.Core.Sim.Tests
{
    /// <summary>Every save in tests/saves/ must load (docs/architecture.md → Save). A save of today's version must also come
    /// out of Save.Write byte for byte: a format change without a new version and an upgrade step fails here.
    /// When the version goes up, keep the old files and add one written by the new version.</summary>
    public class OldSavesTests
    {
        static string Folder([CallerFilePath] string here = "")
        {
            var dir = new DirectoryInfo(Path.GetDirectoryName(here));
            while (dir != null && !File.Exists(Path.Combine(dir.FullName, "global.json"))) dir = dir.Parent;
            Assert.That(dir, Is.Not.Null, "repository root (global.json) not found");
            return Path.Combine(dir.FullName, "tests", "saves");
        }

        static string[] Files() => Directory.GetFiles(Folder(), "*.json").OrderBy(f => f).ToArray();

        [Test]
        public void ThereAreOldSaves() => Assert.That(Files(), Is.Not.Empty);

        [TestCaseSource(nameof(Files))]
        public void LoadsAndTodaysFormatIsUnchanged(string file)
        {
            var json = File.ReadAllText(file).Trim();
            var sim = new Simulation(0, new Motion());
            Save.Read(json, sim);
            sim.Step(30);   // and plays on
            if (JObject.Parse(json).Value<int>("version") == Save.Upgrades.Current)
            {
                var again = new Simulation(0, new Motion());
                Save.Read(json, again);
                Assert.That(Save.Write(again), Is.EqualTo(json), "Save.Write changed its format: raise the version and add an upgrade step");
            }
        }
    }
}
