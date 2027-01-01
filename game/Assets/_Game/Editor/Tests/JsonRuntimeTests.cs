using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using GD.Core.Sim;
using GD.Data;
using NUnit.Framework;
using UnityEngine;

namespace GD.EditorTools.Tests
{
    /// <summary>GD.Data's JSON on Unity's own runtime (Mono's class library here; the dotnet tests run CoreCLR's): a float must print and
    /// read back the same on both, or a save written by one runner would differ in text from one written by the other, and old saves
    /// (tests/saves/) would not come back byte for byte.</summary>
    public class JsonRuntimeTests
    {
        static string SavesFolder => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "tests", "saves"));

        [Test]
        public void EveryOldSaveLoadsAndTodaysFormatIsWrittenBackByteForByte()
        {
            // The ship grids the samples use (data/ships.json: floors, w, h, engines, outer).
            var rules = new SaveRules(id => id == "nano" ? new ShipShape(1, 1, 3, 1, 1) : id == "micro" ? new ShipShape(1, 2, 3, 1, 1)
                : id == "mili" ? new ShipShape(1, 3, 3, 1, 2) : (ShipShape?)null, new ModuleLetters(GD.App.View.GameData.Load().Get(ModuleKind.Topic())));
            var files = Directory.GetFiles(SavesFolder, "*.json");
            Assert.That(files, Is.Not.Empty);
            foreach (var file in files)
            {
                var json = File.ReadAllText(file).Trim();
                var data = Save.Read(json, rules);
                if (SaveUpgrades.VersionOf(Json.Parse(json)) == Save.Upgrades.Current)
                    Assert.AreEqual(json, Save.Write(data, rules), $"{Path.GetFileName(file)} came back different on this runtime");
            }
        }

        // The text CoreCLR (the dotnet tests) prints for each float: the shortest that reads back the same, "R".
        static readonly (float Value, string Text)[] Known =
        {
            (40.123993f, "40.123993"), (-29.291441f, "-29.291441"), (0.1f, "0.1"), (1f / 3f, "0.33333334"), (2f, "2.0"), (0f, "0.0"),
            (-0f, "-0.0"), (1e-5f, "1E-05"), (1e20f, "1E+20"), (3.4e38f, "3.4E+38"), (float.MaxValue, "3.4028235E+38"), (float.Epsilon, "1E-45"),
            (123456.79f, "123456.79"), (16777216f, "16777216.0"), (1e7f, "10000000.0"), (1.5e-3f, "0.0015"),
        };

        [Test]
        public void FloatsPrintTheSameTextAsOnTheDotnetRunner()
        {
            foreach (var (value, text) in Known) Assert.AreEqual(text, Json.Of(value).ToString(), $"float {value:R}");
        }

        [Test]
        public void TheSeededFloatsHaveTheChecksumTheDotnetRunnerGets()
        {
            // Same code and number as JsonTests.TheSeededFloatsHaveOneChecksumOnEveryRuntime (CoreCLR, checked there against its own "R").
            var random = new System.Random(20261210);
            var bytes = new byte[4];
            uint hash = 2166136261;
            for (int i = 0; i < 7000; i++)
            {
                float v;
                if (i < 6000) { random.NextBytes(bytes); v = BitConverter.ToSingle(bytes, 0); if (float.IsNaN(v) || float.IsInfinity(v)) continue; }
                else v = (float)(random.NextDouble() * 2000 - 1000);
                foreach (var c in Json.Of(v).ToString()) hash = (hash ^ c) * 16777619;
            }
            Assert.AreEqual(3310545162u, hash, "some float prints differently on this runtime");
        }

        [Test]
        public void ThousandsOfSeededFloatsComeBackWithTheSameBits()
        {
            var values = new List<float> { 0f, -0f, 1e-45f, 3.4e38f, 1e20f, 1e-5f, float.MaxValue, float.MinValue, 1f, -1f, 0.5f };
            var random = new System.Random(20261210);
            var bytes = new byte[4];
            while (values.Count < 6000)
            {
                random.NextBytes(bytes);
                var any = BitConverter.ToSingle(bytes, 0);      // every bit pattern: tiny, huge, denormal
                if (!float.IsNaN(any) && !float.IsInfinity(any)) values.Add(any);
            }
            for (int i = 0; i < 1000; i++) values.Add((float)(random.NextDouble() * 2000 - 1000));   // the range of positions and speeds
            foreach (var v in values)
            {
                var text = Json.Of(v).ToString();
                var back = Json.Parse(text).AsFloat();
                Assert.AreEqual(BitConverter.SingleToInt32Bits(v), BitConverter.SingleToInt32Bits(back), $"{text} came back as {back:R}, not {v:R}");
                Assert.IsTrue(text.Contains(".") || text.Contains("E"), text);
            }
        }
    }
}
