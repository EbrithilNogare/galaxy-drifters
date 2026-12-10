using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using GD.DevTools.Scenarios.Runner;
using NUnit.Framework;

namespace GD.DevTools.Scenarios.Tests
{
    /// <summary>The scenarios that live in the repo (tests/scenarios/ and each feature's Tests~/scenarios/) must be readable and pass on the Sim:
    /// node tools/check.js runs them through these tests, so a Sim change that breaks one fails the check.</summary>
    public class ScenarioFilesTests
    {
        static string Root()
        {
            var dir = new DirectoryInfo(AppContext.BaseDirectory);
            while (dir != null && !File.Exists(Path.Combine(dir.FullName, "CLAUDE.md"))) dir = dir.Parent;
            return dir?.FullName ?? throw new InvalidOperationException("the repo root (the folder with CLAUDE.md) was not found above " + AppContext.BaseDirectory);
        }

        public static IEnumerable<string> Files()
        {
            var root = Root();
            var found = new List<string>();
            var shared = Path.Combine(root, "tests", "scenarios");
            if (Directory.Exists(shared)) found.AddRange(Directory.GetFiles(shared, "*.json"));
            var game = Path.Combine(root, "game", "Assets", "_Game");
            found.AddRange(Directory.GetFiles(game, "*.json", SearchOption.AllDirectories).Where(f => f.Replace('\\', '/').Contains("/Tests~/scenarios/")));
            return found.Select(f => f.Substring(root.Length + 1).Replace('\\', '/')).OrderBy(f => f, StringComparer.Ordinal);
        }

        [Test]
        public void TheRepoHasScenarios() => Assert.That(Files(), Is.Not.Empty);

        [TestCaseSource(nameof(Files))]
        public void EveryScenarioFileParsesAndItsExpectationsHold(string file)
        {
            var root = Root();
            var scenario = Scenario.Parse(File.ReadAllText(Path.Combine(root, file)));
            var result = Host.Load(root).Start(scenario).Run();
            Assert.That(result.Failures, Is.Empty, string.Join("\n", result.Failures));
        }
    }
}
